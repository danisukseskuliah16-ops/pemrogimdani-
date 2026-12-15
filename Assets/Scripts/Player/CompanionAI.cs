using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Animation;
using DaniGame.Core;
using DaniGame.Enemies;
using DaniGame.UI;
using DaniGame.Wave;

namespace DaniGame.Player
{
    public enum CompanionRole
    {
        Ranger,
        Vanguard,
        Mage
    }

    public enum CompanionOrderMode
    {
        Aggressive, // Serbu musuh terdekat
        Guard,      // Jaga dekat Player
        Hold        // Tahan posisi saat ini
    }

    public enum CompanionStatus
    {
        WaitingRescue,
        Active,
        Benched,
        Downed
    }

    /// <summary>
    /// AI & progression controller for rescuable forest NPC companions.
    /// Supports rescue prompt, combat AI (melee/ranged/magic), weapon upgrading,
    /// customizable AI stance/benching, taking enemy damage, and Player revive!
    /// </summary>
    public class CompanionAI : MonoBehaviour
    {
        public const int MaxWeaponLevel = 6;

        [Header("Identity")]
        [SerializeField] private string companionId = "lyra";
        [SerializeField] private string displayName = "Lyra";
        [SerializeField] private string roleTitle = "Pemanah Rimba";
        [SerializeField] private CompanionRole role = CompanionRole.Ranger;
        [SerializeField] private int rescueStage = 1;
        [SerializeField] private string rescueLocationHint = "Hutan Emerald (sekitar x=122)";
        [SerializeField] private int followSlotIndex = 0;

        [Header("Hero Asset Folder")]
        [SerializeField] private string heroFolder = "05_Blonde_Ranger";
        [SerializeField] private string heroVariant = "Forest_Original";

        [Header("Progression & Live Stats")]
        [SerializeField] private int weaponLevel = 1;
        [SerializeField] private float maxHealth = 120f;
        [SerializeField] private float currentHealth = 120f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float defense = 12f;
        [SerializeField] private float moveSpeed = 5.8f;
        [SerializeField] private float attackRange = 7.5f;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField] private float critChance = 0.15f;

        [Header("Party Control State")]
        [SerializeField] private CompanionStatus status = CompanionStatus.WaitingRescue;
        [SerializeField] private CompanionOrderMode orderMode = CompanionOrderMode.Aggressive;
        [SerializeField] private int killCount = 0;
        [SerializeField] private int reviveCount = 0;

        private Rigidbody2D rb;
        private BoxCollider2D col;
        private SpriteRenderer sr;
        private FrameAnimation2D anim;
        private Transform playerTransform;

        private Transform overheadRoot;
        private Transform hpFillBar;
        private TextMesh statusBadgeText;
        private SpriteRenderer rescueBeaconSr;

        private float attackTimer = 0f;
        private float invulnTimer = 0f;
        private float collisionSyncTimer = 0f;
        private float holdPosX = 0f;
        private int specialAttackCounter = 0;
        private bool isAttacking = false;
        private bool facingRight = true;

        // Public Read-Only Properties for UI / TeamManager / Enemies
        public string CompanionId => companionId;
        public string DisplayName => displayName;
        public string RoleTitle => roleTitle;
        public CompanionRole Role => role;
        public int RescueStage => rescueStage;
        public string RescueLocationHint => rescueLocationHint;
        public string HeroFolder => heroFolder;
        public string HeroVariant => heroVariant;

        public int WeaponLevel => weaponLevel;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float AttackDamage => attackDamage;
        public float Defense => defense;
        public float MoveSpeed => moveSpeed;
        public float AttackRange => attackRange;
        public float CritChance => critChance;

        public CompanionStatus Status => status;
        public CompanionOrderMode OrderMode => orderMode;
        public int KillCount => killCount;
        public int ReviveCount => reviveCount;

        public bool IsRescued => status != CompanionStatus.WaitingRescue;
        public bool IsDowned => status == CompanionStatus.Downed;
        public bool IsBenched => status == CompanionStatus.Benched;
        public bool IsWaitingRescue => status == CompanionStatus.WaitingRescue;
        public bool IsActiveForCombat => status == CompanionStatus.Active && gameObject.activeInHierarchy;

