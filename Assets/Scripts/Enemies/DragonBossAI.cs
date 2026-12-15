using System.Collections;
using UnityEngine;
using DaniGame.Player;
using DaniGame.Core;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    public class DragonBossAI : EnemyBase
    {
        [Header("Boss Attacks")]
        [SerializeField] private float stompRadius = 4.5f;
        [SerializeField] private float fireBreathCooldown = 5.0f;
        [SerializeField] private GameObject fireBreathPrefab;

        private float fireBreathTimer = 2.0f;
        private float stompTimer = 0f;
        private bool isAttacking = false;
        private bool isEnraged = false;

        public bool IsEnraged => isEnraged;

        private bool hasAwakened = false;
        public bool HasAwakened => hasAwakened;

        protected override void Awake()
        {
            enemyName = "Dragon Boss Naga";
            tier = 4;
            baseMaxHealth = 480f;
            baseAttackDamage = 16f; // Balanced damage (was 32f) so fight is challenging but fair
            moveSpeed = 2.8f;
            detectionRange = 24f;
            attackRange = 3.2f;
            baseGoldMin = 500;
            baseGoldMax = 850;
            attackCooldown = 3.0f; // Gives player opening to attack
            stompRadius = 3.5f;
            fireBreathCooldown = 6.0f;

            transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            base.Awake();

            currentMaxHealth = 480f;
            currentHealth = 480f;
            currentDamage = 16f;
        }

        public void Awaken()
        {
            if (hasAwakened || IsDead) return;
            hasAwakened = true;
            gameObject.SetActive(true);

            if (anim != null && anim.HasClip("idle"))
            {
                anim.Play("idle");
            }

            CameraFollow2D.TriggerShake(0.4f, 0.5f);

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.RegisterBoss(this);
                GameUIManager.Instance.ShowBossBar(true);
                GameUIManager.Instance.ShowAnnouncement("🔥 DRAGON BOSS NAGA TERBANGUN! 🔥", "Kalahkan Naga Penjaga Gerbang!");
            }
        }

        protected override void Start()
        {
            base.Start();
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.RegisterBoss(this);
            }
        }

        private void Update()
        {
            if (IsDead) return;

            if (stompTimer > 0f) stompTimer -= Time.deltaTime;
            if (fireBreathTimer > 0f) fireBreathTimer -= Time.deltaTime;

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            // Check enrage state
            if (!isEnraged && (currentHealth / currentMaxHealth) <= 0.5f)
            {
                TriggerEnrage();
            }

            if (isAttacking) return;

            Transform combatTarget = AcquireCombatTarget(detectionRange + 6f);
            if (combatTarget == null) combatTarget = playerTransform;
            float distToTarget = combatTarget != null ? Vector2.Distance(transform.position, combatTarget.position) : float.MaxValue;
            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            // Once awakened or player enters arena, keep boss active and boss bar showing
            if (distToPlayer <= detectionRange || hasAwakened)
            {
                if (!hasAwakened) Awaken();

                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.ShowBossBar(true);
                    GameUIManager.Instance.UpdateBossBar(this);
                }

                HandleBossCombat(combatTarget, distToTarget);
            }
            else
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            }
        }

        private void HandleBossCombat(Transform target, float distToTarget)
        {
            float dirX = Mathf.Sign(target.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            // Priority 1: Fire breath ranged attack if cooldown ready
            if (fireBreathTimer <= 0f && distToTarget <= 22f)
            {
                StartCoroutine(FireBreathRoutine(target, dirX));
                return;
            }

            // Priority 2: Stomp if in melee range
            if (distToTarget <= attackRange)
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (stompTimer <= 0f)
                {
                    StartCoroutine(StompAttackRoutine(target, dirX));
                }
                else
                {
                    if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                }
            }
            else
            {
                // Walk towards target
                rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("walk")) anim.Play("walk");
            }
        }

        private IEnumerator StompAttackRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            stompTimer = attackCooldown;

            if (anim != null && anim.HasClip("stomp"))
            {
                anim.Play("stomp", true);
            }

            yield return new WaitForSeconds(0.4f);

            // Stomp impact!
            CameraFollow2D.TriggerShake(0.35f, 0.3f);
            FloatingTextManager.ShowText("STOMP!!", transform.position + Vector3.up * 2f, Color.red);

            // Ground impact damage against Player & active Companions near stomp
            if (!IsDead)
            {
                if (playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= stompRadius)
                {
                    DealDamageToTarget(playerTransform, currentDamage, new Vector2(dirX * 6f, 4f));
                }
                var tm = TeamManager.Instance;
                if (tm != null)
                {
                    var roster = tm.Roster;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var c = roster[i];
                        if (c != null && c.IsActiveForCombat && Vector2.Distance(transform.position, c.transform.position) <= stompRadius + 0.5f)
                        {
                            c.TakeDamage(currentDamage, new Vector2(dirX * 5f, 3.5f));
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.5f);
            isAttacking = false;
        }

        private IEnumerator FireBreathRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            fireBreathTimer = isEnraged ? (fireBreathCooldown * 0.75f) : fireBreathCooldown;

            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            if (anim != null && anim.HasClip("fire_breath"))
            {
                anim.Play("fire_breath", true);
            }

            yield return new WaitForSeconds(0.35f);

            int fireballCount = isEnraged ? 3 : 2;
            for (int i = 0; i < fireballCount; i++)
            {
                if (IsDead || target == null) break;

                Vector3 mouthPos = transform.position + new Vector3(dirX * 1.5f, 0.25f, 0);
                Vector2 targetDir = (target.position - mouthPos).normalized;
                // Add slight spread
                targetDir += new Vector2(0, (i - (fireballCount - 1) / 2f) * 0.12f);
                targetDir.Normalize();

                SpawnFireball(mouthPos, targetDir);

                yield return new WaitForSeconds(0.28f);
            }

            yield return new WaitForSeconds(0.4f);
            isAttacking = false;
        }

        private void SpawnFireball(Vector3 pos, Vector2 dir)
        {
            float fireballDmg = currentDamage * 0.85f; // ~13.6 dmg per fireball, very manageable & blockable!
            if (fireBreathPrefab != null)
            {
                var fb = Instantiate(fireBreathPrefab, pos, Quaternion.identity);
                fb.GetComponent<BossFireBreath>()?.Initialize(dir, fireballDmg);
            }
            else
            {
                var fbObj = new GameObject("FireBreath");
                fbObj.transform.position = pos;
                var fb = fbObj.AddComponent<BossFireBreath>();
                fb.Initialize(dir, fireballDmg);
            }
        }

        private void TriggerEnrage()
        {
            isEnraged = true;
            moveSpeed *= 1.35f;
            attackCooldown *= 0.7f;

            if (anim != null)
            {
                anim.FlashColor(new Color(1f, 0.2f, 0.2f, 1f), 1.0f);
            }

            FloatingTextManager.ShowText("NAGA ENRAGED!!", transform.position + Vector3.up * 3f, Color.red);
        }

        public override void TakeDamage(float damage, Vector2 knockback)
        {
            if (!hasAwakened) Awaken();

            base.TakeDamage(damage, knockback);

            if (!isEnraged && currentHealth <= (currentMaxHealth * 0.5f))
            {
                TriggerEnrage();
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowBossBar(true);
                GameUIManager.Instance.UpdateBossBar(this);
            }
        }

        protected override void Die()
        {
            base.Die();
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowBossBar(false);
                GameUIManager.Instance.ShowAnnouncement("🏆 NAGA BERHASIL DIKALAHKAN! 🏆", "Gerbang Terbuka! Silakan Lanjut ke Stage Berikutnya (+750 Gold) ➡️");
            }

            if (Wave.WaveManager.Instance != null)
            {
                Wave.WaveManager.Instance.NotifyBossDefeated();
            }
        }

        public override void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            base.ResetForNextWave(respawnPos, waveNumber);
            isEnraged = false;
            fireBreathTimer = 3.0f;
            stompTimer = 0f;
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.RegisterBoss(this);
            }
        }
    }
}
