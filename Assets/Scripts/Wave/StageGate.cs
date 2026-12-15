using System.Collections.Generic;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Wave
{
    public enum StageGateMode
    {
        CrystalsForStage2,
        Stage2BossForStage3
    }

    /// <summary>
    /// Physical barrier between Stage transitions:
    /// - Stage 1 -> Stage 2: Requires 3 Crystals collected from Stage 1 sectors.
    /// - Stage 2 -> Stage 3: Requires Thunder Drake Boss defeated.
    /// </summary>
    public class StageGate : MonoBehaviour
    {
        public static StageGate Instance { get; private set; }
        private static readonly List<StageGate> allGates = new List<StageGate>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            allGates.Clear();
        }

        [Header("Gate Configuration")]
        [SerializeField] private StageGateMode gateMode = StageGateMode.CrystalsForStage2;
        [SerializeField] private int requiredCrystals = 3;
        [SerializeField] private Sprite[] portalAnimFrames;

        private BoxCollider2D barrierCollider;
        private SpriteRenderer barrierBeamSr;
        private SpriteRenderer portalSpriteSr;
        private SpriteRenderer[] socketRenderers;
        private TextMesh statusLabel;

        private bool isUnlocked = false;
        private float lockedFeedbackCooldown = 0f;
        private float portalAnimTimer = 0f;
        private int portalFrameIdx = 0;
        private Transform playerTransform;

        public StageGateMode GateMode => gateMode;
        public bool IsUnlocked => isUnlocked;

        public void SetGateMode(StageGateMode mode)
        {
            gateMode = mode;
            BuildGateVisuals();
            RefreshCurrentGateState();
        }

        public void SetPortalFrames(Sprite[] frames)
        {
            portalAnimFrames = frames;
            BuildGateVisuals();
            RefreshCurrentGateState();
        }

        public static void RefreshAllGates()
        {
            allGates.RemoveAll(g => g == null);
            for (int i = 0; i < allGates.Count; i++)
            {
                allGates[i].RefreshCurrentGateState();
            }
        }

        private void Awake()
        {
            if (gateMode == StageGateMode.CrystalsForStage2 && Instance == null)
            {
                Instance = this;
            }
            if (!allGates.Contains(this)) allGates.Add(this);

            barrierCollider = GetComponent<BoxCollider2D>();
            if (barrierCollider == null)
            {
                barrierCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            barrierCollider.isTrigger = false;
            barrierCollider.size = new Vector2(1.4f, 16f);
            barrierCollider.offset = new Vector2(0f, 8f);

            BuildGateVisuals();
        }

        private void Start()
        {
            if (PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
                PlayerStats.Instance.OnCrystalsChanged -= HandleCrystalsChanged;
                PlayerStats.Instance.OnCrystalsChanged += HandleCrystalsChanged;
                requiredCrystals = PlayerStats.Instance.RequiredCrystalsForStage2;
            }
            RefreshCurrentGateState();
        }

        private void OnDestroy()
        {
            allGates.Remove(this);
            if (Instance == this) Instance = null;
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.OnCrystalsChanged -= HandleCrystalsChanged;
            }
        }

        private void BuildGateVisuals()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (c.name.StartsWith("Gate_"))
                {
                    if (Application.isPlaying) Destroy(c.gameObject);
                    else DestroyImmediate(c.gameObject);
                }
            }

            if (portalAnimFrames != null && portalAnimFrames.Length > 0 && portalAnimFrames[0] != null)
            {
                var pObj = new GameObject("Gate_AnimatedPortal");
                pObj.transform.SetParent(transform, false);
                pObj.transform.localScale = new Vector3(2.15f, 2.15f, 1f);
                portalSpriteSr = pObj.AddComponent<SpriteRenderer>();
                portalSpriteSr.sprite = portalAnimFrames[0];
                portalSpriteSr.sortingOrder = 2;
                pObj.transform.localPosition = new Vector3(0f, -portalSpriteSr.sprite.bounds.min.y * 2.15f, 0f);
            }

            var beamObj = new GameObject("Gate_EnergyBarrier");
            beamObj.transform.SetParent(transform, false);
            beamObj.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            barrierBeamSr = beamObj.AddComponent<SpriteRenderer>();
            barrierBeamSr.sprite = CreateSolidSprite(8, 32);
            barrierBeamSr.sortingOrder = 4;
            beamObj.transform.localScale = new Vector3(1.2f, 4.5f, 1f);

            if (gateMode == StageGateMode.CrystalsForStage2)
            {
                socketRenderers = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var orbObj = new GameObject($"Gate_Socket_{i + 1}");
                    orbObj.transform.SetParent(transform, false);
                    orbObj.transform.localPosition = new Vector3((i - 1) * 1.15f, 5.8f, 0f);
                    var sr = orbObj.AddComponent<SpriteRenderer>();
                    sr.sprite = CreateOrbSprite();
                    sr.sortingOrder = 5;
                    orbObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
                    socketRenderers[i] = sr;
                }
            }
            else
            {
                socketRenderers = new SpriteRenderer[1];
                var bossOrb = new GameObject("Gate_BossSeal");
                bossOrb.transform.SetParent(transform, false);
                bossOrb.transform.localPosition = new Vector3(0f, 5.8f, 0f);
                var sr = bossOrb.AddComponent<SpriteRenderer>();
                sr.sprite = CreateOrbSprite();
                sr.sortingOrder = 5;
                bossOrb.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
                socketRenderers[0] = sr;
            }

            var textObj = new GameObject("Gate_SignText");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 6.9f, 0f);
            statusLabel = textObj.AddComponent<TextMesh>();
            statusLabel.fontSize = 30;
            statusLabel.characterSize = 0.055f;
            statusLabel.anchor = TextAnchor.LowerCenter;
            statusLabel.alignment = TextAlignment.Center;
            var mr = textObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 15;
        }

        private void HandleCrystalsChanged(int current, int required)
        {
            requiredCrystals = required;
            RefreshCurrentGateState();
        }

        public void RefreshCurrentGateState()
        {
            if (gateMode == StageGateMode.CrystalsForStage2)
            {
                int cur = PlayerStats.Instance != null ? PlayerStats.Instance.Crystals : 0;
                RefreshGateVisualState(cur);
            }
            else
            {
                bool bossDefeated = WaveManager.Instance != null && WaveManager.Instance.IsStage2BossDefeated;
                RefreshBossGateVisualState(bossDefeated);
            }
        }

        private void RefreshGateVisualState(int currentCrystals)
        {
            isUnlocked = currentCrystals >= requiredCrystals;
            if (barrierCollider != null) barrierCollider.enabled = !isUnlocked;

            if (socketRenderers != null)
            {
                for (int i = 0; i < socketRenderers.Length; i++)
                {
                    if (socketRenderers[i] == null) continue;
                    bool lit = i < currentCrystals;
                    socketRenderers[i].color = lit
                        ? new Color(0.25f, 0.96f, 1f, 1f)
                        : new Color(0.25f, 0.25f, 0.35f, 0.75f);
                }
            }

            if (barrierBeamSr != null)
            {
                barrierBeamSr.color = isUnlocked
                    ? new Color(0.2f, 0.95f, 1f, 0.14f)
                    : new Color(0.85f, 0.2f, 0.45f, 0.55f);
            }

            if (portalSpriteSr != null)
            {
                portalSpriteSr.color = isUnlocked
                    ? Color.white
                    : new Color(0.55f, 0.45f, 0.65f, 0.7f);
            }

            if (statusLabel != null)
            {
                if (isUnlocked)
                {
                    statusLabel.text = "✨ GERBANG STAGE 2 TERBUKA ➡️";
                    statusLabel.color = new Color(0.35f, 1f, 0.85f, 1f);
                }
                else
                {
                    statusLabel.text = $"🔒 GERBANG STAGE 2 ({currentCrystals}/{requiredCrystals} KRISTAL)";
                    statusLabel.color = new Color(1f, 0.75f, 0.35f, 1f);
                }
            }
        }

        private void RefreshBossGateVisualState(bool unlocked)
        {
            isUnlocked = unlocked;
            if (barrierCollider != null) barrierCollider.enabled = !isUnlocked;

            if (socketRenderers != null && socketRenderers.Length > 0 && socketRenderers[0] != null)
            {
                socketRenderers[0].color = isUnlocked
                    ? new Color(0.85f, 0.45f, 1f, 1f)
                    : new Color(0.45f, 0.18f, 0.25f, 0.85f);
            }

            if (barrierBeamSr != null)
            {
                barrierBeamSr.color = isUnlocked
                    ? new Color(0.75f, 0.35f, 1f, 0.16f)
                    : new Color(0.9f, 0.25f, 0.75f, 0.55f);
            }

            if (portalSpriteSr != null)
            {
                portalSpriteSr.color = isUnlocked
                    ? Color.white
                    : new Color(0.55f, 0.35f, 0.65f, 0.72f);
            }

            if (statusLabel != null)
            {
                if (isUnlocked)
                {
                    statusLabel.text = "🔥 GERBANG STAGE 3 TERBUKA ➡️";
                    statusLabel.color = new Color(0.85f, 0.55f, 1f, 1f);
                }
                else
                {
                    statusLabel.text = "🔒 GERBANG STAGE 3 (Kalahkan Thunder Drake)";
                    statusLabel.color = new Color(1f, 0.65f, 0.4f, 1f);
                }
            }
        }

        private void Update()
        {
            if (lockedFeedbackCooldown > 0f) lockedFeedbackCooldown -= Time.deltaTime;

            if (playerTransform == null && PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
                PlayerStats.Instance.OnCrystalsChanged -= HandleCrystalsChanged;
                PlayerStats.Instance.OnCrystalsChanged += HandleCrystalsChanged;
                RefreshCurrentGateState();
            }

            if (gateMode == StageGateMode.Stage2BossForStage3 && !isUnlocked && WaveManager.Instance != null && WaveManager.Instance.IsStage2BossDefeated)
            {
                RefreshCurrentGateState();
            }

            if (portalSpriteSr != null && portalAnimFrames != null && portalAnimFrames.Length > 1)
            {
                portalAnimTimer += Time.deltaTime;
                float interval = isUnlocked ? 0.10f : 0.24f;
                if (portalAnimTimer >= interval)
                {
                    portalAnimTimer = 0f;
                    portalFrameIdx = (portalFrameIdx + 1) % portalAnimFrames.Length;
                    if (portalAnimFrames[portalFrameIdx] != null)
                    {
                        portalSpriteSr.sprite = portalAnimFrames[portalFrameIdx];
                    }
                }
            }

            if (barrierBeamSr != null)
            {
                float alpha = isUnlocked
                    ? 0.08f + 0.06f * Mathf.Sin(Time.time * 3f)
                    : 0.45f + 0.18f * Mathf.Sin(Time.time * 4f);
                Color c = barrierBeamSr.color;
                c.a = alpha;
                barrierBeamSr.color = c;
            }

            if (!isUnlocked && playerTransform != null && lockedFeedbackCooldown <= 0f)
            {
                float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
                if (dx <= 2.6f)
                {
                    ShowLockedWarning();
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!isUnlocked && lockedFeedbackCooldown <= 0f && collision.collider.GetComponentInParent<PlayerStats>() != null)
            {
                ShowLockedWarning();
            }
        }

        private void ShowLockedWarning()
        {
            lockedFeedbackCooldown = 2.2f;
            if (gateMode == StageGateMode.CrystalsForStage2)
            {
                int cur = PlayerStats.Instance != null ? PlayerStats.Instance.Crystals : 0;
                FloatingTextManager.ShowText(
                    $"🔒 Butuh 3 Kristal! ({cur}/{requiredCrystals})",
                    transform.position + Vector3.up * 2.5f,
                    new Color(1f, 0.6f, 0.25f, 1f),
                    1.8f
                );

                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.ShowAnnouncement(
                        "🔒 GERBANG STAGE 2 TERKUNCI 🔒",
                        $"Kumpulkan {requiredCrystals - cur} kristal lagi dari monster Stage 1 ({cur}/{requiredCrystals})!",
                        2.6f
                    );
                }
            }
            else
            {
                FloatingTextManager.ShowText(
                    "🔒 Kalahkan Boss Thunder Drake Dulu!",
                    transform.position + Vector3.up * 2.5f,
                    new Color(1f, 0.45f, 0.85f, 1f),
                    1.9f
                );

                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.ShowAnnouncement(
                        "🔒 GERBANG STAGE 3 TERKUNCI 🔒",
                        "Kalahkan Thunder Drake di Kuil Petir Stage 2 untuk membuka Gerbang Stage 3!",
                        2.6f
                    );
                }
            }
        }

        private static Sprite CreateSolidSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float edgeFade = 1f - Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edgeFade * 1.4f)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite CreateOrbSprite()
        {
            int size = 20;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d <= r * 0.72f) tex.SetPixel(x, y, Color.white);
                    else if (d <= r) tex.SetPixel(x, y, new Color(0.15f, 0.25f, 0.4f, 1f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
