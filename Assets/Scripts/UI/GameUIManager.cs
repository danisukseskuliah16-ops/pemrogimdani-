using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Player;
using DaniGame.Enemies;
using DaniGame.Wave;
using DaniGame.Shop;
using DaniGame.Core;

namespace DaniGame.UI
{
    public class GameUIManager : MonoBehaviour
    {
        public static GameUIManager Instance { get; private set; }

        private PlayerStats playerStats;
        private PlayerCombat playerCombat;
        private DragonBossAI activeBoss;

        // Target Enemy HUD (for regular enemies attacked by player)
        private EnemyBase targetEnemy;
        private float targetEnemyTimer = 0f;
        private float targetLagHp = 0f;

        // Real-Time Easing Lag Bars (Damage Ghost Trails)
        private float playerLagHp = 100f;
        private float bossLagHp = 480f;

        // Shop & Prompt state
        private bool isShopOpen = false;
        private bool isPromptVisible = false;
        private string promptText = "[E] Buka Toko";

        // Announcements
        private string announcementTitle = "";
        private string announcementSub = "";
        private float announcementTimer = 0f;
        private float announcementDuration = 3.0f;

        // UI Toggles
        private bool showControls = true;
        private bool showBossBar = false;

        // Procedural HD Textures
        private Texture2D panelTex;
        private Texture2D goldPanelTex;
        private Texture2D cardTex;
        private Texture2D cardReadyTex;
        private Texture2D cardActiveTex;
        private Texture2D recessedBgTex;
        private Texture2D playerHpFillTex;
        private Texture2D bossHpFillTex;
        private Texture2D targetHpFillTex;
        private Texture2D lagBarTex;
        private Texture2D goldBadgeTex;
        private Texture2D cooldownOverlayTex;

        // Custom HD Styles
        private GUIStyle titleHeaderStyle;
        private GUIStyle subHeaderStyle;
        private GUIStyle boldCenterStyle;
        private GUIStyle normalStyle;
        private GUIStyle normalRightStyle;
        private GUIStyle goldStyle;
        private GUIStyle buttonStyle;
        private GUIStyle buyButtonStyle;
        private GUIStyle promptStyle;
        private GUIStyle keyBadgeStyle;

        private HashSet<ShopTrigger> activeShopsInRange = new HashSet<ShopTrigger>();

        public bool IsNearShop => activeShopsInRange.Count > 0;

