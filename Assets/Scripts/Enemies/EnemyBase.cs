using System;
using System.Collections;
using UnityEngine;
using DaniGame.Animation;
using DaniGame.Core;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    public abstract class EnemyBase : MonoBehaviour
    {
        [Header("Identity & Tier")]
        [SerializeField] protected string enemyName = "Musuh";
        [SerializeField] protected int tier = 1; // 1: Skeleton White, 2: Kobold, 3: Skeleton Yellow, 4: Boss

        [Header("Base Stats")]
        [SerializeField] protected float baseMaxHealth = 50f;
        [SerializeField] protected float baseAttackDamage = 10f;
        [SerializeField] protected float moveSpeed = 3.5f;
        [SerializeField] protected float detectionRange = 10f;
        [SerializeField] protected float attackRange = 1.4f;
        [SerializeField] protected float attackCooldown = 1.5f;

        [Header("Gold Drops (Base)")]
        [SerializeField] protected int baseGoldMin = 15;
        [SerializeField] protected int baseGoldMax = 30;

        protected float currentHealth;
        protected float currentMaxHealth;
        protected float currentDamage;
        protected int currentGoldMin;
        protected int currentGoldMax;
        protected int currentLevel = 1;

        public bool IsDead { get; protected set; } = false;
        public int Tier => tier;
        public string EnemyName => enemyName;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => currentMaxHealth;
        public int Level => currentLevel;

        public event Action<EnemyBase> OnEnemyDied;

        protected Rigidbody2D rb;
        protected Collider2D col;
        protected FrameAnimation2D anim;
        protected Transform playerTransform;
        protected Vector3 initialPosition;

        // Overhead HP Bar
        private Transform hpBarRoot;
        private Transform hpBarFill;
        private Transform hpBarLagFill;
        private TextMesh hpBarText;
        private float lagHealthPct = 1f;
        private float headOffset = 1.6f;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            anim = GetComponent<FrameAnimation2D>();
            initialPosition = transform.position;

            if (rb != null)
            {
                rb.gravityScale = 3.5f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }

            ApplyWaveScaling(1);
            CreateOverheadHealthBar();
        }

        protected virtual void Start()
        {
            FindPlayer();
            if (rb == null || rb.gravityScale > 0.05f)
            {
                GroundSnapUtility.SnapColliderAndTransformToGround(gameObject);
                initialPosition = transform.position;
                CreateOverheadHealthBar();
            }
        }

        /// <summary>
        /// Finds the closest alive hero target (Player or active Forest Companion) within maxDist.
        /// Note: Dragon/Thunder bosses still check Player proximity for Awakening/Boss Bar.
        /// </summary>
        protected Transform AcquireCombatTarget(float maxDist)
        {
            Transform best = null;
            float bestDist = maxDist;

            if (playerTransform == null) FindPlayer();
            if (playerTransform != null)
            {
                var pStats = playerTransform.GetComponent<PlayerStats>();
                if (pStats != null && !pStats.isDead)
                {
                    float d = Vector2.Distance(transform.position, playerTransform.position);
                    if (d <= bestDist)
                    {
                        bestDist = d;
                        best = playerTransform;
                    }
                }
            }

            var tm = TeamManager.Instance;
            if (tm != null)
            {
                var roster = tm.Roster;
                for (int i = 0; i < roster.Count; i++)
                {
                    var c = roster[i];
                    if (c == null || !c.IsActiveForCombat) continue;
                    float d = Vector2.Distance(transform.position, c.transform.position);
                    // Vanguard tanks slightly draw aggro if nearly as close
                    float weightedDist = c.Role == CompanionRole.Vanguard ? d * 0.88f : d;
                    if (d <= maxDist && weightedDist < bestDist)
                    {
                        bestDist = weightedDist;
                        best = c.transform;
                    }
                }
            }

            return best != null ? best : playerTransform;
        }

        protected bool DealDamageToTarget(Transform target, float dmg, Vector2 knockback)
        {
            if (target == null) return false;

            var pStats = target.GetComponent<PlayerStats>();
            if (pStats != null)
            {
                if (pStats.isDead) return false;
                pStats.TakeDamage(dmg, knockback);
                return true;
            }

            var comp = target.GetComponent<CompanionAI>();
            if (comp != null && comp.IsActiveForCombat)
            {
                comp.TakeDamage(dmg, knockback);
                return true;
            }

            return false;
        }

        protected void FindPlayer()
        {
            if (PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
            }
            else
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
        }

        public virtual void ApplyWaveScaling(int waveNumber)
        {
            currentLevel = waveNumber;
            float hpMult = 1f + (waveNumber - 1) * 0.35f;
            float dmgMult = 1f + (waveNumber - 1) * 0.25f;
            float goldMult = 1f + (waveNumber - 1) * 0.5f;

            currentMaxHealth = baseMaxHealth * hpMult;
            currentHealth = currentMaxHealth;
            currentDamage = baseAttackDamage * dmgMult;
            currentGoldMin = Mathf.RoundToInt(baseGoldMin * goldMult);
            currentGoldMax = Mathf.RoundToInt(baseGoldMax * goldMult);

            if (hpBarText != null)
            {
                hpBarText.text = $"Lv.{currentLevel} {enemyName}";
            }

            UpdateHealthBar(instant: true);
        }

        public virtual void TakeDamage(float damage, Vector2 knockback)
        {
            if (IsDead) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            UpdateHealthBar(instant: false);

            if (GameUIManager.Instance != null && tier < 4)
            {
                GameUIManager.Instance.RegisterTargetEnemy(this);
            }

            if (anim != null) anim.FlashColor(Color.white, 0.12f);
            if (rb != null && tier < 4) // Boss is immune to standard knockback
            {
                rb.linearVelocity = knockback;
            }

            FloatingTextManager.ShowText($"-{Mathf.RoundToInt(damage)}", transform.position + Vector3.up * 1.0f, Color.yellow);

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                if (anim != null && anim.HasClip("hurt"))
                {
                    anim.Play("hurt", true);
                }
            }
        }

        protected virtual void Die()
        {
            if (IsDead) return;
            IsDead = true;

            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (col != null) col.enabled = false;
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);

            int goldDropped = UnityEngine.Random.Range(currentGoldMin, currentGoldMax + 1);
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.AddGold(goldDropped);
            }

            OnEnemyDied?.Invoke(this);

            if (anim != null && anim.HasClip("die"))
            {
                anim.Play("die", true, () =>
                {
                    StartCoroutine(FadeAndDisableRoutine());
                });
            }
            else
            {
                StartCoroutine(FadeAndDisableRoutine());
            }
        }

        protected IEnumerator FadeAndDisableRoutine()
        {
            yield return new WaitForSeconds(0.6f);
            gameObject.SetActive(false);
        }

        public virtual void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            transform.position = respawnPos;
            gameObject.SetActive(true);
            IsDead = false;

            if (col != null) col.enabled = true;
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(true);

            ApplyWaveScaling(waveNumber);

            if (anim != null && anim.HasClip("idle"))
            {
                anim.Play("idle", true);
            }
        }

        private void CreateOverheadHealthBar()
        {
            if (tier == 4) return; // Boss uses screen-wide boss bar

            // 1. Clean up duplicate/existing OverheadHP children (crucial for cloned enemy templates!)
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "OverheadHP")
                {
                    Destroy(child.gameObject);
                }
            }

            // 2. Dynamic head offset calculated from collider height (converted to local space)
            float absScaleY = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.1f);
            if (col != null)
            {
                headOffset = ((col.bounds.size.y * 0.55f) + 0.35f) / absScaleY;
            }
            else
            {
                headOffset = (tier == 3 ? 2.1f : 1.6f) / absScaleY;
            }

            var rootObj = new GameObject("OverheadHP");
            rootObj.transform.SetParent(transform);
            rootObj.transform.localPosition = new Vector3(0, headOffset, 0);
            hpBarRoot = rootObj.transform;

            int barWidth = 46;
            int barHeight = 6;
            float ppu = 32f;
            float worldHalfW = (barWidth / ppu) * 0.5f;

            // Background Frame (Dark Charcoal with crisp border)
            var bgObj = new GameObject("HP_BG");
            bgObj.transform.SetParent(hpBarRoot);
            bgObj.transform.localPosition = Vector3.zero;
            var bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = CreateBarBorderSprite(barWidth + 4, barHeight + 4, new Color(0.06f, 0.08f, 0.12f, 0.95f), new Color(0.35f, 0.45f, 0.58f, 1f));
            bgSr.sortingOrder = 10;

            // Lag Bar (Damage Ghost Trail - Glowing Amber)
            var lagObj = new GameObject("HP_Lag");
            lagObj.transform.SetParent(hpBarRoot);
            lagObj.transform.localPosition = new Vector3(-worldHalfW, 0, 0);
            var lagSr = lagObj.AddComponent<SpriteRenderer>();
            lagSr.sprite = CreateBarFillSprite(barWidth, barHeight, new Color(1f, 0.75f, 0.18f, 1f));
            lagSr.sortingOrder = 11;
            hpBarLagFill = lagObj.transform;

            // Active Fill (Vibrant Crimson Red)
            var fillObj = new GameObject("HP_Fill");
            fillObj.transform.SetParent(hpBarRoot);
            fillObj.transform.localPosition = new Vector3(-worldHalfW, 0, 0);
            var fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = CreateBarFillSprite(barWidth, barHeight, new Color(0.96f, 0.18f, 0.25f, 1f));
            fillSr.sortingOrder = 12;
            hpBarFill = fillObj.transform;

            // Overhead Level & Name Label
            var textObj = new GameObject("HP_Name");
            textObj.transform.SetParent(hpBarRoot);
            textObj.transform.localPosition = new Vector3(0, 0.22f, 0);
            hpBarText = textObj.AddComponent<TextMesh>();
            hpBarText.text = $"Lv.{currentLevel} {enemyName}";
            hpBarText.fontSize = 28;
            hpBarText.characterSize = 0.038f;
            hpBarText.anchor = TextAnchor.LowerCenter;
            hpBarText.alignment = TextAlignment.Center;
            hpBarText.color = tier == 3 ? new Color(1f, 0.88f, 0.35f, 1f) : Color.white;
            var mr = textObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 20;
            }

            UpdateHealthBar(instant: true);
        }

        protected virtual void LateUpdate()
        {
            if (hpBarRoot == null || tier == 4) return;

            // Animate lag bar smoothly down towards current health percentage
            if (hpBarLagFill != null)
            {
                float targetPct = Mathf.Clamp01(currentHealth / Mathf.Max(currentMaxHealth, 1f));
                if (lagHealthPct > targetPct)
                {
                    lagHealthPct = Mathf.MoveTowards(lagHealthPct, targetPct, Time.deltaTime * 0.75f);
                    hpBarLagFill.localScale = new Vector3(lagHealthPct, 1f, 1f);
                }
                else
                {
                    lagHealthPct = targetPct;
                    hpBarLagFill.localScale = new Vector3(lagHealthPct, 1f, 1f);
                }
            }

            // Lock rotation and compensate for any negative parent scale
            hpBarRoot.rotation = Quaternion.identity;
            Vector3 lossy = transform.lossyScale;
            float absX = Mathf.Abs(lossy.x);
            float absY = Mathf.Abs(lossy.y);
            if (absX > 0.001f && absY > 0.001f)
            {
                hpBarRoot.localScale = new Vector3(1f / absX, 1f / absY, 1f);
            }
        }

        protected void UpdateHealthBar(bool instant = false)
        {
            float pct = Mathf.Clamp01(currentHealth / Mathf.Max(currentMaxHealth, 1f));
            if (hpBarFill != null)
            {
                hpBarFill.localScale = new Vector3(pct, 1f, 1f);
            }
            if (instant && hpBarLagFill != null)
            {
                lagHealthPct = pct;
                hpBarLagFill.localScale = new Vector3(pct, 1f, 1f);
            }
        }

        private Sprite CreateBarFillSprite(int width, int height, Color color)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < height; y++)
            {
                Color rowCol = (y >= height - 2) ? Color.Lerp(color, Color.white, 0.35f) : color;
                for (int x = 0; x < width; x++)
                {
                    tex.SetPixel(x, y, rowCol);
                }
            }
            tex.Apply();
            // Pivot is (0f, 0.5f) -> LEFT EDGE! This makes it drain cleanly from right to left!
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), 32f);
        }

        private Sprite CreateBarBorderSprite(int width, int height, Color fill, Color border)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isBorder = (x == 0 || x == width - 1 || y == 0 || y == height - 1);
                    tex.SetPixel(x, y, isBorder ? border : fill);
                }
            }
            tex.Apply();
            // Pivot is (0.5f, 0.5f) -> CENTERED!
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
        }

        public Vector3 GetInitialPosition() => initialPosition;
    }
}
