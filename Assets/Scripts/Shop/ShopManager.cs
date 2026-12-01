using System;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Shop
{
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        [Header("Upgrade Levels")]
        public int hpUpgradeLevel = 1;
        public int damageUpgradeLevel = 1;
        public int skillUpgradeLevel = 1;

        public event Action OnShopStatsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public int GetHealCost() => 25;
        public int GetMaxHpUpgradeCost() => 50 + (hpUpgradeLevel - 1) * 50;
        public int GetDamageUpgradeCost() => 60 + (damageUpgradeLevel - 1) * 60;
        public int GetSkillUpgradeCost() => 100 + (skillUpgradeLevel - 1) * 120;

        public bool BuyHealPotion()
        {
            var p = PlayerStats.Instance;
            if (p == null) return false;

            if (p.CurrentHealth >= p.MaxHealth)
            {
                FloatingTextManager.ShowText("HP Sudah Penuh!", p.transform.position + Vector3.up * 1.5f, Color.white);
                return false;
            }

            int cost = GetHealCost();
            if (p.SpendGold(cost))
            {
                p.Heal(50f);
                FloatingTextManager.ShowText("HP Dipulihkan!", p.transform.position + Vector3.up * 1.5f, Color.green);
                OnShopStatsChanged?.Invoke();
                return true;
            }

            FloatingTextManager.ShowText("Gold Kurang!", p.transform.position + Vector3.up * 1.5f, Color.red);
            return false;
        }

        public bool BuyMaxHpUpgrade()
        {
            var p = PlayerStats.Instance;
            if (p == null) return false;

            int cost = GetMaxHpUpgradeCost();
            if (p.SpendGold(cost))
            {
                hpUpgradeLevel++;
                p.UpgradeMaxHealth(25f);
                FloatingTextManager.ShowText("Max HP +25!", p.transform.position + Vector3.up * 1.5f, Color.green);
                OnShopStatsChanged?.Invoke();
                return true;
            }

            FloatingTextManager.ShowText("Gold Kurang!", p.transform.position + Vector3.up * 1.5f, Color.red);
            return false;
        }

        public bool BuyDamageUpgrade()
        {
            var p = PlayerStats.Instance;
            if (p == null) return false;

            int cost = GetDamageUpgradeCost();
            if (p.SpendGold(cost))
            {
                damageUpgradeLevel++;
                p.UpgradeDamage(6f);
                FloatingTextManager.ShowText("Damage +6!", p.transform.position + Vector3.up * 1.5f, Color.yellow);
                OnShopStatsChanged?.Invoke();
                return true;
            }

            FloatingTextManager.ShowText("Gold Kurang!", p.transform.position + Vector3.up * 1.5f, Color.red);
            return false;
        }

        public bool BuySkillUpgrade()
        {
            var p = PlayerStats.Instance;
            if (p == null) return false;

            int cost = GetSkillUpgradeCost();
            if (p.SpendGold(cost))
            {
                skillUpgradeLevel++;
                p.UpgradeSkill();
                FloatingTextManager.ShowText($"Skill Level {skillUpgradeLevel}!", p.transform.position + Vector3.up * 1.5f, Color.cyan);
                OnShopStatsChanged?.Invoke();
                return true;
            }

            FloatingTextManager.ShowText("Gold Kurang!", p.transform.position + Vector3.up * 1.5f, Color.red);
            return false;
        }
    }
}
