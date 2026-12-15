using System.Collections.Generic;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Items
{
    /// <summary>
    /// Physical crystal item dropped by Stage 1 monsters upon defeat.
    /// Player needs 3 crystals to unlock the gate to Stage 2.
    /// </summary>
    public class CrystalPickup : MonoBehaviour
    {
        private static readonly HashSet<CrystalPickup> activeCrystals = new HashSet<CrystalPickup>();
        public static int ActiveUncollectedCount => activeCrystals.Count;

        [Header("Drop Physics & Pickup")]
        [SerializeField] private float groundY = -3.35f;
        [SerializeField] private float pickupDelay = 0.35f;
        [SerializeField] private float magnetRadius = 2.6f;
        [SerializeField] private float pickupRadius = 1.45f;
        [SerializeField] private float magnetSpeed = 8.5f;

        private float spawnTimer = 0f;
        private Vector2 popVelocity;
        private bool settledOnGround = false;
        private float bobOffset = 0f;
        private float baseHoverY;
        private bool collected = false;

        private SpriteRenderer sr;
        private SpriteRenderer auraSr;
        private Transform playerTransform;

        private static Sprite cachedCrystalSprite;
        private static Sprite cachedAuraSprite;
        private static Sprite[] sharedCrystalFrames;
        private float animTimer = 0f;
        private int animFrameIdx = 0;

        public static void ResetStaticState()
        {
            activeCrystals.Clear();
        }

        public static void SetSharedFrames(Sprite[] frames)
        {
            if (frames != null && frames.Length > 0)
            {
                sharedCrystalFrames = frames;
            }
        }

        public static CrystalPickup SpawnAt(Vector3 worldPos, float horizontalImpulse = 0f)
        {
            var go = new GameObject("CrystalPickup_Stage2");
            float startY = Mathf.Max(worldPos.y + 0.5f, -3.1f);
            go.transform.position = new Vector3(worldPos.x, startY, 0f);

            var pickup = go.AddComponent<CrystalPickup>();
            pickup.popVelocity = new Vector2(
                Mathf.Abs(horizontalImpulse) > 0.01f ? horizontalImpulse : Random.Range(-1.8f, 1.8f),
                Random.Range(4.8f, 6.2f)
            );
            return pickup;
        }

        private void Awake()
        {
            activeCrystals.Add(this);
            bobOffset = Random.Range(0f, Mathf.PI * 2f);

            BuildVisuals();

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
        }

        private void OnDestroy()
        {
            activeCrystals.Remove(this);
        }

        private void BuildVisuals()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            if (sharedCrystalFrames != null && sharedCrystalFrames.Length > 0 && sharedCrystalFrames[0] != null)
            {
                sr.sprite = sharedCrystalFrames[0];
                transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            }
            else
            {
                sr.sprite = GetOrCreateCrystalSprite();
                transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            }
            sr.sortingOrder = 4;

            // Soft glowing cyan aura behind crystal
            var auraObj = new GameObject("CrystalAura");
            auraObj.transform.SetParent(transform, false);
            auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sprite = GetOrCreateAuraSprite();
            auraSr.sortingOrder = 3;
            auraSr.color = new Color(0.25f, 0.92f, 1f, 0.45f);
            auraObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

            // World floating label so player immediately notices the crystal drop
            var labelObj = new GameObject("CrystalLabel");
            labelObj.transform.SetParent(transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var tm = labelObj.AddComponent<TextMesh>();
            tm.text = "Kristal";
            tm.fontSize = 26;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.55f, 0.96f, 1f, 1f);
            var mr = labelObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 10;
        }

        private void Update()
        {
            if (collected) return;

            spawnTimer += Time.deltaTime;

            if (!settledOnGround)
            {
                popVelocity.y -= 16f * Time.deltaTime;
                Vector3 pos = transform.position + (Vector3)(popVelocity * Time.deltaTime);
                if (pos.y <= groundY && popVelocity.y <= 0f)
                {
                    pos.y = groundY;
                    settledOnGround = true;
                    baseHoverY = groundY;
                }
                transform.position = pos;
            }
            else
            {
                // Gentle floating hover + aura pulse
                Vector3 pos = transform.position;
                pos.y = baseHoverY + Mathf.Sin((Time.time * 3.2f) + bobOffset) * 0.14f;
                transform.position = pos;
            }

            if (sharedCrystalFrames != null && sharedCrystalFrames.Length > 1 && sr != null)
            {
                animTimer += Time.deltaTime;
                if (animTimer >= 0.14f)
                {
                    animTimer = 0f;
                    animFrameIdx = (animFrameIdx + 1) % sharedCrystalFrames.Length;
                    if (sharedCrystalFrames[animFrameIdx] != null) sr.sprite = sharedCrystalFrames[animFrameIdx];
                }
            }

            if (auraSr != null)
            {
                float pulse = 0.35f + 0.25f * Mathf.Sin(Time.time * 4.5f + bobOffset);
                auraSr.color = new Color(0.25f, 0.95f, 1f, pulse);
                float s = 1.35f + 0.2f * Mathf.Sin(Time.time * 4.5f + bobOffset);
                auraSr.transform.localScale = new Vector3(s, s, 1f);
            }

            if (spawnTimer < pickupDelay) return;

            if (playerTransform == null && PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
            }

            if (playerTransform == null) return;

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= pickupRadius)
            {
                Collect();
            }
            else if (dist <= magnetRadius && settledOnGround)
            {
                Vector3 dir = (playerTransform.position - transform.position).normalized;
                transform.position += dir * (magnetSpeed * Time.deltaTime);
                baseHoverY = transform.position.y;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || spawnTimer < pickupDelay) return;
            if (other.GetComponentInParent<PlayerStats>() != null)
            {
                Collect();
            }
        }

        private void Collect()
        {
            if (collected) return;
            collected = true;
            activeCrystals.Remove(this);

            var stats = PlayerStats.Instance;
            if (stats != null)
            {
                stats.AddCrystal(1);
                int cur = stats.Crystals;
                int req = stats.RequiredCrystalsForStage2;

                FloatingTextManager.ShowText(
                    $"💎 +1 KRISTAL ({cur}/{req})",
                    transform.position + Vector3.up * 0.9f,
                    new Color(0.3f, 0.95f, 1f, 1f),
                    1.8f
                );

                if (GameUIManager.Instance != null)
                {
                    if (cur >= req)
                    {
                        GameUIManager.Instance.ShowAnnouncement(
                            "💎 3/3 KRISTAL TERKUMPUL! 💎",
                            "Gerbang Stage 2 Terbuka! Pergi ke kanan untuk masuk ke Hutan Mistik Malam ➡️",
                            4.5f
                        );
                    }
                    else
                    {
                        GameUIManager.Instance.ShowAnnouncement(
                            $"💎 KRISTAL DIDAPAT ({cur}/{req})",
                            $"Kumpulkan {req - cur} kristal lagi dari monster Stage 1 untuk masuk Stage 2!",
                            2.4f
                        );
                    }
                }
            }

            Destroy(gameObject);
        }

        private static Sprite GetOrCreateCrystalSprite()
        {
            if (cachedCrystalSprite != null) return cachedCrystalSprite;

            int w = 20;
            int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0, 0, 0, 0);
            Color outline = new Color(0.05f, 0.14f, 0.28f, 1f);
            Color deepCyan = new Color(0.08f, 0.55f, 0.85f, 1f);
            Color brightCyan = new Color(0.28f, 0.92f, 1f, 1f);
            Color highlight = new Color(0.88f, 0.99f, 1f, 1f);

            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / 7.5f;
                    float ny = Mathf.Abs(y - cy) / 10.5f;
                    float diamond = nx + ny;

                    if (diamond > 1.08f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (diamond > 0.88f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (x < cx - 0.5f && y > cy - 1f && diamond < 0.65f)
                    {
                        tex.SetPixel(x, y, highlight);
                    }
                    else if (x <= cx)
                    {
                        tex.SetPixel(x, y, brightCyan);
                    }
                    else
                    {
                        tex.SetPixel(x, y, deepCyan);
                    }
                }
            }

            tex.Apply();
            cachedCrystalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return cachedCrystalSprite;
        }

        private static Sprite GetOrCreateAuraSprite()
        {
            if (cachedAuraSprite != null) return cachedAuraSprite;

            int size = 24;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            tex.Apply();
            cachedAuraSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return cachedAuraSprite;
        }
    }
}
