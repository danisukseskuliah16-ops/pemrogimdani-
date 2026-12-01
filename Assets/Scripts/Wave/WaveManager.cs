using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Enemies;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Wave
{
    /// <summary>
    /// Manages the Stage Exploration and Adventure Progression system.
    /// The world is divided into contiguous stages across the map:
    /// - Stage 1 (x: 0 - 100): Hutan Pemula (Skeleton Warriors)
    /// - Stage 2 (x: 100 - 240): Lembah Kobold (Kobold Warriors, Shop 1)
    /// - Stage 3 (x: 240 - 330): Reruntuhan Kuno (Yellow Skeleton Elites, Shop 2)
    /// - Stage 4 (x: 330 - 380): Sarang Naga (Dragon Boss Arena)
    /// - Stage 5 (x: 380+): Dunia Selanjutnya (Stage Baru / Ekspansi yang sedang dibangun)
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        public static WaveManager Instance { get; private set; }

        [Header("Current Exploration Status")]
        [SerializeField] private int currentStage = 1;
        [SerializeField] private bool isBossDefeated = false;
        [SerializeField] private bool hasAwakenedBoss = false;

        // Enemy Templates in Scene
        private EnemyBase templateWhiteSkel;
        private EnemyBase templateKobold;
        private EnemyBase templateYellowSkel;
        private EnemyBase templateBoss;
        private EnemyBase templateBat;
        private EnemyBase templateSlime;

        private Transform playerTransform;
        private int lastAnnouncedStage = 0;

        // Enemies by stage
        private List<EnemyBase> stage1Enemies = new List<EnemyBase>();
        private List<EnemyBase> stage2Enemies = new List<EnemyBase>();
        private List<EnemyBase> stage3Enemies = new List<EnemyBase>();
        private List<EnemyBase> stage4Enemies = new List<EnemyBase>();
        private HashSet<EnemyBase> allAliveEnemies = new HashSet<EnemyBase>();

        // Public properties (preserving legacy WaveManager API for UI compatibility)
        public int CurrentWave => currentStage;
        public int CurrentStage => currentStage;
        public string CurrentStageName => GetStageName(currentStage);
        public bool IsBossDefeated => isBossDefeated;
        public int AliveCount => GetAliveCountForStage(currentStage);
        public int TotalAliveCount => allAliveEnemies.Count;
        public bool IsIntermission => false;

        public event Action<int, int> OnWaveUpdated; // stage, aliveInStage
        public event Action<int, string> OnStageChanged; // stage, stageName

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
            StartCoroutine(InitializeAdventureRoutine());
        }

        private IEnumerator InitializeAdventureRoutine()
        {
            yield return new WaitForSeconds(0.3f);

            // Locate base templates in the scene
            var all = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach (var e in all)
            {
                if (e.name.Equals("enemy", StringComparison.OrdinalIgnoreCase)) templateWhiteSkel = e;
                else if (e.name.Equals("enemy2", StringComparison.OrdinalIgnoreCase)) templateKobold = e;
                else if (e.name.Equals("enemy3", StringComparison.OrdinalIgnoreCase)) templateYellowSkel = e;
                else if (e.name.Equals("boss", StringComparison.OrdinalIgnoreCase)) templateBoss = e;
                else if (e is ShadowBatAI || e.name.Contains("bat", StringComparison.OrdinalIgnoreCase) || e.name.Equals("enemy2.1", StringComparison.OrdinalIgnoreCase)) templateBat = e;
                else if (e is FlameSlimeAI || e.name.Contains("slime", StringComparison.OrdinalIgnoreCase) || e.name.Equals("enemy 1.1", StringComparison.OrdinalIgnoreCase)) templateSlime = e;
            }

            if (templateWhiteSkel == null) templateWhiteSkel = Array.Find(all, e => e.Tier == 1 && !(e is FlameSlimeAI));
            if (templateKobold == null) templateKobold = Array.Find(all, e => e.Tier == 2 && !(e is ShadowBatAI));
            if (templateYellowSkel == null) templateYellowSkel = Array.Find(all, e => e.Tier == 3);
            if (templateBoss == null) templateBoss = Array.Find(all, e => e.Tier == 4);
            if (templateBat == null) templateBat = Array.Find(all, e => e is ShadowBatAI);
            if (templateSlime == null) templateSlime = Array.Find(all, e => e is FlameSlimeAI);

            PopulateAdventureWorld();

            if (PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
            }

            UpdateStageByPlayerPos();
        }

        private void PopulateAdventureWorld()
        {
            allAliveEnemies.Clear();
            stage1Enemies.Clear();
            stage2Enemies.Clear();
            stage3Enemies.Clear();
            stage4Enemies.Clear();

            // Stage 1: Hutan Pemula (x: 20 to 90)
            SpawnEnemyToStage(templateWhiteSkel, new Vector3(28f, -2.35f, 0), stage1Enemies);

            // Flame Slime in Stage 1
            if (templateSlime != null)
            {
                Vector3 slimePos = templateSlime.GetInitialPosition();
                if (slimePos.sqrMagnitude < 0.1f) slimePos = new Vector3(52f, -3.3f, 0);
                else slimePos.y = -3.3f;
                SpawnEnemyToStage(templateSlime, slimePos, stage1Enemies);
            }
            else
            {
                SpawnEnemyToStage(templateWhiteSkel, new Vector3(48f, -2.35f, 0), stage1Enemies);
            }

            SpawnEnemyToStage(templateWhiteSkel, new Vector3(68f, -2.35f, 0), stage1Enemies);
            SpawnEnemyToStage(templateWhiteSkel, new Vector3(88f, -2.35f, 0), stage1Enemies);

            // Stage 2: Lembah Kobold (x: 120 to 230)
            SpawnEnemyToStage(templateKobold, new Vector3(135f, -1.85f, 0), stage2Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(165f, -1.85f, 0), stage2Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(195f, -1.85f, 0), stage2Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(225f, -1.85f, 0), stage2Enemies);

            // Stage 2 Aerial: Shadow Bat
            if (templateBat != null)
            {
                Vector3 batPos = templateBat.GetInitialPosition();
                if (batPos.sqrMagnitude < 0.1f) batPos = new Vector3(175.91f, 0.5f, 0f);
                else if (batPos.y < -1f) batPos.y = 0.5f;
                SpawnEnemyToStage(templateBat, batPos, stage2Enemies);
            }

            // Stage 3: Reruntuhan Kuno (x: 250 to 320)
            SpawnEnemyToStage(templateYellowSkel, new Vector3(265f, -2.35f, 0), stage3Enemies);
            SpawnEnemyToStage(templateYellowSkel, new Vector3(290f, -2.35f, 0), stage3Enemies);
            SpawnEnemyToStage(templateYellowSkel, new Vector3(318f, -2.35f, 0), stage3Enemies);

            // Stage 4: Sarang Naga (Boss Arena at x: 364.17f)
            if (templateBoss != null)
            {
                templateBoss.transform.position = new Vector3(364.17f, -3.80f, 0);
                templateBoss.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                templateBoss.gameObject.SetActive(true);
                templateBoss.ResetForNextWave(new Vector3(364.17f, -3.80f, 0), 1);
                templateBoss.OnEnemyDied -= HandleEnemyDied;
                templateBoss.OnEnemyDied += HandleEnemyDied;
                stage4Enemies.Add(templateBoss);
                allAliveEnemies.Add(templateBoss);

                if (GameUIManager.Instance != null && templateBoss is DragonBossAI bossAI)
                {
                    GameUIManager.Instance.RegisterBoss(bossAI);
                }
            }
            // Add one elite guardian near dragon entrance
            SpawnEnemyToStage(templateYellowSkel, new Vector3(342f, -2.35f, 0), stage4Enemies);

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        private void SpawnEnemyToStage(EnemyBase template, Vector3 pos, List<EnemyBase> stageList)
        {
            if (template == null) return;

            EnemyBase enemyInstance;
            if (!template.gameObject.activeSelf && !allAliveEnemies.Contains(template))
            {
                enemyInstance = template;
            }
            else
            {
                var cloneObj = Instantiate(template.gameObject, pos, Quaternion.identity);
                cloneObj.name = template.name + "_Patrol";
                enemyInstance = cloneObj.GetComponent<EnemyBase>();
            }

            enemyInstance.transform.position = pos;
            enemyInstance.gameObject.SetActive(true);
            enemyInstance.ResetForNextWave(pos, currentStage);

            enemyInstance.OnEnemyDied -= HandleEnemyDied;
            enemyInstance.OnEnemyDied += HandleEnemyDied;

            stageList.Add(enemyInstance);
            allAliveEnemies.Add(enemyInstance);
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
                else return;
            }

            UpdateStageByPlayerPos();
        }

        private void UpdateStageByPlayerPos()
        {
            if (playerTransform == null) return;

            float px = playerTransform.position.x;
            int newStage;

            if (px < 100f) newStage = 1;
            else if (px < 240f) newStage = 2;
            else if (px < 330f) newStage = 3;
            else if (px < 380f) newStage = 4;
            else newStage = 5;

            // Handle Dragon Boss awakening when approaching arena
            if (px >= 325f && !hasAwakenedBoss && !isBossDefeated)
            {
                hasAwakenedBoss = true;
                if (templateBoss != null && templateBoss is DragonBossAI dragon)
                {
                    dragon.Awaken();
                }
            }

            if (newStage != currentStage)
            {
                currentStage = newStage;
                OnStageChanged?.Invoke(currentStage, GetStageName(currentStage));
                OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
            }

            if (newStage != lastAnnouncedStage)
            {
                lastAnnouncedStage = newStage;
                AnnounceStageEntry(newStage);
            }
        }

        private void AnnounceStageEntry(int stage)
        {
            if (GameUIManager.Instance == null) return;

            switch (stage)
            {
                case 1:
                    GameUIManager.Instance.ShowAnnouncement("📍 STAGE 1: HUTAN PEMULA 📍", "Jelajahi ke arah kanan untuk memulai petualangan!");
                    break;
                case 2:
                    GameUIManager.Instance.ShowAnnouncement("📍 STAGE 2: LEMBAH KOBOLD 📍", "Waspada prajurit Kobold! Toko perlengkapan tersedia di dekat sini.");
                    break;
                case 3:
                    GameUIManager.Instance.ShowAnnouncement("📍 STAGE 3: RERUNTUHAN KUNO 📍", "Pasukan Tengkorak Emas menjaga jalur menuju Sarang Naga!");
                    break;
                case 4:
                    if (!isBossDefeated)
                    {
                        GameUIManager.Instance.ShowAnnouncement("🔥 STAGE 4: SARANG NAGA 🔥", "Kalahkan Dragon Boss Naga untuk Membuka Gerbang!");
                    }
                    break;
                case 5:
                    GameUIManager.Instance.ShowAnnouncement("🌟 STAGE 5: DUNIA BARU (EKSPANSI) 🌟", "Selamat! Gerbang terbuka, nikmati eksplorasi stage selanjutnya!");
                    break;
            }
        }

        public string GetStageName(int stage)
        {
            switch (stage)
            {
                case 1: return "Hutan Pemula";
                case 2: return "Lembah Kobold";
                case 3: return "Reruntuhan Kuno";
                case 4: return "Sarang Naga";
                case 5: return "Dunia Selanjutnya";
                default: return $"Stage {stage}";
            }
        }

        public int GetAliveCountForStage(int stage)
        {
            List<EnemyBase> list = null;
            switch (stage)
            {
                case 1: list = stage1Enemies; break;
                case 2: list = stage2Enemies; break;
                case 3: list = stage3Enemies; break;
                case 4: list = stage4Enemies; break;
            }

            if (list == null) return 0;

            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && !list[i].IsDead && list[i].gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        public string GetStageStatusText()
        {
            if (playerTransform == null && PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
            }

            float px = playerTransform != null ? playerTransform.position.x : 0f;

            if (isBossDefeated)
            {
                return "✨ Gerbang Terbuka! Silakan Jelajahi Stage Baru ➡️";
            }

            if (currentStage == 4)
            {
                return "🔥 Kalahkan Dragon Boss Naga!";
            }

            if (currentStage == 5)
            {
                return "🌟 Wilayah Baru: Eksplorasi Bebas";
            }

            int dist = Mathf.Max(0, Mathf.RoundToInt(364f - px));
            int alive = GetAliveCountForStage(currentStage);
            return $"🧭 Jarak Naga: {dist}m ➡️ | Musuh di Area: {alive}";
        }

        public void NotifyBossDefeated()
        {
            if (isBossDefeated) return;
            isBossDefeated = true;

            int bonusGold = 750;
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.AddGold(bonusGold);
                FloatingTextManager.ShowText("STAGE 4 CLEARED! +750 GOLD", PlayerStats.Instance.transform.position + Vector3.up * 2f, Color.yellow, 2.5f);
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowAnnouncement("🏆 NAGA BERHASIL DIKALAHKAN! 🏆", "Gerbang Terbuka! Lanjut Menjelajah ke Stage Baru (+750 Gold) ➡️", 5.0f);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            allAliveEnemies.Remove(enemy);
            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        /// <summary>
        /// Allows respawning monsters in a stage if player wants to farm gold or level up.
        /// </summary>
        public void RespawnStageEnemies(int stage)
        {
            if (stage == 1)
            {
                stage1Enemies.Clear();
                SpawnEnemyToStage(templateWhiteSkel, new Vector3(28f, -2.35f, 0), stage1Enemies);
                if (templateSlime != null)
                {
                    Vector3 slimePos = templateSlime.GetInitialPosition();
                    if (slimePos.sqrMagnitude < 0.1f) slimePos = new Vector3(52f, -3.3f, 0);
                    else slimePos.y = -3.3f;
                    SpawnEnemyToStage(templateSlime, slimePos, stage1Enemies);
                }
                else
                {
                    SpawnEnemyToStage(templateWhiteSkel, new Vector3(48f, -2.35f, 0), stage1Enemies);
                }
                SpawnEnemyToStage(templateWhiteSkel, new Vector3(68f, -2.35f, 0), stage1Enemies);
                SpawnEnemyToStage(templateWhiteSkel, new Vector3(88f, -2.35f, 0), stage1Enemies);
            }
            else if (stage == 2)
            {
                stage2Enemies.Clear();
                SpawnEnemyToStage(templateKobold, new Vector3(135f, -1.85f, 0), stage2Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(165f, -1.85f, 0), stage2Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(195f, -1.85f, 0), stage2Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(225f, -1.85f, 0), stage2Enemies);
                if (templateBat != null)
                {
                    Vector3 batPos = templateBat.GetInitialPosition();
                    if (batPos.sqrMagnitude < 0.1f) batPos = new Vector3(175.91f, 0.5f, 0f);
                    else if (batPos.y < -1f) batPos.y = 0.5f;
                    SpawnEnemyToStage(templateBat, batPos, stage2Enemies);
                }
            }
            else if (stage == 3)
            {
                stage3Enemies.Clear();
                SpawnEnemyToStage(templateYellowSkel, new Vector3(265f, -2.35f, 0), stage3Enemies);
                SpawnEnemyToStage(templateYellowSkel, new Vector3(290f, -2.35f, 0), stage3Enemies);
                SpawnEnemyToStage(templateYellowSkel, new Vector3(318f, -2.35f, 0), stage3Enemies);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }
    }
}
