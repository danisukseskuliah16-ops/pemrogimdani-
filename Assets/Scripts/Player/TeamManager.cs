using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DaniGame.UI;

namespace DaniGame.Player
{
    /// <summary>
    /// Coordinates all forest companion NPCs: discovery/rescue tracking, proximity revive,
    /// weapon upgrading via Gold, squad commands, and live roster statistics.
    /// </summary>
    public class TeamManager : MonoBehaviour
    {
        public static TeamManager Instance { get; private set; }

        private readonly List<CompanionAI> roster = new List<CompanionAI>();

        public IReadOnlyList<CompanionAI> Roster
        {
            get
            {
                CleanupAndSort();
                return roster;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RefreshRoster();
        }

        public void RefreshRoster()
        {
            roster.Clear();
            var found = FindObjectsByType<CompanionAI>(FindObjectsSortMode.None);
            foreach (var c in found)
            {
                if (c != null && !roster.Contains(c)) roster.Add(c);
            }
            CleanupAndSort();
        }

        public void RegisterCompanion(CompanionAI c)
        {
            if (c == null) return;
            if (!roster.Contains(c))
            {
                roster.Add(c);
                CleanupAndSort();
            }
        }

        private void CleanupAndSort()
        {
            roster.RemoveAll(c => c == null);
            roster.Sort((a, b) => a.RescueStage.CompareTo(b.RescueStage));
        }

        public int GetRescuedCount()
        {
            CleanupAndSort();
            return roster.Count(c => c.IsRescued);
        }

        public int GetDownedCount()
        {
            CleanupAndSort();
            return roster.Count(c => c.IsDowned);
        }

        public CompanionAI GetNearestInteractableCompanion(Vector3 playerPos, float maxRadius, out bool isRevive)
        {
            CleanupAndSort();
            isRevive = false;

            CompanionAI bestDowned = null;
            float bestDownedDist = maxRadius;

            CompanionAI bestWaiting = null;
            float bestWaitingDist = maxRadius;

            for (int i = 0; i < roster.Count; i++)
            {
                var c = roster[i];
                if (c == null) continue;
                float d = Vector2.Distance(playerPos, c.transform.position);
                if (c.IsDowned && d <= bestDownedDist)
                {
                    bestDownedDist = d;
                    bestDowned = c;
                }
                else if (c.IsWaitingRescue && d <= bestWaitingDist)
                {
                    bestWaitingDist = d;
                    bestWaiting = c;
                }
            }

            if (bestDowned != null)
            {
                isRevive = true;
                return bestDowned;
            }
            return bestWaiting;
        }

        public bool TryInteractWithNearest(Vector3 playerPos, float maxRadius = 3.6f)
        {
            var c = GetNearestInteractableCompanion(playerPos, maxRadius, out bool isRevive);
            if (c == null) return false;

            if (isRevive)
            {
                return c.Revive(0.85f);
            }
            else
            {
                c.Rescue();
                return true;
            }
        }

        public bool TryUpgradeWeapon(CompanionAI c)
        {
            if (c == null || !c.IsRescued) return false;
            int cost = c.GetUpgradeCost();
            if (cost <= 0)
            {
                FloatingTextManager.ShowText("Senjata Sudah Maksimal!", c.transform.position + Vector3.up * 1.6f, Color.cyan);
                return false;
            }

            if (PlayerStats.Instance != null && PlayerStats.Instance.SpendGold(cost))
            {
                c.UpgradeWeaponFromMenu();
                return true;
            }

            if (PlayerStats.Instance != null)
            {
                FloatingTextManager.ShowText("Gold Tidak Cukup!", PlayerStats.Instance.transform.position + Vector3.up * 1.5f, Color.red);
            }
            return false;
        }

        public bool TryRemoteRevive(CompanionAI c, int goldCost = 40)
        {
            if (c == null || !c.IsDowned) return false;
            if (PlayerStats.Instance != null && PlayerStats.Instance.SpendGold(goldCost))
            {
                c.Revive(0.85f);
                c.TeleportNearPlayer();
                return true;
            }
            if (PlayerStats.Instance != null)
            {
                FloatingTextManager.ShowText($"Butuh {goldCost} G (atau dekati {c.DisplayName} gratis!)", PlayerStats.Instance.transform.position + Vector3.up * 1.5f, Color.yellow);
            }
            return false;
        }

        public void SummonAllActiveToPlayer()
        {
            CleanupAndSort();
            for (int i = 0; i < roster.Count; i++)
            {
                var c = roster[i];
                if (c != null && c.IsActiveForCombat)
                {
                    c.TeleportNearPlayer();
                }
            }
            if (PlayerStats.Instance != null)
            {
                FloatingTextManager.ShowText("⚡ Rekan Tim Berkumpul!", PlayerStats.Instance.transform.position + Vector3.up * 1.8f, Color.cyan);
            }
        }
    }
}