        public void ConfigureHero(
            string id,
            string name,
            string title,
            CompanionRole heroRole,
            int stage,
            string hint,
            string folder,
            string variant,
            int slot)
        {
            companionId = id;
            displayName = name;
            roleTitle = title;
            role = heroRole;
            rescueStage = stage;
            rescueLocationHint = hint;
            heroFolder = folder;
            heroVariant = variant;
            followSlotIndex = slot;
            ApplyRoleBaseStats();
        }

        private void ApplyRoleBaseStats()
        {
            switch (role)
            {
                case CompanionRole.Vanguard:
                    maxHealth = 210f;
                    attackDamage = 24f;
                    defense = 35f;
                    moveSpeed = 5.4f;
                    attackRange = 2.4f;
                    attackCooldown = 1.05f;
                    critChance = 0.12f;
                    break;
                case CompanionRole.Mage:
                    maxHealth = 135f;
                    attackDamage = 26f;
                    defense = 14f;
                    moveSpeed = 5.6f;
                    attackRange = 8.4f;
                    attackCooldown = 1.35f;
                    critChance = 0.22f;
                    break;
                default: // Ranger
                    maxHealth = 145f;
                    attackDamage = 20f;
                    defense = 16f;
                    moveSpeed = 6.2f;
                    attackRange = 8.8f;
                    attackCooldown = 0.95f;
                    critChance = 0.25f;
                    break;
            }
            currentHealth = maxHealth;
        }

        public string GetWeaponName()
        {
            int idx = Mathf.Clamp(weaponLevel - 1, 0, 5);
            switch (role)
            {
                case CompanionRole.Vanguard:
                    return new[] { "Pedang Besi", "Pedang Ksatria", "Pedang Baja", "Pedang Paladin", "Pedang Rune", "Pedang Agung" }[idx];
                case CompanionRole.Mage:
                    return new[] { "Tongkat Murid", "Tongkat Safir", "Tongkat Bulan", "Tongkat Arcane", "Tongkat Abyss", "Tongkat Bintang" }[idx];
                default:
                    return new[] { "Busur Kayu", "Busur Pemburu", "Busur Angin", "Busur Elf", "Busur Badai", "Busur Astral" }[idx];
            }
        }

        public int GetUpgradeCost()
        {
            if (weaponLevel >= MaxWeaponLevel) return 0;
            return 55 + (weaponLevel - 1) * 65;
        }

        public string GetOrderModeLabel()
        {
            switch (orderMode)
            {
                case CompanionOrderMode.Guard: return "Jaga Player";
                case CompanionOrderMode.Hold: return "Tahan Posisi";
                default: return "Serbu Bebas";
            }
        }

        public string GetStatusLabel()
        {
            switch (status)
            {
                case CompanionStatus.WaitingRescue: return $"Menunggu di Stage {rescueStage}";
                case CompanionStatus.Downed: return "Pingsan (Butuh Revive!)";
                case CompanionStatus.Benched: return "Istirahat (Cadangan)";
                default: return "Aktif Bertarung";
            }
        }

        public Sprite GetPortraitSprite()
        {
            if (anim != null)
            {
                var sp = anim.GetClipFirstSprite("idle");
                if (sp != null) return sp;
            }
            return sr != null ? sr.sprite : null;
        }

        public static float GetRecommendedScaleForHero(string id, float fallbackScale = 0.66f)
        {
            if (string.IsNullOrEmpty(id)) return fallbackScale;
            if (id == "comp_lyra") return 0.68f;
            if (id == "comp_aldric") return 0.65f;
            if (id == "comp_selena") return 0.64f;
            return fallbackScale;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<BoxCollider2D>();
            sr = GetComponent<SpriteRenderer>();
            anim = GetComponent<FrameAnimation2D>();

            // Keep companion hero height cleanly proportioned with the Player Knight (~2.31u world)
            float targetScale = GetRecommendedScaleForHero(companionId, Mathf.Abs(transform.localScale.x));
            if (Mathf.Abs(Mathf.Abs(transform.localScale.x) - targetScale) > 0.02f)
            {
                float signX = transform.localScale.x < 0f ? -1f : 1f;
                transform.localScale = new Vector3(signX * targetScale, targetScale, 1f);
            }

            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            if (col.size.sqrMagnitude < 0.01f)
            {
                col.size = new Vector2(1.25f, 2.65f);
                col.offset = new Vector2(0f, -0.52f);
            }

            if (maxHealth <= 0f) ApplyRoleBaseStats();
            currentHealth = maxHealth;

            CreateOverheadUI();
        }

