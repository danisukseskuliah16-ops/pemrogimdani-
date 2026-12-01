using System.Collections;
using UnityEngine;
using DaniGame.Player;

namespace DaniGame.Enemies
{
    public class SkeletonMeleeAI : EnemyBase
    {
        [Header("Patrol Settings")]
        [SerializeField] private float patrolDistance = 4f;
        [SerializeField] private float patrolSpeed = 2f;

        private float attackTimer = 0f;
        private bool isAttacking = false;
        private int patrolDirection = 1;
        private float patrolWaitTimer = 0f;

        protected override void Awake()
        {
            if (tier == 3) // Yellow Skeleton
            {
                enemyName = "Skeleton Yellow Elite";
                baseMaxHealth = 120f;
                baseAttackDamage = 22f;
                moveSpeed = 4.0f;
                baseGoldMin = 60;
                baseGoldMax = 120;
            }
            else // White Skeleton
            {
                enemyName = "Skeleton Warrior";
                baseMaxHealth = 55f;
                baseAttackDamage = 12f;
                moveSpeed = 3.2f;
                baseGoldMin = 18;
                baseGoldMax = 35;
            }

            base.Awake();
        }

        private void Update()
        {
            if (IsDead) return;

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
                HandleChaseAndCombat(distToPlayer);
            }
            else
            {
                HandlePatrol();
            }
        }

        private void HandleChaseAndCombat(float distToPlayer)
        {
            float dirX = Mathf.Sign(playerTransform.position.x - transform.position.x);

            if (distToPlayer > attackRange)
            {
                // Chase
                rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                if (anim != null)
                {
                    anim.SetFacing(dirX > 0);
                    if (anim.HasClip("walk")) anim.Play("walk");
                }
            }
            else
            {
                // In attack range
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (anim != null) anim.SetFacing(dirX > 0);

                if (attackTimer <= 0f)
                {
                    StartCoroutine(AttackRoutine(dirX));
                }
                else
                {
                    if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                }
            }
        }

        private IEnumerator AttackRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            string clip = (tier == 3 && Random.value > 0.5f) ? "attack2" : "attack1";
            if (anim != null && anim.HasClip(clip))
            {
                anim.Play(clip, true);
            }

            yield return new WaitForSeconds(0.28f);

            // Hit check
            if (!IsDead && playerTransform != null)
            {
                float currentDist = Vector2.Distance(transform.position, playerTransform.position);
                if (currentDist <= attackRange + 0.6f)
                {
                    var pStats = playerTransform.GetComponent<PlayerStats>();
                    if (pStats != null)
                    {
                        Vector2 knockback = new Vector2(dirX * 6f, 3f);
                        pStats.TakeDamage(currentDamage, knockback);
                    }
                }
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void HandlePatrol()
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
                patrolWaitTimer = Random.Range(1.0f, 2.0f);
                return;
            }

            rb.linearVelocity = new Vector2(patrolDirection * patrolSpeed, rb.linearVelocity.y);
            if (anim != null)
            {
                anim.SetFacing(patrolDirection > 0);
                if (anim.HasClip("walk")) anim.Play("walk");
            }
        }
    }
}