        public void RegisterShopInRange(ShopTrigger shop, bool inRange, string text = "[E] Buka Toko")
        {
            if (inRange)
            {
                activeShopsInRange.Add(shop);
                isPromptVisible = true;
                promptText = text;
            }
            else
            {
                activeShopsInRange.Remove(shop);
                if (activeShopsInRange.Count == 0)
                {
                    isPromptVisible = false;
                    if (isShopOpen) ToggleShop(false);
                }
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

            CreateHDTextures();
        }

        private void Start()
        {
            playerStats = PlayerStats.Instance;
            if (playerStats != null)
            {
                playerCombat = playerStats.GetComponent<PlayerCombat>();
                playerLagHp = playerStats.CurrentHealth;
            }
        }

        private void Update()
        {
            if (playerStats == null)
            {
                playerStats = PlayerStats.Instance;
                if (playerStats != null)
                {
                    playerCombat = playerStats.GetComponent<PlayerCombat>();
                    playerLagHp = playerStats.CurrentHealth;
                }
            }

            // Real-Time Smooth Easing for Player Lag HP
            if (playerStats != null)
            {
                float targetHp = playerStats.CurrentHealth;
                if (playerLagHp > targetHp)
                {
                    playerLagHp = Mathf.MoveTowards(playerLagHp, targetHp, Time.deltaTime * Mathf.Max(35f, Mathf.Abs(playerLagHp - targetHp) * 2.8f));
                }
                else
                {
                    playerLagHp = targetHp;
                }
            }

            // Real-Time Smooth Easing for Boss Lag HP
            if (activeBoss != null && !activeBoss.IsDead)
            {
                float targetHp = activeBoss.CurrentHealth;
                if (bossLagHp > targetHp)
                {
                    bossLagHp = Mathf.MoveTowards(bossLagHp, targetHp, Time.deltaTime * Mathf.Max(60f, Mathf.Abs(bossLagHp - targetHp) * 2.8f));
                }
                else
                {
                    bossLagHp = targetHp;
                }
            }

            // Real-Time Smooth Easing for Target Enemy Lag HP
            if (targetEnemyTimer > 0f)
            {
                targetEnemyTimer -= Time.deltaTime;
                if (targetEnemy != null)
                {
                    float targetHp = targetEnemy.CurrentHealth;
                    if (targetLagHp > targetHp)
                    {
                        targetLagHp = Mathf.MoveTowards(targetLagHp, targetHp, Time.deltaTime * Mathf.Max(40f, Mathf.Abs(targetLagHp - targetHp) * 3f));
                    }
                    else
                    {
                        targetLagHp = targetHp;
                    }
                }
            }
            else
            {
                targetEnemy = null;
            }

            if (announcementTimer > 0f)
            {
                announcementTimer -= Time.deltaTime;
            }

            // Controls toggle shortcut [H]
            if (InputHelper.IsHelpTogglePressed())
            {
                showControls = !showControls;
            }

            // Cancel / Interact logic
            if (InputHelper.IsCancelPressed())
            {
                if (isShopOpen) ToggleShop(false);
            }
            else if (InputHelper.IsInteractPressed())
            {
                if (isShopOpen)
                {
                    ToggleShop(false);
                }
                else
                {
                    if (IsNearShop)
                    {
                        ToggleShop(true);
                    }
                    else if (playerStats != null)
                    {
                        FloatingTextManager.ShowText("Dekati Toko / Rumah untuk Belanja [E]!", playerStats.transform.position + Vector3.up * 1.5f, Color.yellow);
                    }
                }
            }
        }

        public void RegisterTargetEnemy(EnemyBase enemy)
        {
            if (enemy == null || enemy.IsDead || (activeBoss != null && enemy == activeBoss)) return;

            targetEnemy = enemy;
            targetEnemyTimer = 4.0f;
            if (targetLagHp <= 0.01f || Mathf.Abs(targetLagHp - enemy.CurrentHealth) > enemy.MaxHealth * 0.5f)
            {
                targetLagHp = enemy.CurrentHealth;
            }
        }

        public void ShowInteractPrompt(bool show, string text = "[E] Buka Toko")
        {
            isPromptVisible = show;
            promptText = text;
        }

        public void ToggleShop()
        {
            ToggleShop(!isShopOpen);
        }

        public void ToggleShop(bool open)
        {
            isShopOpen = open;
            if (playerStats != null)
            {
                var controller = playerStats.GetComponent<PlayerController>();
                if (controller != null) controller.CanMove = !isShopOpen;
            }
        }

        public void RegisterBoss(DragonBossAI boss)
        {
            activeBoss = boss;
            if (boss != null)
            {
                bossLagHp = boss.CurrentHealth;
                if (boss.HasAwakened) showBossBar = true;
            }
        }

        public void ShowBossBar(bool show)
        {
            showBossBar = show;
        }

        public void UpdateBossBar(DragonBossAI boss)
        {
            activeBoss = boss;
            showBossBar = boss != null && !boss.IsDead;
        }

        public void ShowAnnouncement(string title, string subtitle, float duration = 3.0f)
        {
            announcementTitle = title;
            announcementSub = subtitle;
            announcementDuration = duration;
            announcementTimer = duration;
        }

        private void OnGUI()
        {
            InitHDStyles();

            DrawPlayerHUD();
            DrawWaveBanner();
            DrawSkillCooldownHUD();
            DrawControlsHelp();

            if (showBossBar && activeBoss != null && !activeBoss.IsDead)
            {
                DrawBossHealthBar();
            }
            else if (targetEnemy != null && !targetEnemy.IsDead && targetEnemyTimer > 0f)
            {
                DrawTargetEnemyHUD();
            }

            if (announcementTimer > 0f)
            {
                DrawAnnouncementBanner();
            }

            if (isPromptVisible && !isShopOpen)
            {
                DrawInteractPrompt();
            }

            if (isShopOpen)
            {
                DrawShopModal();
            }

            if (playerStats != null && playerStats.isDead)
            {
                DrawGameOverScreen();
            }
        }

        // ==========================================
        // 1. PLAYER HUD (Top-Left)
        // ==========================================
        private void DrawPlayerHUD()
        {
            if (playerStats == null) return;

            float curHp = playerStats.CurrentHealth;
            float maxHp = Mathf.Max(playerStats.MaxHealth, 1f);
            float hpPct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(playerLagHp / maxHp);

            // Acrylic Glass Panel
            Rect panelRect = new Rect(20, 20, 280, 102);
            GUI.DrawTexture(panelRect, panelTex);

            // Low-HP Emergency Pulsing Border
            if (hpPct <= 0.30f && !playerStats.isDead)
            {
                float pulse = Mathf.PingPong(Time.time * 4f, 1f);
                Color oldCol = GUI.color;
                GUI.color = new Color(1f, 0.2f, 0.2f, pulse * 0.7f);
                GUI.DrawTexture(panelRect, cardReadyTex);
                GUI.color = oldCol;
            }

            // Hero Badge & Title
            DrawShadowLabel(new Rect(32, 26, 170, 20), "🛡️ KSATRIA DANI", titleHeaderStyle, Color.white, Color.black);
            DrawShadowLabel(new Rect(200, 27, 90, 18), $"Lv.{playerStats.SkillLevel}", normalRightStyle, new Color(0.7f, 0.85f, 1f, 1f), Color.black);

            // Health Bar Recessed Slot
            Rect slotRect = new Rect(32, 48, 256, 22);
            GUI.DrawTexture(slotRect, recessedBgTex);

            // Lag Bar (Damage Ghost Trail)
            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0)
            {
                Rect lagRect = new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4);
                GUI.DrawTexture(lagRect, lagBarTex);
            }

