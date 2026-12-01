using System.Collections;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    public class FlameSlimeAI : EnemyBase
    {
        [Header("Slime Bounce & Combat")]
        [SerializeField] private float bounceJumpForce = 3.5f;
        [SerializeField] private float lungeForce = 6.0f;
        [SerializeField] private float patrolDistance = 3.5f;
        [SerializeField] private float patrolSpeed = 2.0f;

        [Header("Loot & Drop Rates")]
        [Range(0f, 1f)]
        [SerializeField] private float overallDropRate = 0.50f;
        [Range(0f, 1f)]
        [SerializeField] private float potionDropChance = 0.30f;
        [Range(0f, 1f)]
        [SerializeField] private float bonusGoldChance = 0.35f;
        [SerializeField] private int bonusGoldMin = 15;
        [SerializeField] private int bonusGoldMax = 35;

        private float attackTimer = 0f;
        private bool isAttacking = false;
        private int patrolDirection = 1;
        private float patrolWaitTimer = 0f;
        private float hopCooldown = 0f;

        protected override void Awake()
        {
            enemyName = "Flame Slime";
            tier = 1;
            baseMaxHealth = 45f;
            baseAttackDamage = 10f;
            moveSpeed = 3.0f;
            detectionRange = 9.0f;
            attackRange = 1.8f;
            attackCooldown = 1.4f;

            // Base Gold drops
            baseGoldMin = 18;
            baseGoldMax = 35;

            base.Awake();

            if (rb != null)
            {
                rb.gravityScale = 3.5f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        private void Update()
        {
            if (IsDead) return;

            if (attackTimer > 0f) attackTimer -= Time.deltaTime;
            if (hopCooldown > 0f) hopCooldown -= Time.deltaTime;

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            if (isAttacking) return;

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            if (distToPlayer <= detectionRange)
            {
                HandleSlimeCombat(distToPlayer);
            }
            else
            {
                HandleSlimePatrol();
            }
        }

        private void HandleSlimeCombat(float distToPlayer)
        {
            float dirX = Mathf.Sign(playerTransform.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            if (distToPlayer > attackRange)
            {
                // Bouncy chase
                if (hopCooldown <= 0f && Mathf.Abs(rb.linearVelocity.y) < 0.2f)
                {
                    hopCooldown = Random.Range(0.45f, 0.75f);
                    rb.linearVelocity = new Vector2(dirX * moveSpeed, bounceJumpForce);
                }
                else
                {
                    rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                }

                if (anim != null)
                {
                    if (anim.HasClip("walk_right")) anim.Play("walk_right");
                    else if (anim.HasClip("walk_left")) anim.Play("walk_left");
                    else if (anim.HasClip("idle")) anim.Play("idle");
                }
            }
            else
            {
                // In attack range
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

                if (attackTimer <= 0f)
                {
                    if (Random.value < 0.4f)
                    {
                        StartCoroutine(FlameBurstSkillRoutine(dirX));
                    }
                    else
                    {
                        StartCoroutine(SlimeLungeAttackRoutine(dirX));
                    }
                }
                else
                {
                    if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                }
            }
        }

        private IEnumerator SlimeLungeAttackRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            if (anim != null)
            {
                if (anim.HasClip("attack")) anim.Play("attack", true);
                else if (anim.HasClip("attack1")) anim.Play("attack1", true);
            }

            // Squish before jump
            yield return new WaitForSeconds(0.15f);

            // Launch forward with fiery force
            rb.linearVelocity = new Vector2(dirX * lungeForce, 3.2f);

            yield return new WaitForSeconds(0.25f);

            if (!IsDead && playerTransform != null)
            {
                float currentDist = Vector2.Distance(transform.position, playerTransform.position);
                if (currentDist <= attackRange + 0.8f)
                {
                    var pStats = playerTransform.GetComponent<PlayerStats>();
                    if (pStats != null && !pStats.isDead)
                    {
                        Vector2 knockback = new Vector2(dirX * 6.5f, 3.0f);
                        pStats.TakeDamage(currentDamage, knockback);
                    }
                }
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private IEnumerator FlameBurstSkillRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            rb.linearVelocity = Vector2.zero;

            // Channel fiery skill animation
            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.35f);

            if (!IsDead && playerTransform != null)
            {
                // Flame impact burst around slime
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 2.2f);
                foreach (var hit in hits)
                {
                    var pStats = hit.GetComponentInParent<PlayerStats>();
                    if (pStats != null && !pStats.isDead)
                    {
                        Vector2 knockback = new Vector2(dirX * 5.5f, 3.5f);
                        pStats.TakeDamage(currentDamage * 1.15f, knockback);
                        FloatingTextManager.ShowText("🔥 Burn!", playerTransform.position + Vector3.up * 1.2f, new Color(1f, 0.45f, 0.1f, 1f));
                        break;
                    }
                }
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void HandleSlimePatrol()
        {
            if (patrolWaitTimer > 0f)
            {
                patrolWaitTimer -= Time.deltaTime;
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                return;
            }

            float currentOffset = transform.position.x - initialPosition.x;
            if (Mathf.Abs(currentOffset) >= patrolDistance)
            {
                patrolDirection = -Mathf.RoundToInt(Mathf.Sign(currentOffset));
                patrolWaitTimer = Random.Range(0.8f, 1.6f);
                return;
            }

            if (hopCooldown <= 0f && Mathf.Abs(rb.linearVelocity.y) < 0.2f)
            {
                hopCooldown = Random.Range(0.6f, 1.0f);
                rb.linearVelocity = new Vector2(patrolDirection * patrolSpeed, 2.2f);
            }
            else
            {
                rb.linearVelocity = new Vector2(patrolDirection * patrolSpeed, rb.linearVelocity.y);
            }

            if (anim != null)
            {
                anim.SetFacing(patrolDirection > 0);
                if (anim.HasClip("walk_right")) anim.Play("walk_right");
                else if (anim.HasClip("walk_left")) anim.Play("walk_left");
                else if (anim.HasClip("idle")) anim.Play("idle");
            }
        }

        protected override void Die()
        {
            if (IsDead) return;

            RollLootDrop();

            base.Die();
        }

        private void RollLootDrop()
        {
            if (Random.value <= overallDropRate)
            {
                // Health Potion
                if (Random.value <= potionDropChance)
                {
                    if (PlayerStats.Instance != null)
                    {
                        float missingHp = PlayerStats.Instance.MaxHealth - PlayerStats.Instance.CurrentHealth;
                        if (missingHp > 3f)
                        {
                            float heal = Mathf.Min(25f, missingHp);
                            PlayerStats.Instance.Heal(heal);
                            FloatingTextManager.ShowText($"💧 Drop Potion (+{Mathf.RoundToInt(heal)} HP)", transform.position + Vector3.up * 1.2f, new Color(0.2f, 1f, 0.5f, 1f));
                        }
                        else
                        {
                            int bonus = 25;
                            PlayerStats.Instance.AddGold(bonus);
                            FloatingTextManager.ShowText($"✨ Potion Elixir (+{bonus} G)", transform.position + Vector3.up * 1.2f, new Color(0.3f, 0.9f, 1f, 1f));
                        }
                    }
                }

                // Fire Ruby bonus gold
                if (Random.value <= bonusGoldChance)
                {
                    int extraGold = Random.Range(bonusGoldMin, bonusGoldMax + 1);
                    if (PlayerStats.Instance != null)
                    {
                        PlayerStats.Instance.AddGold(extraGold);
                        FloatingTextManager.ShowText($"🔥 Fire Ruby (+{extraGold} G)", transform.position + Vector3.up * 1.8f, new Color(1f, 0.5f, 0.1f, 1f));
                    }
                }
            }
        }
    }
}
