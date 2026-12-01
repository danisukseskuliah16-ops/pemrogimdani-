using System.Collections;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    public class ShadowBatAI : EnemyBase
    {
        [Header("Bat Aerial Movement")]
        [SerializeField] private float hoverAltitude = 1.8f;
        [SerializeField] private float swoopSpeed = 7.5f;
        [SerializeField] private float hoverFrequency = 3.2f;
        [SerializeField] private float hoverAmplitude = 0.40f;
        [SerializeField] private float patrolDistance = 4.5f;
        [SerializeField] private float patrolSpeed = 2.4f;

        [Header("Loot Drops & Rate Adjustments")]
        [Range(0f, 1f)]
        [SerializeField] private float overallDropRate = 0.55f;
        [Range(0f, 1f)]
        [SerializeField] private float potionDropChance = 0.35f;
        [Range(0f, 1f)]
        [SerializeField] private float bonusGoldChance = 0.45f;
        [SerializeField] private int bonusGoldMin = 20;
        [SerializeField] private int bonusGoldMax = 45;

        private float attackTimer = 0f;
        private bool isAttacking = false;
        private int patrolDirection = 1;
        private float hoverTimer = 0f;

        protected override void Awake()
        {
            enemyName = "Shadow Bat";
            tier = 2;
            baseMaxHealth = 50f;
            baseAttackDamage = 13f;
            moveSpeed = 4.2f;
            detectionRange = 11f;
            attackRange = 2.4f;
            attackCooldown = 1.6f;

            // Adjusted Gold income
            baseGoldMin = 25;
            baseGoldMax = 50;

            base.Awake();

            // Bat is a flying creature: zero gravity for aerial hovering
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearDamping = 1.2f;
                rb.freezeRotation = true;
            }
        }

        private void Update()
        {
            if (IsDead) return;

            hoverTimer += Time.deltaTime;
            if (attackTimer > 0f) attackTimer -= Time.deltaTime;

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            if (isAttacking) return;

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            if (distToPlayer <= detectionRange)
            {
                HandleBatCombat(distToPlayer);
            }
            else
            {
                HandlePatrol();
            }
        }

        private void HandleBatCombat(float distToPlayer)
        {
            float dirX = Mathf.Sign(playerTransform.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            // Desired aerial position slightly above player
            Vector2 targetHoverPos = new Vector2(
                playerTransform.position.x - (dirX * 1.8f),
                playerTransform.position.y + hoverAltitude + (Mathf.Sin(hoverTimer * hoverFrequency) * hoverAmplitude)
            );

            float distToHoverPos = Vector2.Distance(transform.position, targetHoverPos);

            if (distToHoverPos > 0.4f)
            {
                // Fly smoothly towards preferred aerial perch
                Vector2 moveDir = (targetHoverPos - (Vector2)transform.position).normalized;
                rb.linearVelocity = moveDir * moveSpeed;

                if (anim != null)
                {
                    if (anim.HasClip("fly")) anim.Play("fly");
                    else if (anim.HasClip("walk_right")) anim.Play("walk_right");
                }
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            }

            // Attack triggering
            if (distToPlayer <= attackRange + 1.2f && attackTimer <= 0f)
            {
                if (Random.value < 0.45f)
                {
                    StartCoroutine(ShadowScreechRoutine(dirX));
                }
                else
                {
                    StartCoroutine(SwoopAttackRoutine(dirX));
                }
            }
        }

        private IEnumerator SwoopAttackRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            if (anim != null)
            {
                if (anim.HasClip("attack1")) anim.Play("attack1", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            Vector2 startPos = transform.position;
            Vector2 targetPos = playerTransform != null ? (Vector2)playerTransform.position + Vector2.up * 0.4f : startPos;
            Vector2 returnPos = startPos + new Vector2(dirX * 3.5f, 0f);

            // Phase 1: Rapid dive towards player
            float diveTime = 0.35f;
            float elapsed = 0f;
            bool dealtDamage = false;

            while (elapsed < diveTime)
            {
                if (IsDead) yield break;
                elapsed += Time.deltaTime;
                float t = elapsed / diveTime;
                rb.linearVelocity = (targetPos - (Vector2)transform.position).normalized * swoopSpeed;

                if (!dealtDamage && playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= 1.4f)
                {
                    dealtDamage = true;
                    var pStats = playerTransform.GetComponent<PlayerStats>();
                    if (pStats != null && !pStats.isDead)
                    {
                        Vector2 knockback = new Vector2(dirX * 6f, 3.2f);
                        pStats.TakeDamage(currentDamage, knockback);
                    }
                }
                yield return null;
            }

            // Phase 2: Pull up and retreat to hover height
            elapsed = 0f;
            float pullUpTime = 0.45f;
            while (elapsed < pullUpTime)
            {
                if (IsDead) yield break;
                elapsed += Time.deltaTime;
                Vector2 pullUpDir = new Vector2(dirX * 1.5f, 2.5f).normalized;
                rb.linearVelocity = pullUpDir * (moveSpeed * 1.2f);
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            isAttacking = false;
        }

        private IEnumerator ShadowScreechRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            rb.linearVelocity = Vector2.zero;

            // Channel screech animation
            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack1")) anim.Play("attack1", true);
            }

            yield return new WaitForSeconds(0.28f);

            if (!IsDead && playerTransform != null)
            {
                Vector2 aimDir = (playerTransform.position + Vector3.up * 0.5f - transform.position).normalized;

                // Spawn Bat Sonic Shockwave projectile
                var projObj = new GameObject("BatSonicWave");
                projObj.transform.position = transform.position + (Vector3)(aimDir * 0.6f);
                var wave = projObj.AddComponent<BatSonicWave>();
                wave.Initialize(aimDir, currentDamage * 0.9f);
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void HandlePatrol()
        {
            float currentOffset = transform.position.x - initialPosition.x;
            if (Mathf.Abs(currentOffset) >= patrolDistance)
            {
                patrolDirection = -Mathf.RoundToInt(Mathf.Sign(currentOffset));
            }

            float verticalWave = Mathf.Sin(hoverTimer * hoverFrequency) * (hoverAmplitude * 0.7f);
            float targetY = initialPosition.y + verticalWave;
            float vy = (targetY - transform.position.y) * 2.0f;

            rb.linearVelocity = new Vector2(patrolDirection * patrolSpeed, vy);

            if (anim != null)
            {
                anim.SetFacing(patrolDirection > 0);
                if (anim.HasClip("idle")) anim.Play("idle");
                else if (anim.HasClip("fly")) anim.Play("fly");
            }
        }

        protected override void Die()
        {
            if (IsDead) return;

            // Roll loot drops and extra rewards
            RollLootDrop();

            // Enable gravity so the defeated bat gracefully falls while dissolving
            if (rb != null)
            {
                rb.gravityScale = 2.0f;
                rb.linearVelocity = new Vector2(0f, -1.0f);
            }

            base.Die();
        }

        public override void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            base.ResetForNextWave(respawnPos, waveNumber);
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = Vector2.zero;
            }
            isAttacking = false;
        }

        private void RollLootDrop()
        {
            // Drop Rate roll
            if (Random.value <= overallDropRate)
            {
                // Health Potion Drop
                if (Random.value <= potionDropChance)
                {
                    if (PlayerStats.Instance != null)
                    {
                        float missingHp = PlayerStats.Instance.MaxHealth - PlayerStats.Instance.CurrentHealth;
                        if (missingHp > 4f)
                        {
                            float healAmount = Mathf.Min(35f, missingHp);
                            PlayerStats.Instance.Heal(healAmount);
                            FloatingTextManager.ShowText($"💧 Drop Potion (+{Mathf.RoundToInt(healAmount)} HP)", transform.position + Vector3.up * 1.4f, new Color(0.2f, 1f, 0.5f, 1f));
                        }
                        else
                        {
                            // Full HP bonus: convert potion essence into extra gold bonus
                            int potionBonus = 35;
                            PlayerStats.Instance.AddGold(potionBonus);
                            FloatingTextManager.ShowText($"✨ Potion Elixir (+{potionBonus} G)", transform.position + Vector3.up * 1.4f, new Color(0.3f, 0.9f, 1f, 1f));
                        }
                    }
                }

                // Bonus Shadow Gem / Gold Drop
                if (Random.value <= bonusGoldChance)
                {
                    int extraGold = Random.Range(bonusGoldMin, bonusGoldMax + 1);
                    if (PlayerStats.Instance != null)
                    {
                        PlayerStats.Instance.AddGold(extraGold);
                        FloatingTextManager.ShowText($"💎 Shadow Crystal (+{extraGold} G)", transform.position + Vector3.up * 2.1f, new Color(1f, 0.84f, 0.15f, 1f));
                    }
                }
            }
        }
    }
}
