using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Core;
using DaniGame.Enemies;
using DaniGame.Items;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Wave
{
    /// <summary>
    /// Manages the 3-Stage Adventure Progression system:
    /// - Stage 1 (x < 377.5): Hutan Emerald (collect 3 Crystals across 3 sectors -> Stage 2 Gate).
    /// - Stage 2 (377.5 <= x < 651.5): Hutan Mistik Malam (defeat Thunder Drake -> Stage 3 Gate).
    /// - Stage 3 (x >= 651.5): Ngarai Obsidian (defeat Raja Obsidian -> Victory Screen!).
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        public static WaveManager Instance { get; private set; }

        public const float STAGE_2_BOUNDARY_X = 377.5f;
        public const float STAGE_3_BOUNDARY_X = 651.5f;

        [Header("Current Exploration Status")]
        [SerializeField] private int currentStage = 1;
        [SerializeField] private bool isBossDefeated = false;
        [SerializeField] private bool hasAwakenedBoss = false;
        [SerializeField] private bool isStage2BossDefeated = false;
        [SerializeField] private bool hasAwakenedStage2Boss = false;
        [SerializeField] private bool isStage3BossDefeated = false;
        [SerializeField] private bool hasAwakenedStage3Boss = false;

        [Header("Stage 2 Crystal Pickup Frames")]
        [SerializeField] private Sprite[] crystalAnimFrames;

        // Stage 1 Enemy Templates in Scene
        private EnemyBase templateWhiteSkel;
        private EnemyBase templateKobold;
        private EnemyBase templateYellowSkel;
        private EnemyBase templateBoss;
        private EnemyBase templateBat;
        private EnemyBase templateSlime;

        // Stage 2 & Stage 3 Bosses
        private ThunderDrakeBossAI stage2Boss;
        private AbyssalOverlordBossAI stage3Boss;

        private Transform playerTransform;
        private int lastAnnouncedStage = 0;
        private string lastAnnouncedSubArea = "";

        private List<EnemyBase> stage1Enemies = new List<EnemyBase>();
        private List<EnemyBase>[] stage1Sectors = { new List<EnemyBase>(), new List<EnemyBase>(), new List<EnemyBase>() };
        private bool[] sectorCrystalDropped = new bool[3];
        private List<EnemyBase> stage2Enemies = new List<EnemyBase>();
        private List<EnemyBase> stage3Enemies = new List<EnemyBase>();
        private HashSet<EnemyBase> allAliveEnemies = new HashSet<EnemyBase>();

        public int CurrentWave => currentStage;
        public int CurrentStage => currentStage;
        public string CurrentStageName => GetStageName(currentStage);
        public bool IsBossDefeated => isBossDefeated;
        public bool IsStage2BossDefeated => isStage2BossDefeated;
        public bool IsStage3BossDefeated => isStage3BossDefeated;
        public int AliveCount => GetAliveCountForStage(currentStage);
        public int TotalAliveCount => allAliveEnemies.Count;
        public bool IsIntermission => false;

        public event Action<int, int> OnWaveUpdated; // stage, aliveInStage
        public event Action<int, string> OnStageChanged; // stage, stageName

        public void SetCrystalFrames(Sprite[] frames)
        {
            crystalAnimFrames = frames;
            CrystalPickup.SetSharedFrames(frames);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CrystalPickup.ResetStaticState();
            if (crystalAnimFrames != null && crystalAnimFrames.Length > 0)
            {
                CrystalPickup.SetSharedFrames(crystalAnimFrames);
            }
        }

        private void Start()
        {
            StartCoroutine(InitializeAdventureRoutine());
        }

        private IEnumerator InitializeAdventureRoutine()
        {
            yield return new WaitForSeconds(0.3f);

            // Locate Stage 1 base templates in the scene (ignoring Stage 2 Mystic/Thunder monsters)
            var all = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach (var e in all)
            {
                if (e is MysticMonsterAI || e is ThunderDrakeBossAI || e is AbyssalOverlordBossAI) continue;

                if (e.name.Equals("enemy", StringComparison.OrdinalIgnoreCase)) templateWhiteSkel = e;
                else if (e.name.Equals("enemy2", StringComparison.OrdinalIgnoreCase)) templateKobold = e;
                else if (e.name.Equals("enemy3", StringComparison.OrdinalIgnoreCase)) templateYellowSkel = e;
                else if (e.name.Equals("boss", StringComparison.OrdinalIgnoreCase)) templateBoss = e;
                else if (e is ShadowBatAI || e.name.Contains("bat", StringComparison.OrdinalIgnoreCase) || e.name.Equals("enemy2.1", StringComparison.OrdinalIgnoreCase)) templateBat = e;
                else if (e is FlameSlimeAI || e.name.Contains("slime", StringComparison.OrdinalIgnoreCase) || e.name.Equals("enemy 1.1", StringComparison.OrdinalIgnoreCase)) templateSlime = e;
            }

            if (templateWhiteSkel == null) templateWhiteSkel = Array.Find(all, e => !(e is MysticMonsterAI) && !(e is ThunderDrakeBossAI) && !(e is AbyssalOverlordBossAI) && e.Tier == 1 && !(e is FlameSlimeAI));
            if (templateKobold == null) templateKobold = Array.Find(all, e => !(e is MysticMonsterAI) && !(e is ThunderDrakeBossAI) && !(e is AbyssalOverlordBossAI) && e.Tier == 2 && !(e is ShadowBatAI));
            if (templateYellowSkel == null) templateYellowSkel = Array.Find(all, e => !(e is MysticMonsterAI) && !(e is ThunderDrakeBossAI) && !(e is AbyssalOverlordBossAI) && e.Tier == 3);
            if (templateBoss == null) templateBoss = Array.Find(all, e => e is DragonBossAI);
            if (templateBat == null) templateBat = Array.Find(all, e => e is ShadowBatAI);
            if (templateSlime == null) templateSlime = Array.Find(all, e => e is FlameSlimeAI);

            PopulateAdventureWorld(all);

            if (PlayerStats.Instance != null)
            {
                playerTransform = PlayerStats.Instance.transform;
            }

            UpdateStageByPlayerPos();
        }

        private void PopulateAdventureWorld(EnemyBase[] existingEnemies)
        {
            allAliveEnemies.Clear();
            stage1Enemies.Clear();
            stage2Enemies.Clear();
            stage3Enemies.Clear();
            for (int s = 0; s < stage1Sectors.Length; s++)
            {
                stage1Sectors[s].Clear();
                sectorCrystalDropped[s] = false;
            }

            // =====================================================
            // STAGE 1: TEMA 1 - HUTAN EMERALD (x < 377.5)
            // Keep all existing Stage 1 placements intact!
            // =====================================================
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

            // Lembah Kobold zone (still inside Stage 1)
            SpawnEnemyToStage(templateKobold, new Vector3(135f, -1.85f, 0), stage1Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(165f, -1.85f, 0), stage1Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(195f, -1.85f, 0), stage1Enemies);
            SpawnEnemyToStage(templateKobold, new Vector3(225f, -1.85f, 0), stage1Enemies);

            if (templateBat != null)
            {
                Vector3 batPos = templateBat.GetInitialPosition();
                if (batPos.sqrMagnitude < 0.1f) batPos = new Vector3(175.91f, 0.5f, 0f);
                else if (batPos.y < -1f) batPos.y = 0.5f;
                SpawnEnemyToStage(templateBat, batPos, stage1Enemies);
            }

            // Reruntuhan Kuno zone (still inside Stage 1)
            SpawnEnemyToStage(templateYellowSkel, new Vector3(265f, -2.35f, 0), stage1Enemies);
            SpawnEnemyToStage(templateYellowSkel, new Vector3(290f, -2.35f, 0), stage1Enemies);
            SpawnEnemyToStage(templateYellowSkel, new Vector3(318f, -2.35f, 0), stage1Enemies);

            // Sarang Naga zone (Stage 1 Boss Arena)
            if (templateBoss != null)
            {
                templateBoss.transform.position = new Vector3(364.17f, -3.80f, 0);
                templateBoss.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                templateBoss.gameObject.SetActive(true);
                templateBoss.ResetForNextWave(new Vector3(364.17f, -3.80f, 0), 1);
                templateBoss.OnEnemyDied -= HandleEnemyDied;
                templateBoss.OnEnemyDied += HandleEnemyDied;
                stage1Enemies.Add(templateBoss);
                allAliveEnemies.Add(templateBoss);

                if (GameUIManager.Instance != null && templateBoss is DragonBossAI bossAI)
                {
                    GameUIManager.Instance.RegisterBoss(bossAI);
                }
            }
            SpawnEnemyToStage(templateYellowSkel, new Vector3(342f, -2.35f, 0), stage1Enemies);

            // =====================================================
            // REGISTER EXTRA MONSTERS (Stage 1, Stage 2 & Stage 3)
            // =====================================================
            foreach (var e in existingEnemies)
            {
                if (e is MysticMonsterAI || e is ThunderDrakeBossAI || e is AbyssalOverlordBossAI)
                {
                    e.gameObject.SetActive(true);
                    e.OnEnemyDied -= HandleEnemyDied;
                    e.OnEnemyDied += HandleEnemyDied;

                    float ex = e.transform.position.x;
                    if (ex < STAGE_2_BOUNDARY_X)
                    {
                        stage1Enemies.Add(e);
                        RegisterToStage1Sector(e, ex);
                    }
                    else if (ex < STAGE_3_BOUNDARY_X)
                    {
                        stage2Enemies.Add(e);
                    }
                    else
                    {
                        stage3Enemies.Add(e);
                        if (!(e is AbyssalOverlordBossAI))
                        {
                            e.ApplyWaveScaling(2);
                        }
                    }
                    allAliveEnemies.Add(e);

                    if (e is ThunderDrakeBossAI drake)
                    {
                        stage2Boss = drake;
                    }
                    else if (e is AbyssalOverlordBossAI overlord)
                    {
                        stage3Boss = overlord;
                    }
                }
            }

            // Assign all Stage 1 core monsters into their respective crystal sectors
            foreach (var e in stage1Enemies)
            {
                RegisterToStage1Sector(e, e.transform.position.x);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        private void RegisterToStage1Sector(EnemyBase enemy, float posX)
        {
            if (enemy == null) return;
            int sector = GetStage1SectorIndex(posX);
            if (!stage1Sectors[sector].Contains(enemy))
            {
                stage1Sectors[sector].Add(enemy);
            }
        }

        private static int GetStage1SectorIndex(float posX)
        {
            if (posX < 105f) return 0;      // Sektor 1: Hutan Pemula (Kristal 1)
            if (posX < 245f) return 1;      // Sektor 2: Lembah Kobold (Kristal 2)
            return 2;                       // Sektor 3: Reruntuhan Kuno & Sarang Naga (Kristal 3)
        }

        private void SpawnEnemyToStage(EnemyBase template, Vector3 pos, List<EnemyBase> stageList)
        {
            if (template == null) return;

            EnemyBase enemyInstance;
            if (!allAliveEnemies.Contains(template))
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
            GroundSnapUtility.SnapColliderAndTransformToGround(enemyInstance.gameObject);
            enemyInstance.ResetForNextWave(enemyInstance.transform.position, 1);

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
            int newStage = px < STAGE_2_BOUNDARY_X ? 1 : (px < STAGE_3_BOUNDARY_X ? 2 : 3);
            string subArea = GetSubAreaName(px);

            // Handle Stage 1 Dragon Boss awakening
            if (px >= 325f && px < STAGE_2_BOUNDARY_X && !hasAwakenedBoss && !isBossDefeated)
            {
                hasAwakenedBoss = true;
                if (templateBoss != null && templateBoss is DragonBossAI dragon)
                {
                    dragon.Awaken();
                }
            }

            // Handle Stage 2 Thunder Drake Boss awakening
            if (px >= 598f && px < STAGE_3_BOUNDARY_X && !hasAwakenedStage2Boss && !isStage2BossDefeated)
            {
                hasAwakenedStage2Boss = true;
                if (stage2Boss != null)
                {
                    stage2Boss.Awaken();
                }
            }

            // Handle Stage 3 Raja Obsidian Boss awakening
            if (px >= 868f && !hasAwakenedStage3Boss && !isStage3BossDefeated)
            {
                hasAwakenedStage3Boss = true;
                if (stage3Boss != null)
                {
                    stage3Boss.Awaken();
                }
            }

            if (newStage != currentStage)
            {
                currentStage = newStage;
                OnStageChanged?.Invoke(currentStage, GetStageName(currentStage));
                OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
            }

            if (newStage != lastAnnouncedStage || subArea != lastAnnouncedSubArea)
            {
                bool stageChanged = newStage != lastAnnouncedStage;
                lastAnnouncedStage = newStage;
                lastAnnouncedSubArea = subArea;
                AnnounceZoneOrStage(newStage, subArea, stageChanged);
            }
        }

        private void AnnounceZoneOrStage(int stage, string subArea, bool stageChanged)
        {
            if (GameUIManager.Instance == null) return;

            if (stage == 1)
            {
                if (stageChanged && subArea == "Hutan Pemula")
                {
                    GameUIManager.Instance.ShowAnnouncement("📍 STAGE 1: HUTAN EMERALD 📍", "Kumpulkan 3 Kristal dari Stage 1 & selamatkan Lyra di hutan!");
                }
                else if (subArea == "Lembah Kobold")
                {
                    GameUIManager.Instance.ShowAnnouncement("⚔️ AREA: LEMBAH KOBOLD (STAGE 1) ⚔️", "Waspada prajurit Kobold! Kumpulkan 3 Kristal untuk membuka Stage 2.");
                }
                else if (subArea == "Reruntuhan Kuno")
                {
                    GameUIManager.Instance.ShowAnnouncement("💀 AREA: RERUNTUHAN KUNO (STAGE 1) 💀", "Tengkorak Emas menjaga jalan menuju Sarang Naga & Gerbang Stage 2!");
                }
                else if (subArea == "Sarang Naga" && !isBossDefeated)
                {
                    GameUIManager.Instance.ShowAnnouncement("🔥 AREA BOSS STAGE 1: SARANG NAGA 🔥", "Kalahkan Dragon Boss Naga & pastikan 3 Kristal terkumpul!");
                }
            }
            else if (stage == 2)
            {
                if (stageChanged)
                {
                    GameUIManager.Instance.ShowAnnouncement("🌙 STAGE 2: HUTAN MISTIK MALAM 🌙", "Selamat datang di Stage 2! Selamatkan Aldric & kalahkan Thunder Drake!");
                }
                else if (subArea == "Reruntuhan Kristal Beku")
                {
                    GameUIManager.Instance.ShowAnnouncement("❄️ AREA: RERUNTUHAN KRISTAL BEKU ❄️", "Waspada Frost Golem & Obsidian Bull di kegelapan!");
                }
                else if (subArea == "Kuil Thunder Drake" && !isStage2BossDefeated)
                {
                    GameUIManager.Instance.ShowAnnouncement("⚡ BOSS ARENA: KUIL THUNDER DRAKE ⚡", "Kalahkan Thunder Drake untuk membuka Gerbang Stage 3!");
                }
            }
            else
            {
                if (stageChanged)
                {
                    GameUIManager.Instance.ShowAnnouncement("🌋 STAGE 3: NGARAI OBSIDIAN 🌋", "Area Terakhir! Selamatkan Selena & kalahkan Raja Obsidian!");
                }
                else if (subArea == "Ngarai Senja")
                {
                    GameUIManager.Instance.ShowAnnouncement("💜 AREA: NGARAI SENJA (STAGE 3) 💜", "Pasukan elit Obsidian menghadang jalan menuju Tahta Raja!");
                }
                else if (subArea == "Tahta Raja Obsidian" && !isStage3BossDefeated)
                {
                    GameUIManager.Instance.ShowAnnouncement("🔥 FINAL BOSS ARENA: TAHTA RAJA OBSIDIAN 🔥", "Bersama seluruh tim, kalahkan Raja Obsidian untuk menamatkan game!");
                }
            }
        }

        public string GetSubAreaName(float px)
        {
            if (px < STAGE_2_BOUNDARY_X)
            {
                if (px < 100f) return "Hutan Pemula";
                if (px < 240f) return "Lembah Kobold";
                if (px < 330f) return "Reruntuhan Kuno";
                return "Sarang Naga";
            }
            else if (px < STAGE_3_BOUNDARY_X)
            {
                if (px < 495f) return "Gerbang Mistik";
                if (px < 590f) return "Reruntuhan Kristal Beku";
                return "Kuil Thunder Drake";
            }
            else
            {
                if (px < 765f) return "Gerbang Obsidian";
                if (px < 860f) return "Ngarai Senja";
                return "Tahta Raja Obsidian";
            }
        }

        public string GetStageName(int stage)
        {
            if (stage == 1) return "Hutan Emerald";
            if (stage == 2) return "Hutan Mistik Malam";
            return "Ngarai Obsidian";
        }

        public int GetAliveCountForStage(int stage)
        {
            List<EnemyBase> list = stage == 1 ? stage1Enemies : (stage == 2 ? stage2Enemies : stage3Enemies);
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
            int alive = GetAliveCountForStage(currentStage);

            if (currentStage == 1)
            {
                int crystals = PlayerStats.Instance != null ? PlayerStats.Instance.Crystals : 0;
                int req = PlayerStats.Instance != null ? PlayerStats.Instance.RequiredCrystalsForStage2 : 3;

                if (crystals >= req)
                {
                    return $"✨ Kristal {crystals}/{req} Lengkap! Gerbang Stage 2 Terbuka ➡️";
                }

                string area = GetSubAreaName(px);
                return $"💎 Kristal: {crystals}/{req} | {area} | Musuh: {alive}";
            }
            else if (currentStage == 2)
            {
                if (isStage2BossDefeated)
                {
                    return "✨ Thunder Drake Kalah! Gerbang Stage 3 Terbuka ➡️";
                }

                string area = GetSubAreaName(px);
                int distBoss = Mathf.Max(0, Mathf.RoundToInt(628f - px));
                if (px >= 595f)
                {
                    return $"⚡ Kalahkan Boss Thunder Drake! | Musuh: {alive}";
                }
                return $"🌙 {area} | Jarak Boss: {distBoss}m ➡️ | Musuh: {alive}";
            }
            else
            {
                if (isStage3BossDefeated)
                {
                    return "🏆 SEMUA 3 STAGE DITAKLUKKAN! Selamat!";
                }

                string area = GetSubAreaName(px);
                int distBoss = Mathf.Max(0, Mathf.RoundToInt(898f - px));
                if (px >= 862f)
                {
                    return $"🔥 Kalahkan Final Boss Raja Obsidian! | Musuh: {alive}";
                }
                return $"🌋 {area} | Jarak Boss Akhir: {distBoss}m ➡️ | Musuh: {alive}";
            }
        }

        public void NotifyBossDefeated()
        {
            if (isBossDefeated) return;
            isBossDefeated = true;

            int bonusGold = 750;
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.AddGold(bonusGold);
                FloatingTextManager.ShowText("NAGA KALAH! +750 GOLD", PlayerStats.Instance.transform.position + Vector3.up * 2f, Color.yellow, 2.5f);
            }

            bool hasCrystals = PlayerStats.Instance != null && PlayerStats.Instance.HasAllStage2Crystals;
            if (GameUIManager.Instance != null)
            {
                string sub = hasCrystals
                    ? "Semua 3 Kristal Terkumpul! Gerbang Stage 2 Terbuka (+750 Gold) ➡️"
                    : "Naga Berhasil Dikalahkan (+750 Gold)! Ambil Kristal untuk buka Stage 2!";
                GameUIManager.Instance.ShowAnnouncement("🏆 BOSS STAGE 1 DIKALAHKAN! 🏆", sub, 4.8f);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        public void NotifyStage2BossDefeated()
        {
            if (isStage2BossDefeated) return;
            isStage2BossDefeated = true;

            StageGate.RefreshAllGates();

            int bonusGold = 1500;
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.AddGold(bonusGold);
                FloatingTextManager.ShowText("STAGE 2 CLEARED! +1500 GOLD", PlayerStats.Instance.transform.position + Vector3.up * 2f, Color.cyan, 2.8f);
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowAnnouncement("⚡ THUNDER DRAKE DIKALAHKAN! ⚡", "Gerbang Stage 3: Ngarai Obsidian Sekarang Terbuka (+1500 Gold) ➡️", 4.5f);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        public void NotifyStage3BossDefeated()
        {
            if (isStage3BossDefeated) return;
            isStage3BossDefeated = true;

            int bonusGold = 2500;
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.AddGold(bonusGold);
                FloatingTextManager.ShowText("VICTORY! +2500 GOLD", PlayerStats.Instance.transform.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.25f, 1f), 3.0f);
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowAnnouncement("🏆 RAJA OBSIDIAN DIKALAHKAN! 🏆", "Selamat! Stage 1, 2 & 3 Selesai (+2500 Gold)! Menyiapkan layar kemenangan 🎉", 3.2f);
            }

            StartCoroutine(ShowVictoryScreenRoutine());
            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        private IEnumerator ShowVictoryScreenRoutine()
        {
            yield return new WaitForSeconds(1.4f);
            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ShowVictoryScreen();
            }
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            allAliveEnemies.Remove(enemy);

            if (stage1Enemies.Contains(enemy))
            {
                TryDropStage2Crystal(enemy);
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }

        private void TryDropStage2Crystal(EnemyBase enemy)
        {
            var stats = PlayerStats.Instance;
            int collected = stats != null ? stats.Crystals : 0;
            int required = stats != null ? stats.RequiredCrystalsForStage2 : 3;
            if (collected + CrystalPickup.ActiveUncollectedCount >= required) return;

            // Locate which of the 3 Stage 1 sectors this monster belongs to.
            // Each sector can drop AT MOST 1 crystal so all 3 crystals are spread across Stage 1!
            int sector = -1;
            for (int s = 0; s < stage1Sectors.Length; s++)
            {
                if (stage1Sectors[s].Contains(enemy))
                {
                    sector = s;
                    break;
                }
            }
            if (sector < 0) sector = GetStage1SectorIndex(enemy.GetInitialPosition().x);

            if (sectorCrystalDropped[sector]) return;

            // Count remaining alive monsters in THIS sector
            var sectorList = stage1Sectors[sector];
            int aliveInSector = 0;
            for (int i = 0; i < sectorList.Count; i++)
            {
                if (sectorList[i] != null && !sectorList[i].IsDead && sectorList[i].gameObject.activeSelf)
                {
                    aliveInSector++;
                }
            }

            bool isSectorBossOrFinal = (enemy.Tier == 4) || (aliveInSector == 0);
            bool pastHalfwayInSector = aliveInSector <= Mathf.Max(1, sectorList.Count / 2);

            bool shouldDrop = isSectorBossOrFinal || (pastHalfwayInSector && UnityEngine.Random.value <= 0.45f);
            if (shouldDrop)
            {
                sectorCrystalDropped[sector] = true;
                CrystalPickup.SpawnAt(enemy.transform.position);
            }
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
                SpawnEnemyToStage(templateKobold, new Vector3(135f, -1.85f, 0), stage1Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(165f, -1.85f, 0), stage1Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(195f, -1.85f, 0), stage1Enemies);
                SpawnEnemyToStage(templateKobold, new Vector3(225f, -1.85f, 0), stage1Enemies);
                if (templateBat != null)
                {
                    Vector3 batPos = templateBat.GetInitialPosition();
                    if (batPos.sqrMagnitude < 0.1f) batPos = new Vector3(175.91f, 0.5f, 0f);
                    else if (batPos.y < -1f) batPos.y = 0.5f;
                    SpawnEnemyToStage(templateBat, batPos, stage1Enemies);
                }
                SpawnEnemyToStage(templateYellowSkel, new Vector3(265f, -2.35f, 0), stage1Enemies);
                SpawnEnemyToStage(templateYellowSkel, new Vector3(290f, -2.35f, 0), stage1Enemies);
                SpawnEnemyToStage(templateYellowSkel, new Vector3(318f, -2.35f, 0), stage1Enemies);
            }
            else if (stage == 2)
            {
                foreach (var e in stage2Enemies)
                {
                    if (e != null && !(e is ThunderDrakeBossAI))
                    {
                        e.ResetForNextWave(e.GetInitialPosition(), 1);
                        allAliveEnemies.Add(e);
                    }
                }
            }
            else if (stage == 3)
            {
                foreach (var e in stage3Enemies)
                {
                    if (e != null && !(e is AbyssalOverlordBossAI))
                    {
                        e.ResetForNextWave(e.GetInitialPosition(), 2);
                        allAliveEnemies.Add(e);
                    }
                }
            }

            OnWaveUpdated?.Invoke(currentStage, GetAliveCountForStage(currentStage));
        }
    }
}
