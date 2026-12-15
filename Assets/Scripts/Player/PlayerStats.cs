using System;
using UnityEngine;
using DaniGame.Animation;

namespace DaniGame.Player
{
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;

        [Header("Combat Stats")]
        [SerializeField] private float baseAttackDamage = 25f;
        [SerializeField] private int skillLevel = 1;
        [SerializeField] private int gold = 0;

        [Header("Stage 2 Crystal Requirement")]
        [SerializeField] private int crystals = 0;
        [SerializeField] private int requiredCrystalsForStage2 = 3;

        [Header("Defense & Guard")]
        [Range(0f, 1f)] public float blockDamageReduction = 0.85f;
        public bool isBlocking = false;
        public bool isInvulnerable = false;
        public bool isDead = false;

        public event Action<float, float> OnHealthChanged;
        public event Action<int> OnGoldChanged;
        public event Action<int, int> OnCrystalsChanged;
        public event Action OnPlayerDied;
        public event Action OnPlayerRespawn;

        private Vector3 spawnPoint;
        private FrameAnimation2D anim;
        private Rigidbody2D rb;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float AttackDamage => baseAttackDamage;
        public int SkillLevel => skillLevel;
        public int Gold => gold;
        public int Crystals => crystals;
        public int RequiredCrystalsForStage2 => requiredCrystalsForStage2;
        public bool HasAllStage2Crystals => crystals >= requiredCrystalsForStage2;
        public Vector3 SpawnPoint => spawnPoint;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            currentHealth = maxHealth;
            spawnPoint = transform.position;
            anim = GetComponent<FrameAnimation2D>();
            rb = GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnGoldChanged?.Invoke(gold);
            OnCrystalsChanged?.Invoke(crystals, requiredCrystalsForStage2);
        }

        public void TakeDamage(float damage, Vector2 knockback)
        {
            if (isDead || isInvulnerable) return;

            float actualDamage = damage;
            if (isBlocking)
            {
                actualDamage *= (1f - blockDamageReduction);
                if (anim != null) anim.FlashColor(new Color(0.4f, 0.8f, 1f, 1f), 0.12f);
                // Smaller knockback on block
                if (rb != null) rb.linearVelocity = knockback * 0.3f;
            }
            else
            {
                if (anim != null) anim.FlashColor(Color.red, 0.15f);
                if (rb != null) rb.linearVelocity = knockback;
            }

            currentHealth = Mathf.Max(0f, currentHealth - actualDamage);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // Floating text
            UI.FloatingTextManager.ShowText($"-{Mathf.RoundToInt(actualDamage)}", transform.position + Vector3.up * 1.2f, isBlocking ? Color.cyan : Color.red);

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (isDead) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            UI.FloatingTextManager.ShowText($"+{Mathf.RoundToInt(amount)} HP", transform.position + Vector3.up * 1.2f, Color.green);
            if (anim != null) anim.FlashColor(Color.green, 0.2f);
        }

        public void AddGold(int amount)
        {
            gold += amount;
            OnGoldChanged?.Invoke(gold);
            UI.FloatingTextManager.ShowText($"+{amount} Gold", transform.position + Vector3.up * 1.5f, Color.yellow);
        }

        public void AddCrystal(int amount = 1)
        {
            crystals = Mathf.Max(0, crystals + amount);
            OnCrystalsChanged?.Invoke(crystals, requiredCrystalsForStage2);
        }

        public bool SpendGold(int amount)
        {
            if (gold >= amount)
            {
                gold -= amount;
                OnGoldChanged?.Invoke(gold);
                return true;
            }
            return false;
        }

        public void UpgradeMaxHealth(float amount)
        {
            maxHealth += amount;
            currentHealth += amount;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void UpgradeDamage(float amount)
        {
            baseAttackDamage += amount;
        }

        public void UpgradeSkill()
        {
            skillLevel++;
        }

        public void SetSpawnPoint(Vector3 newPoint)
        {
            spawnPoint = newPoint;
        }

        private void Die()
        {
            if (isDead) return;
            isDead = true;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            OnPlayerDied?.Invoke();
        }

        public void Respawn()
        {
            isDead = false;
            currentHealth = maxHealth;
            transform.position = spawnPoint;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnPlayerRespawn?.Invoke();
        }
    }
}
