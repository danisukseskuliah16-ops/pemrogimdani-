using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Core;
using DaniGame.Animation;
using DaniGame.Enemies;
using DaniGame.UI;

namespace DaniGame.Player
{
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Melee Attack")]
        [SerializeField] private float attackRange = 1.7f;
        [SerializeField] private Transform attackPoint;

        [Header("Heavy Thrust Skill (ATTACK 3)")]
        [SerializeField] private float baseHeavyThrustCooldown = 3.5f;

        private PlayerStats stats;
        private PlayerController controller;
        private FrameAnimation2D anim;
        private Rigidbody2D rb;

        // Timers
        private float heavyThrustTimer = 0f;
        private int comboStep = 0;
        private float comboResetTimer = 0f;

        // State Flags
        public bool IsAttacking { get; private set; } = false;
        public bool IsHeavyThrusting { get; private set; } = false;

        public float HeavyThrustCooldownPct => Mathf.Clamp01(heavyThrustTimer / GetHeavyThrustCooldownMax());
        public float HeavyThrustTimer => heavyThrustTimer;

        public float GetHeavyThrustCooldownMax() => Mathf.Max(1.5f, baseHeavyThrustCooldown - (stats.SkillLevel - 1) * 0.4f);

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            anim = GetComponent<FrameAnimation2D>();
            rb = GetComponent<Rigidbody2D>();

            if (attackPoint == null)
            {
                var pt = new GameObject("AttackPoint");
                pt.transform.SetParent(transform);
                pt.transform.localPosition = new Vector3(1.0f, 0, 0);
                attackPoint = pt.transform;
            }
        }

        private void Update()
        {
            if (stats.isDead) return;

            UpdateTimers();
            HandleBlock();
            HandleHeavyThrustSkill();
            HandleComboAttack();
        }

        private void UpdateTimers()
        {
            if (heavyThrustTimer > 0f) heavyThrustTimer -= Time.deltaTime;

            if (comboResetTimer > 0f)
            {
                comboResetTimer -= Time.deltaTime;
                if (comboResetTimer <= 0f) comboStep = 0;
            }
        }

        private void HandleBlock()
        {
            if (IsHeavyThrusting || IsAttacking)
            {
                stats.isBlocking = false;
                return;
            }

            stats.isBlocking = InputHelper.IsBlockHeld();
        }

        private void HandleComboAttack()
        {
            if (stats.isBlocking || IsHeavyThrusting || IsAttacking) return;

            if (InputHelper.IsAttackPressed())
            {
                StartCoroutine(PerformAttackRoutine());
            }
        }

        private IEnumerator PerformAttackRoutine()
        {
            IsAttacking = true;
            comboStep = (comboStep % 2) + 1; // 1 or 2
            comboResetTimer = 1.4f;

            string clipName = comboStep == 1 ? "attack1" : "attack2";
            if (!anim.HasClip(clipName)) clipName = "attack1";

            anim.Play(clipName, true);

            // Forward momentum nudge
            float dir = controller.FacingRight ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * 3.5f, rb.linearVelocity.y);

            // Strike timing matches slash frame
            float hitDelay = comboStep == 1 ? 0.24f : 0.30f;
            yield return new WaitForSeconds(hitDelay);

            // Hit check
            float dmg = stats.AttackDamage * (comboStep == 1 ? 1f : 1.4f);
            DamageEnemiesInCircle(GetAttackCenter(), attackRange, dmg, dir * 6f);

            // Allow follow-through animation to finish
            float followThrough = comboStep == 1 ? 0.32f : 0.38f;
            yield return new WaitForSeconds(followThrough);

            IsAttacking = false;
        }

        private void HandleHeavyThrustSkill()
        {
            if (stats.isBlocking || IsHeavyThrusting || IsAttacking) return;

            // Skill: Heavy Thrust (ATTACK 3)
            if (InputHelper.IsDashSlashPressed() && heavyThrustTimer <= 0f)
            {
                StartCoroutine(PerformHeavyThrustRoutine());
            }
        }

        private IEnumerator PerformHeavyThrustRoutine()
        {
            IsHeavyThrusting = true;
            heavyThrustTimer = GetHeavyThrustCooldownMax();
            stats.isInvulnerable = true;

            float dir = controller.FacingRight ? 1f : -1f;
            float lungeSpeed = 16f;
            float lungeDuration = 0.35f;

            // ATTACK 3 has 18 frames of full lunge thrust
            if (anim.HasClip("attack3")) anim.Play("attack3", true);
            else if (anim.HasClip("attack1")) anim.Play("attack1", true);

            float originalGravity = rb.gravityScale;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dir * lungeSpeed, 0f);

            HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();
            float elapsed = 0f;

            while (elapsed < lungeDuration)
            {
                elapsed += Time.deltaTime;
                rb.linearVelocity = new Vector2(dir * lungeSpeed, 0f);

                // Hit enemies in lunge path
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 2.0f);
                foreach (var hit in hits)
                {
                    var enemy = hit.GetComponentInParent<EnemyBase>();
                    if (enemy != null && !enemy.IsDead && !hitEnemies.Contains(enemy))
                    {
                        hitEnemies.Add(enemy);
                        float dmg = stats.AttackDamage * (2.2f + stats.SkillLevel * 0.35f);
                        enemy.TakeDamage(dmg, new Vector2(dir * 9f, 4.5f));
                        GameUIManager.Instance?.RegisterTargetEnemy(enemy);
                    }
                }

                yield return null;
            }

            rb.gravityScale = originalGravity;
            rb.linearVelocity = new Vector2(dir * 2f, 0f);

            // Wait for thrust recovery frames
            yield return new WaitForSeconds(0.4f);

            stats.isInvulnerable = false;
            IsHeavyThrusting = false;
        }

        private void DamageEnemiesInCircle(Vector2 center, float radius, float damage, float knockbackStrength)
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(center, radius);
            HashSet<EnemyBase> damaged = new HashSet<EnemyBase>();

            foreach (var col in colliders)
            {
                if (col.gameObject == gameObject || col.isTrigger) continue;
                var enemy = col.GetComponentInParent<EnemyBase>();
                if (enemy != null && !enemy.IsDead && !damaged.Contains(enemy))
                {
                    damaged.Add(enemy);
                    Vector2 knockback = new Vector2(Mathf.Sign(enemy.transform.position.x - transform.position.x) * knockbackStrength, 3.5f);
                    enemy.TakeDamage(damage, knockback);
                    GameUIManager.Instance?.RegisterTargetEnemy(enemy);
                }
            }
        }

        private Vector2 GetAttackCenter()
        {
            float dir = controller.FacingRight ? 1f : -1f;
            return (Vector2)transform.position + new Vector2(dir * 1.1f, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(GetAttackCenter(), attackRange);
        }
    }
}
