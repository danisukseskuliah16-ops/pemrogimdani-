using System.Collections;
using UnityEngine;
using DaniGame.Player;

namespace DaniGame.Enemies
{
    public class KoboldWarriorAI : EnemyBase
    {
        [Header("Kobold Mobility")]
        [SerializeField] private float lungeForce = 7f;
        [SerializeField] private float retreatDistance = 2.5f;

        private float attackTimer = 0f;
        private bool isAttacking = false;
        private bool isRetreating = false;

        protected override void Awake()
        {
            enemyName = "Kobold Warrior";
            tier = 2;
            baseMaxHealth = 85f;
            baseAttackDamage = 16f;
            moveSpeed = 4.8f;
            baseGoldMin = 35;
            baseGoldMax = 70;
            attackCooldown = 1.3f;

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
                HandleKoboldCombat(distToPlayer);
            }
            else
            {
                // Idle or slow return to post
                float distToSpawn = Mathf.Abs(transform.position.x - initialPosition.x);
                if (distToSpawn > 1f)
                {
                    float dirX = Mathf.Sign(initialPosition.x - transform.position.x);
                    rb.linearVelocity = new Vector2(dirX * (moveSpeed * 0.5f), rb.linearVelocity.y);
                    if (anim != null)
                    {
                        anim.SetFacing(dirX > 0);
                        if (anim.HasClip("run")) anim.Play("run");
                    }
                }
                else
                {
                    rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                    if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                }
            }
        }

        private void HandleKoboldCombat(float distToPlayer)
        {
            float dirX = Mathf.Sign(playerTransform.position.x - transform.position.x);

            if (isRetreating)
            {
                // Step back away from player
                rb.linearVelocity = new Vector2(-dirX * (moveSpeed * 0.7f), rb.linearVelocity.y);
                if (anim != null)
                {
                    anim.SetFacing(dirX > 0);
                    if (anim.HasClip("run")) anim.Play("run");
                }
                return;
            }

            if (distToPlayer > attackRange)
            {
                // Fast sprint chase
                rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                if (anim != null)
                {
                    anim.SetFacing(dirX > 0);
                    if (anim.HasClip("run")) anim.Play("run");
                }
            }
            else
            {
                // In attack range
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                if (anim != null) anim.SetFacing(dirX > 0);

                if (attackTimer <= 0f)
                {
                    StartCoroutine(KoboldLungeAttackRoutine(dirX));
                }
                else
                {
                    if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                }
            }
        }

        private IEnumerator KoboldLungeAttackRoutine(float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            if (anim != null && anim.HasClip("attack1"))
            {
                anim.Play("attack1", true);
            }

            // Lunge forward
            rb.linearVelocity = new Vector2(dirX * lungeForce, 2.5f);

            yield return new WaitForSeconds(0.2f);

            if (!IsDead && playerTransform != null)
            {
                float currentDist = Vector2.Distance(transform.position, playerTransform.position);
                if (currentDist <= attackRange + 1.0f)
                {
                    var pStats = playerTransform.GetComponent<PlayerStats>();
                    if (pStats != null)
                    {
                        Vector2 knockback = new Vector2(dirX * 7f, 3.5f);
                        pStats.TakeDamage(currentDamage, knockback);
                    }
                }
            }

            yield return new WaitForSeconds(0.25f);

            // Tactical retreat for a brief moment
            isRetreating = true;
            yield return new WaitForSeconds(0.45f);
            isRetreating = false;

            isAttacking = false;
        }
    }
}
