using UnityEngine;
using DaniGame.Player;

namespace DaniGame.Enemies
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class BatSonicWave : MonoBehaviour
    {
        [SerializeField] private float speed = 8.5f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private float lifeTime = 2.5f;

        private Vector2 direction = Vector2.left;
        private SpriteRenderer sr;

        public void Initialize(Vector2 dir, float waveDamage)
        {
            Initialize(dir, waveDamage, new Color(0.75f, 0.4f, 1f, 0.95f), speed, 1.4f);
        }

        public void Initialize(Vector2 dir, float waveDamage, Color tint, float customSpeed, float scale)
        {
            direction = dir.normalized;
            damage = waveDamage;
            speed = customSpeed;

            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            if (sr.sprite == null)
            {
                sr.sprite = CreateSonicWaveSprite();
            }

            sr.color = tint;
            sr.sortingOrder = 5;

            // Orient towards flight direction
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
            transform.localScale = new Vector3(scale, scale, 1f);

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.35f;

            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            transform.Translate(Vector3.right * speed * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var pStats = collision.GetComponentInParent<PlayerStats>();
            if (pStats != null && !pStats.isDead)
            {
                Vector2 knockback = new Vector2(direction.x * 5.5f, 2.5f);
                pStats.TakeDamage(damage, knockback);
                Destroy(gameObject);
                return;
            }

            var comp = collision.GetComponentInParent<CompanionAI>();
            if (comp != null && comp.IsActiveForCombat)
            {
                Vector2 knockback = new Vector2(direction.x * 4.5f, 2.0f);
                comp.TakeDamage(damage, knockback);
                Destroy(gameObject);
            }
        }

        private Sprite CreateSonicWaveSprite()
        {
            int w = 24;
            int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color coreCol = new Color(0.95f, 0.8f, 1f, 1f);
            Color midCol = new Color(0.65f, 0.25f, 0.95f, 0.9f);
            Color edgeCol = new Color(0.35f, 0.05f, 0.7f, 0.5f);
            Color clear = new Color(0, 0, 0, 0);

            Vector2 center = new Vector2(4f, h / 2f);
            float rInner = 8f;
            float rOuter = 12f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist >= rInner && dist <= rOuter && x >= 4)
                    {
                        float t = Mathf.Abs((dist - (rInner + rOuter) * 0.5f) / ((rOuter - rInner) * 0.5f));
                        Color col = Color.Lerp(coreCol, midCol, t);
                        tex.SetPixel(x, y, col);
                    }
                    else if (dist > rOuter && dist <= rOuter + 1.2f && x >= 4)
                    {
                        tex.SetPixel(x, y, edgeCol);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
