using System.Collections;
using UnityEngine;
using DaniGame.Core;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    /// <summary>
    /// Final Boss of Stage 2 (Mystic Night Forest): Thunder Drake.
    /// Uses Boss Health Bar, electric projectile volleys, lightning dash lunge, and Enrage at 50% HP.
    /// </summary>
    public class ThunderDrakeBossAI : EnemyBase
    {
        [Header("Thunder Drake Settings")]
        [SerializeField] private float thunderCooldown = 4.2f;
        [SerializeField] private float dashRadius = 3.6f;

        private float thunderTimer = 1.8f;
        private float meleeTimer = 0f;
        private bool isAttacking = false;
        private bool isEnraged = false;
        private bool hasAwakened = false;

        public bool IsEnraged => isEnraged;
        public bool HasAwakened => hasAwakened;

        protected override void Awake()
        {
            enemyName = "Thunder Drake";
            tier = 4;
            baseMaxHealth = 680f;
            baseAttackDamage = 20f;
            moveSpeed = 3.8f;
            detectionRange = 26f;
            attackRange = 3.0f;
            attackCooldown = 2.4f;
            baseGoldMin = 900;
            baseGoldMax = 1400;

            base.Awake();

            currentMaxHealth = baseMaxHealth;
            currentHealth = baseMaxHealth;
            currentDamage = baseAttackDamage;
        }

        protected override void Start()
        {
            base.Start();
        }

        public void Awaken()
        {
            if (hasAwakened || IsDead) return;
            hasAwakened = true;
            gameObject.SetActive(true);

            if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            CameraFollow2D.TriggerShake(0.35f, 0.45f);

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.RegisterBoss(this);
                GameUIManager.Instance.ShowBossBar(true);
                GameUIManager.Instance.ShowAnnouncement("⚡ THUNDER DRAKE TERBANGUN! ⚡", "Kalahkan Penguasa Hutan Mistik untuk Membuka Gerbang Stage 3!", 3.5f);
            }
        }

        private void Update()
        {
            if (IsDead) return;

            if (meleeTimer > 0f) meleeTimer -= Time.deltaTime;
            if (thunderTimer > 0f) thunderTimer -= Time.deltaTime;

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            if (!isEnraged && (currentHealth / Mathf.Max(currentMaxHealth, 1f)) <= 0.5f)
            {
                TriggerEnrage();
            }

            if (isAttacking) return;

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            if (distToPlayer <= detectionRange || (hasAwakened && distToPlayer <= 35f))
            {
                if (!hasAwakened) Awaken();

                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.UpdateBossBar(this);
                }

                Transform combatTarget = AcquireCombatTarget(detectionRange + 6f);
                if (combatTarget == null) combatTarget = playerTransform;
                HandleBossCombat(combatTarget, Vector2.Distance(transform.position, combatTarget.position));
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            }
        }

        private void HandleBossCombat(Transform target, float distToTarget)
        {
            float dirX = Mathf.Sign(target.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            if (thunderTimer <= 0f && distToTarget <= 20f)
            {
                StartCoroutine(ThunderVolleyRoutine(target, dirX));
                return;
            }

            if (distToTarget <= attackRange)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (meleeTimer <= 0f)
                {
                    StartCoroutine(LightningLungeRoutine(dirX));
                }
                else if (anim != null && anim.HasClip("idle"))
                {
                    anim.Play("idle");
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                if (anim != null)
                {
                    if (anim.HasClip("walk_right")) anim.Play("walk_right");
                    else if (anim.HasClip("walk")) anim.Play("walk");
                }
            }
        }

        private IEnumerator LightningLungeRoutine(float dirX)
        {
            isAttacking = true;
            meleeTimer = attackCooldown;

            if (anim != null)
            {
                if (anim.HasClip("attack")) anim.Play("attack", true);
                else if (anim.HasClip("attack1")) anim.Play("attack1", true);
            }

            rb.linearVelocity = new Vector2(dirX * 8.5f, 2.5f);
            yield return new WaitForSeconds(0.28f);

            CameraFollow2D.TriggerShake(0.28f, 0.25f);
            if (!IsDead)
            {
                if (playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= dashRadius)
                {
                    DealDamageToTarget(playerTransform, currentDamage, new Vector2(dirX * 7f, 4f));
                }
                var tm = TeamManager.Instance;
                if (tm != null)
                {
                    var roster = tm.Roster;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var c = roster[i];
                        if (c != null && c.IsActiveForCombat && Vector2.Distance(transform.position, c.transform.position) <= dashRadius + 0.5f)
                        {
                            c.TakeDamage(currentDamage, new Vector2(dirX * 5.5f, 3f));
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.4f);
            isAttacking = false;
        }

        private IEnumerator ThunderVolleyRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            thunderTimer = isEnraged ? thunderCooldown * 0.7f : thunderCooldown;

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.32f);

            int boltCount = isEnraged ? 3 : 2;
            for (int i = 0; i < boltCount; i++)
            {
                if (IsDead || target == null) break;

                Vector3 origin = transform.position + new Vector3(dirX * 1.4f, 0.4f, 0f);
                Vector2 aimDir = (target.position + Vector3.up * 0.35f - origin).normalized;
                aimDir += new Vector2(0f, (i - (boltCount - 1) / 2f) * 0.14f);
                aimDir.Normalize();

                var boltObj = new GameObject("ThunderDrakeBolt");
                boltObj.transform.position = origin;
                var wave = boltObj.AddComponent<BatSonicWave>();
                wave.Initialize(aimDir, currentDamage * 0.85f, new Color(0.35f, 0.92f, 1f, 1f), 9.6f, 1.65f);

                yield return new WaitForSeconds(0.22f);
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void TriggerEnrage()
        {
            isEnraged = true;
            moveSpeed *= 1.3f;
            attackCooldown *= 0.72f;

            if (anim != null)
            {
                anim.FlashColor(new Color(0.4f, 0.9f, 1f, 1f), 0.9f);
            }

            FloatingTextManager.ShowText("⚡ THUNDER ENRAGED! ⚡", transform.position + Vector3.up * 2.5f, Color.cyan, 1.8f);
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
                GameUIManager.Instance.UpdateBossBar(this);
            }
        }

        protected override void Die()
        {
            base.Die();

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowBossBar(false);
            }

            if (Wave.WaveManager.Instance != null)
            {
                Wave.WaveManager.Instance.NotifyStage2BossDefeated();
            }
        }

        public override void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            base.ResetForNextWave(respawnPos, waveNumber);
            isEnraged = false;
            thunderTimer = 2.0f;
            meleeTimer = 0f;
        }
    }
}