        private void Start()
        {
            GroundSnapUtility.SnapColliderAndTransformToGround(gameObject, 0.055f, GroundSnapUtility.GroundTopY);
            holdPosX = transform.position.x;

            if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
            if (TeamManager.Instance != null) TeamManager.Instance.RegisterCompanion(this);

            SyncPhysicsExclusions();
            RefreshOverheadUI();
        }

        private void Update()
        {
            if (attackTimer > 0f) attackTimer -= Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;

            collisionSyncTimer -= Time.deltaTime;
            if (collisionSyncTimer <= 0f)
            {
                collisionSyncTimer = 1.5f;
                SyncPhysicsExclusions();
            }

            if (playerTransform == null && PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
                SyncPhysicsExclusions();
            }

            if (status == CompanionStatus.WaitingRescue)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                if (playerTransform != null)
                {
                    SetFacing(playerTransform.position.x >= transform.position.x);
                }
                PulseBeacon();
                return;
            }

            if (status == CompanionStatus.Downed)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (rescueBeaconSr != null) PulseBeacon();
                return;
            }

            if (status == CompanionStatus.Benched)
            {
                return;
            }

            // Active status
            if (isAttacking) return;

            // Teleport catch-up if player went very far (e.g. passed portal or respawned)
            if (playerTransform != null && orderMode != CompanionOrderMode.Hold)
            {
                float distToPlayer = Mathf.Abs(playerTransform.position.x - transform.position.x);
                if (distToPlayer > 20f)
                {
                    TeleportNearPlayer();
                    return;
                }
            }

            EnemyBase target = AcquireNearestEnemy();
            if (target != null)
            {
                HandleCombatWithEnemy(target);
            }
            else
            {
                HandleIdleOrFollow();
            }
        }

        private void LateUpdate()
        {
            if (overheadRoot == null) return;
            overheadRoot.rotation = Quaternion.identity;
            Vector3 lossy = transform.lossyScale;
            float ax = Mathf.Max(0.05f, Mathf.Abs(lossy.x));
            float ay = Mathf.Max(0.05f, Mathf.Abs(lossy.y));
            overheadRoot.localScale = new Vector3(1f / ax, 1f / ay, 1f);
        }

        private EnemyBase AcquireNearestEnemy()
        {
            float maxSearchDist = orderMode == CompanionOrderMode.Aggressive ? 14f :
                                  (orderMode == CompanionOrderMode.Guard ? 9.5f : 8.5f);
            Vector2 anchor = (orderMode == CompanionOrderMode.Hold)
                ? new Vector2(holdPosX, transform.position.y)
                : (playerTransform != null ? (Vector2)playerTransform.position : (Vector2)transform.position);

            var all = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            EnemyBase best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < all.Length; i++)
            {
                var e = all[i];
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                float distAnchor = Vector2.Distance(anchor, e.transform.position);
                if (distAnchor > maxSearchDist) continue;

                float distSelf = Vector2.Distance(transform.position, e.transform.position);
                if (distSelf < bestScore)
                {
                    bestScore = distSelf;
                    best = e;
                }
            }
            return best;
        }

        private void HandleCombatWithEnemy(EnemyBase target)
        {
            float dx = target.transform.position.x - transform.position.x;
            float dirX = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : (facingRight ? 1f : -1f);
            SetFacing(dirX > 0f);

            float absDx = Mathf.Abs(dx);
            float dist2D = Vector2.Distance(transform.position, target.transform.position);

            if (role != CompanionRole.Vanguard && dist2D < 2.1f && orderMode != CompanionOrderMode.Hold)
            {
                // Ranged/Mage kites slightly backward to shoot clearly
                float retreatDir = -dirX;
                if (WouldCrossLockedGate(transform.position.x + retreatDir * 1.2f)) retreatDir = 0f;
                rb.linearVelocity = new Vector2(retreatDir * (moveSpeed * 0.72f), rb.linearVelocity.y);
                PlayWalkClip();
                if (attackTimer <= 0f) StartCoroutine(PerformAttackRoutine(target, dirX));
                return;
            }

            if (absDx > attackRange * 0.92f)
            {
                if (orderMode == CompanionOrderMode.Hold && Mathf.Abs(transform.position.x - holdPosX) > 2.2f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    PlayIdleClip();
                }
                else if (!WouldCrossLockedGate(transform.position.x + dirX * 1.1f))
                {
                    rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                    PlayWalkClip();
                }
                else
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    PlayIdleClip();
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (attackTimer <= 0f)
                {
                    StartCoroutine(PerformAttackRoutine(target, dirX));
                }
                else
                {
                    PlayIdleClip();
                }
            }
        }

        private void HandleIdleOrFollow()
        {
            float targetX = transform.position.x;
            if (orderMode == CompanionOrderMode.Hold)
            {
                targetX = holdPosX;
            }
            else if (playerTransform != null)
            {
                float slotSpacing = 2.0f + followSlotIndex * 1.35f;
                float pDir = 1f;
                var pSr = playerTransform.GetComponent<SpriteRenderer>();
                if (pSr != null && pSr.flipX) pDir = -1f;

                if (role == CompanionRole.Vanguard && orderMode == CompanionOrderMode.Aggressive)
                {
                    // Vanguard stands slightly ahead of Player
                    targetX = playerTransform.position.x + pDir * 1.8f;
                }
                else
                {
                    targetX = playerTransform.position.x - pDir * slotSpacing;
                }
            }

            float dx = targetX - transform.position.x;
            if (Mathf.Abs(dx) > 0.65f && !WouldCrossLockedGate(transform.position.x + Mathf.Sign(dx) * 0.9f))
            {
                float speedMult = Mathf.Abs(dx) > 5f ? 1.15f : 0.9f;
                rb.linearVelocity = new Vector2(Mathf.Sign(dx) * (moveSpeed * speedMult), rb.linearVelocity.y);
                SetFacing(dx > 0f);
                PlayWalkClip();
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (playerTransform != null)
                {
                    var pSr = playerTransform.GetComponent<SpriteRenderer>();
                    SetFacing(pSr == null || !pSr.flipX);
                }
                PlayIdleClip();
            }
        }

        private IEnumerator PerformAttackRoutine(EnemyBase target, float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;
            specialAttackCounter++;

            if (anim != null && anim.HasClip("attack"))
            {
                anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.22f);

            if (status != CompanionStatus.Active)
            {
                isAttacking = false;
                yield break;
            }

            bool isCrit = UnityEngine.Random.value <= critChance;
            float dmg = attackDamage * (isCrit ? 1.5f : 1f);

            if (role == CompanionRole.Vanguard)
            {
                rb.linearVelocity = new Vector2(dirX * 5.2f, rb.linearVelocity.y);
                Vector2 hitPos = (Vector2)transform.position + new Vector2(dirX * 1.35f, 0f);
                Collider2D[] hits = Physics2D.OverlapCircleAll(hitPos, attackRange + 0.6f);
                HashSet<EnemyBase> struck = new HashSet<EnemyBase>();
                foreach (var h in hits)
                {
                    var e = h.GetComponentInParent<EnemyBase>();
                    if (e != null && !e.IsDead && !struck.Contains(e))
                    {
                        struck.Add(e);
                        bool wasDead = e.IsDead;
                        e.TakeDamage(dmg, new Vector2(dirX * 5.5f, 2.8f));
                        if (!wasDead && e.IsDead) RegisterKill();
                    }
                }
            }
            else if (target != null && !target.IsDead)
            {
                Vector3 origin = transform.position + new Vector3(dirX * 0.6f, 0.25f, 0f);
                Vector2 aim = ((target.transform.position + Vector3.up * 0.2f) - origin).normalized;

                var projObj = new GameObject($"{displayName}_Shot");
                projObj.transform.position = origin;
                var proj = projObj.AddComponent<CompanionProjectile>();

                if (role == CompanionRole.Mage)
                {
                    proj.Initialize(this, aim, dmg, new Color(0.85f, 0.45f, 1f, 1f), 11.5f, 1.35f, 2.3f, false);

                    // Every 3rd Arcane attack restores a tiny bit of team HP
                    if (specialAttackCounter % 3 == 0 && PlayerStats.Instance != null && !PlayerStats.Instance.isDead)
                    {
                        float healAmt = 5f + weaponLevel * 2f;
                        PlayerStats.Instance.Heal(healAmt);
                        HealSelf(healAmt);
                    }
                }
                else
                {
                    proj.Initialize(this, aim, dmg, new Color(0.45f, 1f, 0.72f, 1f), 15.5f, 1.25f, 0f, true);
                }
            }

            yield return new WaitForSeconds(0.24f);
            isAttacking = false;
        }

        public void TakeDamage(float damage, Vector2 knockback)
        {
            if (status != CompanionStatus.Active || invulnTimer > 0f) return;

            invulnTimer = 0.52f;
            float dmgMultiplier = 100f / (100f + Mathf.Max(0f, defense));
            float finalDmg = Mathf.Max(2f, damage * dmgMultiplier);

            currentHealth = Mathf.Max(0f, currentHealth - finalDmg);
            if (anim != null) anim.FlashColor(new Color(1f, 0.4f, 0.4f, 1f), 0.14f);
            if (rb != null) rb.linearVelocity = knockback * 0.4f;

            FloatingTextManager.ShowText($"-{Mathf.RoundToInt(finalDmg)}", transform.position + Vector3.up * 1.1f, new Color(1f, 0.55f, 0.35f, 1f), 0.9f);
            RefreshOverheadUI();

            if (currentHealth <= 0f)
            {
                EnterDownedState();
            }
        }

        private void EnterDownedState()
        {
            status = CompanionStatus.Downed;
            isAttacking = false;
            currentHealth = 0f;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (anim != null && anim.HasClip("death"))
            {
                anim.Play("death", true);
            }

            FloatingTextManager.ShowText($"💀 {displayName} PINGSAN!", transform.position + Vector3.up * 1.6f, new Color(1f, 0.3f, 0.3f, 1f), 2.2f);
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowAnnouncement($"⚠️ REKAN PINGSAN: {displayName}!", "Dekati dan tekan [E] / Tombol REVIVE untuk membangkitkannya!", 2.5f);
            }
            RefreshOverheadUI();
        }

        public void Rescue()
        {
            if (status != CompanionStatus.WaitingRescue) return;

            status = CompanionStatus.Active;
            currentHealth = maxHealth;
            isAttacking = false;
            holdPosX = transform.position.x;

            SyncPhysicsExclusions();
            RefreshOverheadUI();

            FloatingTextManager.ShowText($"🎉 {displayName} BERGABUNG!", transform.position + Vector3.up * 1.8f, new Color(0.35f, 1f, 0.8f, 1f), 2.5f);
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowAnnouncement(
                    $"🤝 REKAN BARU: {displayName.ToUpper()} ({roleTitle})!",
                    $"Senjata: {GetWeaponName()} | Cek Menu [👥 Tim] untuk atur & upgrade!",
                    3.2f
                );
            }
            if (PlayerStats.Instance != null && !PlayerStats.Instance.isDead)
            {
                PlayerStats.Instance.Heal(20f);
            }
        }

        public bool Revive(float hpFraction = 0.85f)
        {
            if (status != CompanionStatus.Downed) return false;

            status = CompanionStatus.Active;
            currentHealth = Mathf.Round(maxHealth * Mathf.Clamp(hpFraction, 0.25f, 1f));
            reviveCount++;
            invulnTimer = 1.4f;
            isAttacking = false;

            GroundSnapUtility.SnapTransformYToGround(gameObject, GroundSnapUtility.GroundTopY);
            if (anim != null && anim.HasClip("idle")) anim.Play("idle", true);
            if (anim != null) anim.FlashColor(new Color(0.4f, 1f, 0.7f, 1f), 0.3f);

            SyncPhysicsExclusions();
            RefreshOverheadUI();

            FloatingTextManager.ShowText($"💚 {displayName} BANGKIT!", transform.position + Vector3.up * 1.7f, new Color(0.35f, 1f, 0.65f, 1f), 2.1f);
            return true;
        }

        public void HealSelf(float amount)
        {
            if (status != CompanionStatus.Active) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            RefreshOverheadUI();
        }

        public void UpgradeWeaponFromMenu()
        {
            if (weaponLevel >= MaxWeaponLevel) return;
            weaponLevel++;
            attackDamage += (role == CompanionRole.Mage ? 8f : (role == CompanionRole.Ranger ? 7f : 6f));
            maxHealth += (role == CompanionRole.Vanguard ? 38f : 22f);
            defense += (role == CompanionRole.Vanguard ? 6f : 3f);
            critChance = Mathf.Min(0.65f, critChance + 0.03f);
            currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.35f);

            if (anim != null) anim.FlashColor(new Color(1f, 0.9f, 0.3f, 1f), 0.28f);
            FloatingTextManager.ShowText($"⚒️ {displayName}: {GetWeaponName()}!", transform.position + Vector3.up * 1.7f, Color.yellow, 2.0f);
            RefreshOverheadUI();
        }

        public void SetOrderMode(CompanionOrderMode mode)
        {
            orderMode = mode;
            if (mode == CompanionOrderMode.Hold)
            {
                holdPosX = transform.position.x;
            }
            RefreshOverheadUI();
        }

        public void SetBenched(bool bench)
        {
            if (!IsRescued) return;
            if (bench)
            {
                status = CompanionStatus.Benched;
                isAttacking = false;
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.simulated = false;
                }
                if (sr != null) sr.enabled = false;
                if (col != null) col.enabled = false;
                if (overheadRoot != null) overheadRoot.gameObject.SetActive(false);
            }
            else
            {
                if (currentHealth <= 0f)
                {
                    status = CompanionStatus.Downed;
                }
                else
                {
                    status = CompanionStatus.Active;
                }
                if (rb != null) rb.simulated = true;
                if (sr != null) sr.enabled = true;
                if (col != null) col.enabled = true;
                if (overheadRoot != null) overheadRoot.gameObject.SetActive(true);
                TeleportNearPlayer();
                SyncPhysicsExclusions();
            }
            RefreshOverheadUI();
        }

        public void TeleportNearPlayer()
        {
            if (playerTransform == null && PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
            if (playerTransform == null) return;

            float offset = (followSlotIndex % 2 == 0 ? -1.8f : 1.8f) * (1f + followSlotIndex * 0.35f);
            Vector3 target = new Vector3(playerTransform.position.x + offset, transform.position.y, 0f);
            transform.position = target;
            GroundSnapUtility.SnapTransformYToGround(gameObject, GroundSnapUtility.GroundTopY);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            holdPosX = transform.position.x;
        }

        public void RegisterKill()
        {
            killCount++;
        }

        private void SetFacing(bool right)
        {
            facingRight = right;
            if (anim != null) anim.SetFacing(right);
            else if (sr != null) sr.flipX = !right;
        }

        private void PlayIdleClip()
        {
            if (anim != null && anim.HasClip("idle")) anim.Play("idle");
        }

        private void PlayWalkClip()
        {
            if (anim == null) return;
            if (anim.HasClip("walk")) anim.Play("walk");
            else if (anim.HasClip("idle")) anim.Play("idle");
        }

        private bool WouldCrossLockedGate(float nextX)
        {
            var gates = FindObjectsByType<StageGate>(FindObjectsSortMode.None);
            float curX = transform.position.x;
            for (int i = 0; i < gates.Length; i++)
            {
                var g = gates[i];
                if (g == null || g.IsUnlocked) continue;
                float gx = g.transform.position.x;
                if ((curX < gx && nextX >= gx - 0.8f) || (curX > gx && nextX <= gx + 0.8f))
                {
                    return true;
                }
            }
            return false;
        }

        public void SyncPhysicsExclusions()
        {
            if (col == null) return;

            if (PlayerStats.Instance != null)
            {
                var pCol = PlayerStats.Instance.GetComponent<Collider2D>();
                if (pCol != null) Physics2D.IgnoreCollision(col, pCol, true);
            }

            var comps = FindObjectsByType<CompanionAI>(FindObjectsSortMode.None);
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i] != this && comps[i].col != null)
                {
                    Physics2D.IgnoreCollision(col, comps[i].col, true);
                }
            }

            // Do not snag physically on monster solid colliders
            var enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null) continue;
                var eCol = enemies[i].GetComponent<Collider2D>();
                if (eCol != null) Physics2D.IgnoreCollision(col, eCol, true);
            }
        }

        private void CreateOverheadUI()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var ch = transform.GetChild(i);
                if (ch.name == "CompanionOverhead" || ch.name == "RescueBeacon") Destroy(ch.gameObject);
            }

            float absScaleY = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
            float visualTopLocal = col != null ? Mathf.Max(col.offset.y + col.size.y * 0.5f, 1.35f) : (1.55f / absScaleY);
            float topOffset = visualTopLocal + (0.45f / absScaleY);

            var rootObj = new GameObject("CompanionOverhead");
            rootObj.transform.SetParent(transform, false);
            rootObj.transform.localPosition = new Vector3(0f, topOffset, 0f);
            overheadRoot = rootObj.transform;

            int bw = 44, bh = 5;
            float halfW = (bw / 32f) * 0.5f;

            var bgObj = new GameObject("CHP_BG");
            bgObj.transform.SetParent(overheadRoot, false);
            var bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = MakeRectSprite(bw + 4, bh + 4, new Color(0.05f, 0.08f, 0.14f, 0.92f));
            bgSr.sortingOrder = 10;

            var fillObj = new GameObject("CHP_Fill");
            fillObj.transform.SetParent(overheadRoot, false);
            fillObj.transform.localPosition = new Vector3(-halfW, 0f, 0f);
            var fillSr = fillObj.AddComponent<SpriteRenderer>();
            fillSr.sprite = MakeLeftPivotSprite(bw, bh, new Color(0.22f, 0.92f, 0.72f, 1f));
            fillSr.sortingOrder = 11;
            hpFillBar = fillObj.transform;

            var lblObj = new GameObject("CHP_Label");
            lblObj.transform.SetParent(overheadRoot, false);
            lblObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            statusBadgeText = lblObj.AddComponent<TextMesh>();
            statusBadgeText.fontSize = 26;
            statusBadgeText.characterSize = 0.042f;
            statusBadgeText.anchor = TextAnchor.LowerCenter;
            statusBadgeText.alignment = TextAlignment.Center;
            var mr = lblObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 18;

            // Subtle rescue beacon ring at feet
            var bObj = new GameObject("RescueBeacon");
            bObj.transform.SetParent(transform, false);
            bObj.transform.localPosition = new Vector3(0f, col != null ? (col.offset.y - col.size.y * 0.5f + 0.08f) : -1.8f, 0f);
            rescueBeaconSr = bObj.AddComponent<SpriteRenderer>();
            rescueBeaconSr.sprite = MakeBeaconSprite();
            rescueBeaconSr.sortingOrder = 1;
            rescueBeaconSr.color = new Color(0.35f, 0.96f, 1f, 0.75f);
        }

        private void RefreshOverheadUI()
        {
            if (hpFillBar != null)
            {
                float pct = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));
                hpFillBar.localScale = new Vector3(pct, 1f, 1f);
            }

            if (statusBadgeText != null)
            {
                if (status == CompanionStatus.WaitingRescue)
                {
                    statusBadgeText.text = $"🆘 {displayName}\n[E] Selamatkan";
                    statusBadgeText.color = new Color(1f, 0.88f, 0.3f, 1f);
                }
                else if (status == CompanionStatus.Downed)
                {
                    statusBadgeText.text = $"💀 {displayName}\n[E] REVIVE";
                    statusBadgeText.color = new Color(1f, 0.35f, 0.35f, 1f);
                }
                else
                {
                    statusBadgeText.text = $"★ {displayName} Lv.{weaponLevel}";
                    statusBadgeText.color = new Color(0.45f, 1f, 0.85f, 1f);
                }
            }

            if (rescueBeaconSr != null)
            {
                rescueBeaconSr.gameObject.SetActive(status == CompanionStatus.WaitingRescue || status == CompanionStatus.Downed);
            }
        }

        private void PulseBeacon()
        {
            if (rescueBeaconSr == null) return;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            rescueBeaconSr.color = status == CompanionStatus.Downed
                ? new Color(1f, 0.3f, 0.3f, pulse)
                : new Color(0.35f, 0.96f, 1f, pulse);
        }

        private static Sprite MakeRectSprite(int w, int h, Color c)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite MakeLeftPivotSprite(int w, int h, Color c)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 32f);
        }

        private static Sprite MakeBeaconSprite()
        {
            int w = 48, h = 14;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - c.x) / (w * 0.45f);
                    float ny = (y - c.y) / (h * 0.45f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d >= 0.6f && d <= 1.0f) tex.SetPixel(x, y, Color.white);
                    else if (d < 0.6f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.25f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