            // Real-Time Active HP Fill
            float fillW = Mathf.Max(0, (slotRect.width - 4) * hpPct);
            if (fillW > 0)
            {
                Rect fillRect = new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4);
                GUI.DrawTexture(fillRect, playerHpFillTex);
            }

            // Numeric Live HP Label (Centered over bar)
            string hpString = $"HP: {Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}  ({Mathf.RoundToInt(hpPct * 100f)}%)";
            DrawShadowLabel(slotRect, hpString, boldCenterStyle, Color.white, Color.black);

            // Gold Counter Button (Clickable to open Toko!)
            Rect goldRect = new Rect(32, 74, 126, 28);
            GUI.DrawTexture(goldRect, goldBadgeTex);
            if (GUI.Button(goldRect, $"💰 {playerStats.Gold} Gold", goldStyle))
            {
                ToggleShop(!isShopOpen);
            }

            // Attack Damage Stat Badge
            Rect statRect = new Rect(164, 74, 60, 28);
            GUI.DrawTexture(statRect, cardTex);
            DrawShadowLabel(statRect, $"⚔️ {Mathf.RoundToInt(playerStats.AttackDamage)}", boldCenterStyle, Color.white, Color.black);

            // Shield Defense Stat Badge
            Rect defRect = new Rect(228, 74, 60, 28);
            GUI.DrawTexture(defRect, playerStats.isBlocking ? cardActiveTex : cardTex);
            DrawShadowLabel(defRect, "🛡️ 85%", boldCenterStyle, playerStats.isBlocking ? new Color(0.3f, 0.9f, 1f, 1f) : new Color(0.8f, 0.9f, 1f, 1f), Color.black);
        }

        // ==========================================
        // 2. WAVE & STAGE BANNER (Top-Center)
        // ==========================================
        private void DrawWaveBanner()
        {
            var wm = WaveManager.Instance;
            int stage = wm != null ? wm.CurrentStage : 1;
            string stageName = wm != null ? wm.CurrentStageName : "Hutan Pemula";
            string statusText = wm != null ? wm.GetStageStatusText() : "Eksplorasi Dunia";

            float w = 390;
            float h = 52;
            float x = (Screen.width - w) / 2f;
            float y = 14;

            Rect bannerRect = new Rect(x, y, w, h);
            GUI.DrawTexture(bannerRect, stage == 4 ? goldPanelTex : panelTex);

            string title;
            if (stage == 4) title = "🔥 SARANG NAGA (BOSS ARENA) 🔥";
            else if (stage == 5) title = "🌟 STAGE 5: DUNIA BARU 🌟";
            else title = $"📍 STAGE {stage}: {stageName.ToUpper()}";

            Color titleCol = stage == 4 ? new Color(1f, 0.75f, 0.2f, 1f) : Color.white;
            DrawShadowLabel(new Rect(x, y + 6, w, 20), title, titleHeaderStyle, titleCol, Color.black);
            DrawShadowLabel(new Rect(x, y + 27, w, 20), statusText, normalStyle, new Color(0.85f, 0.92f, 1f, 1f), Color.black);
        }

        // ==========================================
        // 3. TARGET ENEMY HUD (Top-Center below banner)
        // ==========================================
        private void DrawTargetEnemyHUD()
        {
            if (targetEnemy == null || targetEnemy.IsDead) return;

            float alpha = Mathf.Clamp01(targetEnemyTimer / 0.5f);
            Color oldCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = 360;
            float h = 54;
            float x = (Screen.width - w) / 2f;
            float y = 72;

            Rect rect = new Rect(x, y, w, h);
            GUI.DrawTexture(rect, panelTex);

            string stars = targetEnemy.Tier == 3 ? "★★★ [ELIT]" : (targetEnemy.Tier == 2 ? "★★" : "★");
            Color nameCol = targetEnemy.Tier == 3 ? new Color(1f, 0.85f, 0.3f, 1f) : Color.white;
            DrawShadowLabel(new Rect(x + 12, y + 4, w - 24, 18), $"[Lv.{targetEnemy.Level}] {targetEnemy.EnemyName} {stars}", titleHeaderStyle, nameCol, Color.black);

            float curHp = targetEnemy.CurrentHealth;
            float maxHp = Mathf.Max(targetEnemy.MaxHealth, 1f);
            float pct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(targetLagHp / maxHp);

            // Health Bar Slot
            Rect slotRect = new Rect(x + 14, y + 26, w - 28, 18);
            GUI.DrawTexture(slotRect, recessedBgTex);

            // Lag Bar (Damage Ghost Trail)
            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0)
            {
                GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4), lagBarTex);
            }

            // Real-Time Active HP Fill
            float fillW = Mathf.Max(0, (slotRect.width - 4) * pct);
            if (fillW > 0)
            {
                GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4), targetHpFillTex);
            }

            string text = $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}  ({Mathf.RoundToInt(pct * 100f)}%)";
            DrawShadowLabel(slotRect, text, boldCenterStyle, Color.white, Color.black);

            GUI.color = oldCol;
        }

        // ==========================================
        // 4. EPIC BOSS HEALTH BAR (Top-Center)
        // ==========================================
        private void DrawBossHealthBar()
        {
            float w = 660;
            float h = 68;
            float x = (Screen.width - w) / 2f;
            float y = 70;

            Rect bossBg = new Rect(x, y, w, h);
            GUI.DrawTexture(bossBg, goldPanelTex);

            string title = activeBoss.IsEnraged ? "🔥 NAGA PURBA (FASE AMUKAN / ENRAGED!) 🔥" : "🐲 DRAGON BOSS NAGA - PENJAGA GERBANG 🐲";
            Color titleCol = activeBoss.IsEnraged ? new Color(1f, 0.4f, 0.2f, 1f) : new Color(1f, 0.88f, 0.35f, 1f);
            DrawShadowLabel(new Rect(x, y + 6, w, 20), title, titleHeaderStyle, titleCol, Color.black);

            float curHp = activeBoss.CurrentHealth;
            float maxHp = Mathf.Max(activeBoss.MaxHealth, 1f);
            float pct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(bossLagHp / maxHp);

            // Recessed Health Slot
            Rect slotRect = new Rect(x + 18, y + 28, w - 36, 22);
            GUI.DrawTexture(slotRect, recessedBgTex);

            // Lag Bar (Damage Ghost Trail)
            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0)
            {
                GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4), lagBarTex);
            }

            // Real-Time Molten Dragon Flame Fill
            float fillW = Mathf.Max(0, (slotRect.width - 4) * pct);
            if (fillW > 0)
            {
                GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4), bossHpFillTex);
            }

            // 50% Enrage Marker
            float midX = slotRect.x + slotRect.width * 0.5f;
            GUI.DrawTexture(new Rect(midX - 1, slotRect.y, 2, slotRect.height), lagBarTex);

            string text = $"[ {Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)} HP ]  ({(pct * 100f):F1}%)";
            DrawShadowLabel(slotRect, text, boldCenterStyle, Color.white, Color.black);

            // Phase indicator subtitle below
            string phaseNote = activeBoss.IsEnraged ? "⚡ FASE 2: KECEPATAN & FREKUENSI API MENINGKAT!" : "⚡ 50% HP: TRIGGER AMUKAN (ENRAGE)";
            DrawShadowLabel(new Rect(x, y + 50, w, 16), phaseNote, normalStyle, new Color(0.95f, 0.75f, 0.35f, 1f), Color.black);
        }

        // ==========================================
        // 5. SKILL COOLDOWN DECK (Bottom-Center)
        // ==========================================
        private void DrawSkillCooldownHUD()
        {
            if (playerCombat == null) return;

            float cardW = 165;
            float cardH = 62;
            float gap = 16;
            int count = 2;
            float totalW = count * cardW + (count - 1) * gap;
            float startX = (Screen.width - totalW) / 2f;
            float y = Screen.height - cardH - 18;

            // Skill 1: Heavy Thrust (Shift / L)
            float thrustCd = playerCombat.HeavyThrustCooldownPct;
            float thrustTimeRemaining = thrustCd * playerCombat.GetHeavyThrustCooldownMax();
            DrawSkillCard(
                new Rect(startX + 0 * (cardW + gap), y, cardW, cardH),
                "[SHIFT / L]",
                "Heavy Thrust (Tusukan)",
                thrustCd,
                thrustTimeRemaining,
                false
            );

            // Skill 2: Shield Guard (K / Right Click)
            bool isBlocking = playerStats != null && playerStats.isBlocking;
            DrawSkillCard(
                new Rect(startX + 1 * (cardW + gap), y, cardW, cardH),
                "[K / R-KLIK]",
                "Shield Guard (Tangkis)",
                0f,
                0f,
                true,
                isBlocking
            );
        }

        private void DrawSkillCard(Rect rect, string hotkey, string skillName, float cooldownPct, float secondsLeft, bool isToggle, bool isToggleActive = false)
        {
            bool isReady = !isToggle && cooldownPct <= 0.01f;

            if (isToggle && isToggleActive)
            {
                GUI.DrawTexture(rect, cardActiveTex);
            }
            else if (isReady)
            {
                GUI.DrawTexture(rect, cardReadyTex);
            }
            else
            {
                GUI.DrawTexture(rect, cardTex);
            }

            // Cooldown overlay wipe
            if (cooldownPct > 0.01f)
            {
                Rect cdRect = new Rect(rect.x + 2, rect.y + 2 + (rect.height - 4) * (1f - cooldownPct), rect.width - 4, (rect.height - 4) * cooldownPct);
                GUI.DrawTexture(cdRect, cooldownOverlayTex);
            }

            // Hotkey Header
            Color hotkeyCol = isReady ? new Color(0.3f, 1f, 0.6f, 1f) : (isToggleActive ? new Color(0.4f, 0.9f, 1f, 1f) : Color.white);
            DrawShadowLabel(new Rect(rect.x, rect.y + 6, rect.width, 18), hotkey, boldCenterStyle, hotkeyCol, Color.black);

            // Skill Name
            DrawShadowLabel(new Rect(rect.x, rect.y + 25, rect.width, 18), skillName, normalStyle, new Color(0.85f, 0.92f, 1f, 1f), Color.black);

            // Status Badge
            if (cooldownPct > 0.01f)
            {
                DrawShadowLabel(new Rect(rect.x, rect.y + 42, rect.width, 16), $"⏳ {secondsLeft:F1}s", boldCenterStyle, new Color(1f, 0.8f, 0.2f, 1f), Color.black);
            }
            else if (isToggle)
            {
                string status = isToggleActive ? "🛡️ MENANGKIS (-85%)" : "🛡️ Siap Bertahan";
                DrawShadowLabel(new Rect(rect.x, rect.y + 42, rect.width, 16), status, boldCenterStyle, isToggleActive ? new Color(0.4f, 1f, 1f, 1f) : new Color(0.7f, 0.8f, 0.9f, 1f), Color.black);
            }
            else
            {
                DrawShadowLabel(new Rect(rect.x, rect.y + 42, rect.width, 16), "⚡ SIAP! [READY]", boldCenterStyle, new Color(0.3f, 1f, 0.5f, 1f), Color.black);
            }
        }

        // ==========================================
        // 6. ANNOUNCEMENT BANNER
        // ==========================================
        private void DrawAnnouncementBanner()
        {
            float alpha = Mathf.Clamp01(announcementTimer / 0.5f);
            Color oldCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = 520;
            float h = 84;
            float x = (Screen.width - w) / 2f;
            float y = 145;

            Rect bannerRect = new Rect(x, y, w, h);
            GUI.DrawTexture(bannerRect, goldPanelTex);

            DrawShadowLabel(new Rect(x, y + 12, w, 32), announcementTitle, titleHeaderStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 46, w, 28), announcementSub, boldCenterStyle, Color.white, Color.black);

            GUI.color = oldCol;
        }

        // ==========================================
        // 7. INTERACTION PROMPT
        // ==========================================
        private void DrawInteractPrompt()
        {
            float w = 320;
            float h = 48;
            float x = (Screen.width - w) / 2f;
            float y = Screen.height - 140;

            Rect promptRect = new Rect(x, y, w, h);
            GUI.DrawTexture(promptRect, goldBadgeTex);

            if (GUI.Button(promptRect, $"🛒 {promptText} (Klik / [E])", promptStyle))
            {
                ToggleShop(true);
            }
        }

        // ==========================================
        // 8. CONTROLS HELP PANEL (Top-Right)
        // ==========================================
        private void DrawControlsHelp()
        {
            float w = 240;
            float h = showControls ? 255 : 36;
            float x = Screen.width - w - 20;
            float y = 20;

            Rect rect = new Rect(x, y, w, h);
            GUI.DrawTexture(rect, panelTex);

            string btnLabel = showControls ? "📖 Panduan Kontrol [-]" : "📖 Panduan [H] [+]";
            if (GUI.Button(new Rect(x + 8, y + 6, w - 16, 24), btnLabel, buttonStyle))
            {
                showControls = !showControls;
            }

            if (showControls)
            {
                float rowY = y + 36;
                float rowH = 22;

                DrawKeyRow(x + 12, rowY + 0 * rowH, "[A] [D]", "Bergerak Kiri / Kanan");
                DrawKeyRow(x + 12, rowY + 1 * rowH, "[Space]", "Melompat");
                DrawKeyRow(x + 12, rowY + 2 * rowH, "[J / Klik-Kiri]", "Tebas Kombo");
                DrawKeyRow(x + 12, rowY + 3 * rowH, "[Shift / L]", "Heavy Thrust");
                DrawKeyRow(x + 12, rowY + 4 * rowH, "[K / Klik-Kanan]", "Tangkis (-85% Dmg)");
                DrawKeyRow(x + 12, rowY + 5 * rowH, "[Scroll]", "Zoom Kamera");
                DrawKeyRow(x + 12, rowY + 6 * rowH, "[E]", "Buka / Tutup Toko");
                DrawKeyRow(x + 12, rowY + 7 * rowH, "[H]", "Minimize Panduan");

                if (GUI.Button(new Rect(x + 12, y + 215, w - 24, 28), isShopOpen ? "❌ Tutup Toko [E]" : "🛒 Buka Toko [E]", buyButtonStyle))
                {
                    ToggleShop(!isShopOpen);
                }
            }
        }

        private void DrawKeyRow(float x, float y, string key, string desc)
        {
            DrawShadowLabel(new Rect(x, y, 95, 20), key, keyBadgeStyle, new Color(1f, 0.85f, 0.3f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 95, y, 130, 20), desc, normalStyle, new Color(0.88f, 0.94f, 1f, 1f), Color.black);
        }

        // ==========================================
        // 9. SHOP MODAL
        // ==========================================
        private void DrawShopModal()
        {
            var shop = ShopManager.Instance;
            if (shop == null || playerStats == null) return;

            float w = 520;
            float h = 420;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            Rect modalRect = new Rect(x, y, w, h);
            GUI.DrawTexture(modalRect, panelTex);

            // Header Banner
            Rect headerRect = new Rect(x + 12, y + 12, w - 24, 60);
            GUI.DrawTexture(headerRect, goldPanelTex);
            DrawShadowLabel(new Rect(x, y + 18, w, 26), "🏰 TOKO PERLENGKAPAN PETUALANG 🏰", titleHeaderStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 44, w, 22), $"💰 Gold Kamu: {playerStats.Gold} Gold", goldStyle, new Color(1f, 0.92f, 0.4f, 1f), Color.black);

            float startY = y + 84;
            float rowH = 68;

            // Item 1: Heal Potion
            DrawShopRow(x, startY + 0 * rowH, w, "🧪 Pulihkan Darah (+50 HP)", "Memulihkan 50 HP seketika saat genting", $"💰 {shop.GetHealCost()} Gold", "Beli", () =>
            {
                shop.BuyHealPotion();
            });

            // Item 2: Max HP Upgrade
            DrawShopRow(x, startY + 1 * rowH, w, $"❤️ Upgrade Max HP (+25) [{GetLevelPips(shop.hpUpgradeLevel)}]", "Menambah batas maksimum nyawa ksatria", $"💰 {shop.GetMaxHpUpgradeCost()} Gold", "Upgrade", () =>
            {
                shop.BuyMaxHpUpgrade();
            });

            // Item 3: Weapon Damage Upgrade
            DrawShopRow(x, startY + 2 * rowH, w, $"⚔️ Upgrade Senjata (+6 Dmg) [{GetLevelPips(shop.damageUpgradeLevel)}]", "Meningkatkan daya tebas pedang ksatria", $"💰 {shop.GetDamageUpgradeCost()} Gold", "Upgrade", () =>
            {
                shop.BuyDamageUpgrade();
            });

            // Item 4: Heavy Thrust Skill Upgrade
            DrawShopRow(x, startY + 3 * rowH, w, $"⚡ Upgrade Heavy Thrust [{GetLevelPips(shop.skillUpgradeLevel)}]", "Mempercepat lunge dan damage tusukan", $"💰 {shop.GetSkillUpgradeCost()} Gold", "Upgrade", () =>
            {
                shop.BuySkillUpgrade();
            });

            // Close button
            if (GUI.Button(new Rect(x + (w - 180) / 2f, y + h - 46, 180, 34), "Tutup [E / ESC]", buttonStyle))
            {
                ToggleShop(false);
            }
        }

        private string GetLevelPips(int level, int max = 5)
        {
            string pips = "";
            for (int i = 1; i <= max; i++)
            {
                pips += (i <= level) ? "●" : "○";
            }
            return $"{pips} Lv.{level}";
        }

        private void DrawShopRow(float x, float y, float width, string title, string subtitle, string costText, string btnText, Action onBuy)
        {
            Rect rowRect = new Rect(x + 20, y, width - 40, 60);
            GUI.DrawTexture(rowRect, cardTex);

            DrawShadowLabel(new Rect(rowRect.x + 14, rowRect.y + 8, rowRect.width - 140, 20), title, titleHeaderStyle, Color.white, Color.black);
            DrawShadowLabel(new Rect(rowRect.x + 14, rowRect.y + 30, rowRect.width - 140, 20), subtitle, normalStyle, new Color(0.75f, 0.85f, 0.95f, 1f), Color.black);

            // Cost tag
            DrawShadowLabel(new Rect(rowRect.x + rowRect.width - 230, rowRect.y + 18, 110, 24), costText, goldStyle, new Color(1f, 0.85f, 0.25f, 1f), Color.black);

            // Buy button
            if (GUI.Button(new Rect(rowRect.x + rowRect.width - 110, rowRect.y + 14, 96, 32), btnText, buyButtonStyle))
            {
                onBuy?.Invoke();
            }
        }

        // ==========================================
        // 10. GAME OVER SCREEN
        // ==========================================
        private void DrawGameOverScreen()
        {
            float w = 460;
            float h = 230;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            Rect rect = new Rect(x, y, w, h);
            GUI.DrawTexture(rect, panelTex);

            DrawShadowLabel(new Rect(x, y + 26, w, 40), "☠️ KAMU GUGUR ☠️", titleHeaderStyle, new Color(1f, 0.25f, 0.25f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 74, w, 26), "Jangan menyerah! Bangkit dan kalahkan musuhmu!", normalStyle, new Color(0.9f, 0.95f, 1f, 1f), Color.black);

            if (GUI.Button(new Rect(x + (w - 240) / 2f, y + 140, 240, 44), "🔄 Bangkit di Checkpoint Terdekat", buyButtonStyle))
            {
                if (playerStats != null) playerStats.Respawn();
            }
        }

        // ==========================================
        // PROCEDURAL HD TEXTURE BUILDERS
        // ==========================================
        private void CreateHDTextures()
        {
            panelTex = MakeRoundedGlassTex(32, 32, 6f, new Color(0.05f, 0.08f, 0.13f, 0.92f), new Color(0.24f, 0.38f, 0.54f, 0.85f), new Color(0.45f, 0.65f, 0.9f, 0.45f));
            goldPanelTex = MakeRoundedGlassTex(32, 32, 6f, new Color(0.11f, 0.08f, 0.04f, 0.95f), new Color(0.95f, 0.68f, 0.15f, 0.95f), new Color(1f, 0.88f, 0.45f, 0.5f));
            cardTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.08f, 0.12f, 0.18f, 0.90f), new Color(0.28f, 0.40f, 0.58f, 0.75f), new Color(0.45f, 0.65f, 0.9f, 0.3f));
            cardReadyTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.05f, 0.16f, 0.11f, 0.92f), new Color(0.1f, 0.85f, 0.45f, 0.95f), new Color(0.4f, 1f, 0.7f, 0.5f));
            cardActiveTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.06f, 0.14f, 0.24f, 0.92f), new Color(0.2f, 0.75f, 1f, 0.95f), new Color(0.5f, 0.9f, 1f, 0.5f));
            goldBadgeTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.25f, 0.18f, 0.04f, 0.95f), new Color(0.98f, 0.78f, 0.18f, 0.95f), new Color(1f, 0.92f, 0.55f, 0.6f));

            recessedBgTex = MakeRecessedBarBgTex(32, 16, new Color(0.04f, 0.05f, 0.08f, 0.96f), new Color(0.18f, 0.24f, 0.34f, 0.9f));
            playerHpFillTex = MakeGradientBarTex(32, 16, new Color(0.98f, 0.22f, 0.24f, 1f), new Color(0.82f, 0.10f, 0.12f, 1f), new Color(1f, 0.55f, 0.55f, 1f));
            bossHpFillTex = MakeGradientBarTex(32, 16, new Color(1f, 0.45f, 0.08f, 1f), new Color(0.92f, 0.12f, 0.16f, 1f), new Color(1f, 0.8f, 0.4f, 1f));
            targetHpFillTex = MakeGradientBarTex(32, 16, new Color(0.95f, 0.2f, 0.35f, 1f), new Color(0.8f, 0.1f, 0.2f, 1f), new Color(1f, 0.6f, 0.7f, 1f));
            lagBarTex = MakeGradientBarTex(32, 16, new Color(1f, 0.78f, 0.18f, 1f), new Color(0.92f, 0.65f, 0.10f, 1f), new Color(1f, 0.92f, 0.5f, 1f));
            cooldownOverlayTex = MakeSolidTex(new Color(0f, 0f, 0f, 0.68f));
        }

        private Texture2D MakeSolidTex(Color col)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private Texture2D MakeRecessedBarBgTex(int w, int h, Color bgFill, Color borderCol)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isBorder = (x == 0 || x == w - 1 || y == 0 || y == h - 1);
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, borderCol);
                    }
                    else if (y >= h - 2)
                    {
                        tex.SetPixel(x, y, Color.Lerp(bgFill, Color.black, 0.6f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, bgFill);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeGradientBarTex(int w, int h, Color leftCol, Color rightCol, Color glossCol)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float normX = (float)x / Mathf.Max(w - 1, 1);
                    Color baseCol = Color.Lerp(leftCol, rightCol, normX);
                    if (y >= h - 3)
                    {
                        baseCol = Color.Lerp(baseCol, glossCol, 0.6f);
                    }
                    else if (y == 0)
                    {
                        baseCol = Color.Lerp(baseCol, Color.black, 0.4f);
                    }
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeRoundedGlassTex(int w, int h, float radius, Color bgFill, Color borderCol, Color highlightCol)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float normY = (float)y / Mathf.Max(h - 1, 1);
                for (int x = 0; x < w; x++)
                {
                    float cx = x < radius ? radius - x : (x >= w - radius ? x - (w - radius - 1) : 0);
                    float cy = y < radius ? radius - y : (y >= h - radius ? y - (h - radius - 1) : 0);
                    float dist = Mathf.Sqrt(cx * cx + cy * cy);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBorder = (dist >= radius - 1.5f) || (x == 0 || x == w - 1 || y == 0 || y == h - 1);
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, borderCol);
                    }
                    else
                    {
                        Color c = Color.Lerp(bgFill, bgFill * 1.15f, normY);
                        if (y >= h - 4)
                        {
                            c = Color.Lerp(c, highlightCol, 0.5f);
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // ==========================================
        // STYLES & SHADOW HELPERS
        // ==========================================
        private void InitHDStyles()
        {
            if (titleHeaderStyle != null) return;

            titleHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            titleHeaderStyle.normal.textColor = Color.white;

            subHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            subHeaderStyle.normal.textColor = Color.white;

            boldCenterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            boldCenterStyle.normal.textColor = Color.white;

            normalStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter
            };
            normalStyle.normal.textColor = new Color(0.85f, 0.92f, 1f, 1f);

            normalRightStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            normalRightStyle.normal.textColor = Color.white;

            goldStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            goldStyle.normal.textColor = new Color(1f, 0.85f, 0.25f, 1f);

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };

            buyButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };

            promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            promptStyle.normal.textColor = new Color(1f, 0.95f, 0.35f, 1f);

            keyBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            keyBadgeStyle.normal.textColor = new Color(1f, 0.85f, 0.3f, 1f);
        }

        private void DrawShadowLabel(Rect rect, string text, GUIStyle style, Color textColor, Color shadowColor, int offset = 1)
        {
            Color oldCol = style.normal.textColor;
            style.normal.textColor = shadowColor;
            GUI.Label(new Rect(rect.x + offset, rect.y + offset, rect.width, rect.height), text, style);
            style.normal.textColor = textColor;
            GUI.Label(rect, text, style);
            style.normal.textColor = oldCol;
        }
    }
}
