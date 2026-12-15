using System.Collections;
using UnityEngine;
using DaniGame.Core;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    /// <summary>
    /// Final Boss of Stage 3 (Ngarai Obsidian): Overlord Obsidian.
    /// Uses Boss Health Bar, Magma Charge + Meteor Volley + Enrage at 50% HP.
    /// Defeating this boss clears all 3 Stages and triggers the Victory Screen!
    /// </summary>
    public class AbyssalOverlordBossAI : EnemyBase
    {
        [Header("Overlord Obsidian Settings")]
        [SerializeField] private float volleyCooldown = 4.0f;
        [SerializeField] private float cleaveRadius = 4.2f;

        private float volleyTimer = 1.6f;
        private float meleeTimer = 0f;
        private bool isAttacking = false;
        private bool isEnraged = false;
        private bool hasAwakened = false;

        public bool IsEnraged => isEnraged;
        public bool HasAwakened => hasAwakened;

        protected override void Awake()
        {
            enemyName = "Raja Obsidian";
            tier = 4;
            baseMaxHealth = 1050f;
            baseAttackDamage = 26f;
            moveSpeed = 4.1f;
            detectionRange = 28f;
            attackRange = 3.5f;
            attackCooldown = 2.2f;
            baseGoldMin = 1800;
            baseGoldMax = 2500;

            base.Awake();

            currentMaxHealth = baseMaxHealth;
            currentHealth = baseMaxHealth;
            currentDamage = baseAttackDamage;
        }

        public void Awaken()
        {
            if (hasAwakened || IsDead) return;
            hasAwakened = true;
            gameObject.SetActive(true);

            if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            CameraFollow2D.TriggerShake(0.45f, 0.55f);

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.RegisterBoss(this);
                GameUIManager.Instance.ShowBossBar(true);
                GameUIManager.Instance.ShowAnnouncement("🔥 RAJA OBSIDIAN BANGKIT! 🔥", "Kalahkan Boss Terakhir Stage 3 untuk Menamatkan Petualangan!", 3.6f);
            }
        }

        private void Update()
        {
            if (IsDead) return;

            if (meleeTimer > 0f) meleeTimer -= Time.deltaTime;
            if (volleyTimer > 0f) volleyTimer -= Time.deltaTime;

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
            if (distToPlayer <= detectionRange || (hasAwakened && distToPlayer <= 38f))
            {
                if (!hasAwakened) Awaken();

                if (GameUIManager.Instance != null)
                {
                    GameUIManager.Instance.ShowBossBar(true);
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

            if (volleyTimer <= 0f && distToTarget <= 22f)
            {
                StartCoroutine(AbyssalVolleyRoutine(target, dirX));
                return;
            }

            if (distToTarget <= attackRange)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (meleeTimer <= 0f)
                {
                    StartCoroutine(MagmaCleaveRoutine(dirX));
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
                    if (anim.HasClip("walk")) anim.Play("walk");
                    else if (anim.HasClip("walk_right")) anim.Play("walk_right");
                }
            }
        }

        private IEnumerator MagmaCleaveRoutine(float dirX)
        {
            isAttacking = true;
            meleeTimer = attackCooldown;

            if (anim != null)
            {
                if (anim.HasClip("attack")) anim.Play("attack", true);
                else if (anim.HasClip("attack1")) anim.Play("attack1", true);
            }

            rb.linearVelocity = new Vector2(dirX * 9.5f, 2.8f);
            yield return new WaitForSeconds(0.28f);

            CameraFollow2D.TriggerShake(0.35f, 0.3f);
            FloatingTextManager.ShowText("💥 OBSIDIAN SLAM!", transform.position + Vector3.up * 2.8f, new Color(1f, 0.45f, 0.15f, 1f));

            if (!IsDead)
            {
                if (playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= cleaveRadius)
                {
                    DealDamageToTarget(playerTransform, currentDamage, new Vector2(dirX * 8f, 4.2f));
                }
                var tm = TeamManager.Instance;
                if (tm != null)
                {
                    var roster = tm.Roster;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var c = roster[i];
                        if (c != null && c.IsActiveForCombat && Vector2.Distance(transform.position, c.transform.position) <= cleaveRadius + 0.6f)
                        {
                            c.TakeDamage(currentDamage, new Vector2(dirX * 6f, 3.2f));
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.42f);
            isAttacking = false;
        }

        private IEnumerator AbyssalVolleyRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            volleyTimer = isEnraged ? volleyCooldown * 0.68f : volleyCooldown;

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.30f);

            int orbCount = isEnraged ? 4 : 3;
            for (int i = 0; i < orbCount; i++)
            {
                if (IsDead || target == null) break;

                Vector3 origin = transform.position + new Vector3(dirX * 1.6f, 0.7f, 0f);
                Vector2 aimDir = (target.position + Vector3.up * 0.35f - origin).normalized;
                aimDir += new Vector2(0f, (i - (orbCount - 1) / 2f) * 0.13f);
                aimDir.Normalize();

                var boltObj = new GameObject("OverlordAbyssalOrb");
                boltObj.transform.position = origin;
                var wave = boltObj.AddComponent<BatSonicWave>();
                wave.Initialize(aimDir, currentDamage * 0.88f, new Color(1f, 0.32f, 0.75f, 1f), 10.4f, 1.85f);

                yield return new WaitForSeconds(0.18f);
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void TriggerEnrage()
        {
            isEnraged = true;
            moveSpeed *= 1.28f;
            attackCooldown *= 0.75f;

            if (anim != null)
            {
                anim.FlashColor(new Color(1f, 0.3f, 0.15f, 1f), 0.9f);
            }

            FloatingTextManager.ShowText("🔥 OBSIDIAN ENRAGED! 🔥", transform.position + Vector3.up * 3.0f, new Color(1f, 0.4f, 0.2f, 1f), 1.9f);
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
                Wave.WaveManager.Instance.NotifyStage3BossDefeated();
            }
        }

        public override void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            base.ResetForNextWave(respawnPos, waveNumber);
            isEnraged = false;
            volleyTimer = 1.6f;
            meleeTimer = 0f;
        }
    }
}
