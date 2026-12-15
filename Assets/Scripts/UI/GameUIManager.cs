using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DaniGame.Player;
using DaniGame.Enemies;
using DaniGame.Wave;
using DaniGame.Shop;
using DaniGame.Core;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DaniGame.UI
{
    [DefaultExecutionOrder(-50)]
    public class GameUIManager : MonoBehaviour
    {
        public static GameUIManager Instance { get; private set; }

        private PlayerStats playerStats;
        private PlayerCombat playerCombat;
        private EnemyBase activeBoss;

        // Target Enemy HUD
        private EnemyBase targetEnemy;
        private float targetEnemyTimer = 0f;
        private float targetLagHp = 0f;

        // Real-Time Easing Lag Bars
        private float playerLagHp = 100f;
        private float bossLagHp = 480f;

        // Shop, Team Menu & Prompt state
        private bool isShopOpen = false;
        private bool isTeamMenuOpen = false;
        private int selectedRosterIndex = 0; // 0 = Main Hero, 1+ = Companions
        private bool isVictoryOpen = false;
        private bool isPromptVisible = false;
        private string promptText = "Buka Toko";
        private CompanionAI nearbyCompanion = null;
        private bool nearbyCompanionIsRevive = false;

        // Announcements
        private string announcementTitle = "";
        private string announcementSub = "";
        private float announcementTimer = 0f;

        // Compact UI Toggles (Help collapsed by default so screen stays clean!)
        private bool showControls = false;
        private bool showBossBar = false;

        // Mobile Virtual Gamepad Press Feedback
        private bool btnLeftPressed = false;
        private bool btnRightPressed = false;
        private bool btnJumpPressed = false;
        private bool btnAttackPressed = false;
        private bool btnBlockPressed = false;
        private bool btnDashPressed = false;
        private bool btnShopPressed = false;

        // Procedural Glass Textures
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

        // Mobile Circular Button Textures & Pixel Icons
        private Texture2D circleBtnNormalTex;
        private Texture2D circleBtnPressedTex;
        private Texture2D circleBtnAttackTex;
        private Texture2D circleBtnSkillReadyTex;
        private Texture2D circleBtnShieldActiveTex;
        private Texture2D circleBtnGoldTex;

        private Texture2D iconLeftTex;
        private Texture2D iconRightTex;
        private Texture2D iconJumpTex;
        private Texture2D iconSwordTex;
        private Texture2D iconShieldTex;
        private Texture2D iconThrustTex;
        private Texture2D iconShopTex;

        // Styles
        private GUIStyle titleHeaderStyle;
        private GUIStyle boldCenterStyle;
        private GUIStyle normalStyle;
        private GUIStyle normalRightStyle;
        private GUIStyle goldStyle;
        private GUIStyle buttonStyle;
        private GUIStyle buyButtonStyle;
        private GUIStyle keyBadgeStyle;
        private GUIStyle tinyLabelStyle;

        private HashSet<ShopTrigger> activeShopsInRange = new HashSet<ShopTrigger>();

        public bool IsNearShop => activeShopsInRange.Count > 0;

        public void RegisterShopInRange(ShopTrigger shop, bool inRange, string text = "Buka Toko")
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
            Time.timeScale = 1f;

            CreateHDTextures();
            CreateMobileControlAssets();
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

            UpdateLagBars();
            RefreshNearbyCompanionState();
            UpdateMobileControlsInput();

            if (announcementTimer > 0f)
            {
                announcementTimer -= Time.deltaTime;
            }

            if (InputHelper.IsHelpTogglePressed())
            {
                showControls = !showControls;
            }

            if (InputHelper.IsTeamMenuPressed() && !isVictoryOpen && (playerStats == null || !playerStats.isDead))
            {
                ToggleTeamMenu(!isTeamMenuOpen);
            }

            if (InputHelper.IsCancelPressed())
            {
                if (isTeamMenuOpen) ToggleTeamMenu(false);
                else if (isShopOpen) ToggleShop(false);
            }
            else if (InputHelper.IsInteractPressed())
            {
                if (isTeamMenuOpen)
                {
                    ToggleTeamMenu(false);
                }
                else if (isShopOpen)
                {
                    ToggleShop(false);
                }
                else if (nearbyCompanion != null && TeamManager.Instance != null && playerStats != null)
                {
                    TeamManager.Instance.TryInteractWithNearest(playerStats.transform.position, 3.8f);
                    RefreshNearbyCompanionState();
                }
                else if (IsNearShop)
                {
                    ToggleShop(true);
                }
                else if (playerStats != null)
                {
                    FloatingTextManager.ShowText("Dekati Rumah/Toko atau Rekan Setim untuk Interaksi!", playerStats.transform.position + Vector3.up * 1.5f, Color.yellow);
                }
            }
        }

        private void UpdateLagBars()
        {
            if (playerStats != null)
            {
                float targetHp = playerStats.CurrentHealth;
                playerLagHp = playerLagHp > targetHp
                    ? Mathf.MoveTowards(playerLagHp, targetHp, Time.deltaTime * Mathf.Max(35f, Mathf.Abs(playerLagHp - targetHp) * 2.8f))
                    : targetHp;
            }

            if (activeBoss != null && !activeBoss.IsDead)
            {
                float targetHp = activeBoss.CurrentHealth;
                bossLagHp = bossLagHp > targetHp
                    ? Mathf.MoveTowards(bossLagHp, targetHp, Time.deltaTime * Mathf.Max(60f, Mathf.Abs(bossLagHp - targetHp) * 2.8f))
                    : targetHp;

                if (playerStats != null && (playerStats.isDead || Vector2.Distance(activeBoss.transform.position, playerStats.transform.position) > 35f))
                {
                    showBossBar = false;
                }
            }

            if (targetEnemyTimer > 0f)
            {
                targetEnemyTimer -= Time.deltaTime;
                if (targetEnemy != null)
                {
                    float targetHp = targetEnemy.CurrentHealth;
                    targetLagHp = targetLagHp > targetHp
                        ? Mathf.MoveTowards(targetLagHp, targetHp, Time.deltaTime * Mathf.Max(40f, Mathf.Abs(targetLagHp - targetHp) * 3f))
                        : targetHp;
                }
            }
            else
            {
                targetEnemy = null;
            }
        }

        // ==========================================
        // MOBILE TOUCH & MOUSE GAMEPAD INPUT
        // ==========================================
        private float GetControlScale()
        {
            return Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.72f, 1.35f);
        }

        private Rect GetLeftBtnRect(float s) => new Rect(20f * s, Screen.height - 102f * s, 82f * s, 82f * s);
        private Rect GetRightBtnRect(float s) => new Rect(116f * s, Screen.height - 102f * s, 82f * s, 82f * s);

        private Rect GetAttackBtnRect(float s) => new Rect(Screen.width - 118f * s, Screen.height - 114f * s, 96f * s, 96f * s);
        private Rect GetBlockBtnRect(float s) => new Rect(Screen.width - 210f * s, Screen.height - 96f * s, 76f * s, 76f * s);
        private Rect GetJumpBtnRect(float s) => new Rect(Screen.width - 196f * s, Screen.height - 188f * s, 76f * s, 76f * s);
        private Rect GetDashBtnRect(float s) => new Rect(Screen.width - 104f * s, Screen.height - 208f * s, 78f * s, 78f * s);
        private Rect GetInteractBtnRect(float s) => new Rect(Screen.width - 284f * s, Screen.height - 144f * s, 74f * s, 74f * s);

        private Rect GetTopTeamIconRect() => new Rect(Screen.width - 152f, 16f, 40f, 40f);
        private Rect GetTopShopIconRect() => new Rect(Screen.width - 104f, 16f, 40f, 40f);
        private Rect GetTopHelpIconRect() => new Rect(Screen.width - 56f, 16f, 40f, 40f);

        private void RefreshNearbyCompanionState()
        {
            nearbyCompanion = null;
            nearbyCompanionIsRevive = false;
            if (playerStats != null && TeamManager.Instance != null)
            {
                nearbyCompanion = TeamManager.Instance.GetNearestInteractableCompanion(playerStats.transform.position, 3.8f, out nearbyCompanionIsRevive);
            }
        }

        private void UpdateMobileControlsInput()
        {
            InputHelper.ClearUIHitRects();

            float s = GetControlScale();
            Rect rLeft = GetLeftBtnRect(s);
            Rect rRight = GetRightBtnRect(s);
            Rect rAttack = GetAttackBtnRect(s);
            Rect rBlock = GetBlockBtnRect(s);
            Rect rJump = GetJumpBtnRect(s);
            Rect rDash = GetDashBtnRect(s);
            Rect rInteract = GetInteractBtnRect(s);
            Rect rTopTeam = GetTopTeamIconRect();
            Rect rTopShop = GetTopShopIconRect();
            Rect rTopHelp = GetTopHelpIconRect();

            bool showContextInteract = isPromptVisible || nearbyCompanion != null;

            // Register HUD / button rects so mouse clicks on UI never trigger accidental sword swings
            InputHelper.RegisterUIHitRect(new Rect(14, 14, 260, 128));
            InputHelper.RegisterUIHitRect(rTopTeam);
            InputHelper.RegisterUIHitRect(rTopShop);
            InputHelper.RegisterUIHitRect(rTopHelp);
            if (showControls) InputHelper.RegisterUIHitRect(new Rect(Screen.width - 244, 62, 230, 198));

            bool controlsVisible = !isShopOpen && !isTeamMenuOpen && !isVictoryOpen && (playerStats == null || !playerStats.isDead);
            if (controlsVisible)
            {
                InputHelper.RegisterUIHitRect(rLeft);
                InputHelper.RegisterUIHitRect(rRight);
                InputHelper.RegisterUIHitRect(rAttack);
                InputHelper.RegisterUIHitRect(rBlock);
                InputHelper.RegisterUIHitRect(rJump);
                InputHelper.RegisterUIHitRect(rDash);
                if (showContextInteract) InputHelper.RegisterUIHitRect(rInteract);
            }

            if (!controlsVisible)
            {
                btnLeftPressed = btnRightPressed = btnJumpPressed = btnAttackPressed = btnBlockPressed = btnDashPressed = btnShopPressed = false;
                InputHelper.SetVirtualState(0f, false, true);
                return;
            }

            bool prevJump = btnJumpPressed;
            bool prevAttack = btnAttackPressed;
            bool prevDash = btnDashPressed;
            bool prevShop = btnShopPressed;

            btnLeftPressed = false;
            btnRightPressed = false;
            btnJumpPressed = false;
            btnAttackPressed = false;
            btnBlockPressed = false;
            btnDashPressed = false;
            btnShopPressed = false;

            bool anyPointerOnUI = false;

            // 1. Multi-touch support (Mobile / Tablet)
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    if (!t.press.isPressed) continue;
                    Vector2 pos = t.position.ReadValue();
                    Vector2 guiPos = new Vector2(pos.x, Screen.height - pos.y);
                    CheckControlHit(guiPos, rLeft, rRight, rAttack, rBlock, rJump, rDash, rInteract, showContextInteract, ref anyPointerOnUI);
                }
            }
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                Vector2 guiPos = new Vector2(t.position.x, Screen.height - t.position.y);
                CheckControlHit(guiPos, rLeft, rRight, rAttack, rBlock, rJump, rDash, rInteract, showContextInteract, ref anyPointerOnUI);
            }
#endif

            // 2. Mouse hold/click support (Testing in Unity Editor Game View)
            bool mouseHeld = false;
            Vector2 mousePos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                mousePos = mouse.position.ReadValue();
                mouseHeld = mouse.leftButton.isPressed;
            }
#else
            mousePos = Input.mousePosition;
            mouseHeld = Input.GetMouseButton(0);
#endif
            Vector2 mouseGuiPos = new Vector2(mousePos.x, Screen.height - mousePos.y);
            if (InputHelper.IsScreenPosOverUI(mousePos)) anyPointerOnUI = true;
            if (mouseHeld)
            {
                CheckControlHit(mouseGuiPos, rLeft, rRight, rAttack, rBlock, rJump, rDash, rInteract, showContextInteract, ref anyPointerOnUI);
            }

            if (btnJumpPressed && !prevJump) InputHelper.QueueVirtualJump();
            if (btnAttackPressed && !prevAttack) InputHelper.QueueVirtualAttack();
            if (btnDashPressed && !prevDash) InputHelper.QueueVirtualDash();
            if (btnShopPressed && !prevShop) InputHelper.QueueVirtualInteract();

            float vHoriz = 0f;
            if (btnLeftPressed) vHoriz -= 1f;
            if (btnRightPressed) vHoriz += 1f;
            InputHelper.SetVirtualState(vHoriz, btnBlockPressed, anyPointerOnUI);
        }

        private void CheckControlHit(
            Vector2 guiPos, Rect rLeft, Rect rRight, Rect rAttack, Rect rBlock, Rect rJump, Rect rDash, Rect rInteract, bool showContextInteract, ref bool onUI)
        {
            if (rLeft.Contains(guiPos)) { btnLeftPressed = true; onUI = true; }
            if (rRight.Contains(guiPos)) { btnRightPressed = true; onUI = true; }
            if (rAttack.Contains(guiPos)) { btnAttackPressed = true; onUI = true; }
            if (rBlock.Contains(guiPos)) { btnBlockPressed = true; onUI = true; }
            if (rJump.Contains(guiPos)) { btnJumpPressed = true; onUI = true; }
            if (rDash.Contains(guiPos)) { btnDashPressed = true; onUI = true; }
            if (showContextInteract && rInteract.Contains(guiPos)) { btnShopPressed = true; onUI = true; }
        }

        public void RegisterTargetEnemy(EnemyBase enemy)
        {
            if (enemy == null || enemy.IsDead || (activeBoss != null && enemy == activeBoss)) return;

            targetEnemy = enemy;
            targetEnemyTimer = 3.5f;
            if (targetLagHp <= 0.01f || Mathf.Abs(targetLagHp - enemy.CurrentHealth) > enemy.MaxHealth * 0.5f)
            {
                targetLagHp = enemy.CurrentHealth;
            }
        }

        public void ShowInteractPrompt(bool show, string text = "Buka Toko")
        {
            isPromptVisible = show;
            promptText = text;
        }

        public void ToggleShop() => ToggleShop(!isShopOpen);

        public void ToggleShop(bool open)
        {
            if (isVictoryOpen) open = false;
            isShopOpen = open;
            if (isShopOpen) isTeamMenuOpen = false;
            SyncModalPauseState();
        }

        public void ToggleTeamMenu() => ToggleTeamMenu(!isTeamMenuOpen);

        public void ToggleTeamMenu(bool open)
        {
            if (isVictoryOpen) open = false;
            isTeamMenuOpen = open;
            if (isTeamMenuOpen)
            {
                isShopOpen = false;
                if (TeamManager.Instance != null) TeamManager.Instance.RefreshRoster();
            }
            SyncModalPauseState();
        }

        private void SyncModalPauseState()
        {
            bool modalOpen = isShopOpen || isTeamMenuOpen;
            Time.timeScale = (modalOpen || isVictoryOpen) ? 0f : 1f;
            if (playerStats != null)
            {
                var controller = playerStats.GetComponent<PlayerController>();
                if (controller != null) controller.CanMove = !modalOpen && !isVictoryOpen;
            }
        }

        public void ShowVictoryScreen()
        {
            isVictoryOpen = true;
            isShopOpen = false;
            isTeamMenuOpen = false;
            showBossBar = false;
            Time.timeScale = 1f;
            if (playerStats != null)
            {
                var controller = playerStats.GetComponent<PlayerController>();
                if (controller != null) controller.CanMove = false;
                var rb = playerStats.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }

        private void RestartGame()
        {
            isVictoryOpen = false;
            isShopOpen = false;
            isTeamMenuOpen = false;
            Time.timeScale = 1f;
            FloatingTextManager.ClearAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void QuitGame()
        {
            isVictoryOpen = false;
            isShopOpen = false;
            isTeamMenuOpen = false;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RegisterBoss(EnemyBase boss)
        {
            activeBoss = boss;
            if (boss != null)
            {
                bossLagHp = boss.CurrentHealth;
                if (boss is DragonBossAI d && d.HasAwakened) showBossBar = true;
                else if (boss is ThunderDrakeBossAI t && t.HasAwakened) showBossBar = true;
                else if (boss is AbyssalOverlordBossAI a && a.HasAwakened) showBossBar = true;
            }
        }

        public void ShowBossBar(bool show) => showBossBar = show;

        public void UpdateBossBar(EnemyBase boss)
        {
            activeBoss = boss;
            showBossBar = boss != null && !boss.IsDead;
        }

        public void ShowAnnouncement(string title, string subtitle, float duration = 2.6f)
        {
            announcementTitle = title;
            announcementSub = subtitle;
            announcementTimer = Mathf.Min(duration, 3.5f);
        }

        private void OnGUI()
        {
            InitHDStyles();

            DrawPlayerHUD();
            DrawWaveBanner();
            DrawTopRightQuickButtons();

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

            if (!isShopOpen && !isTeamMenuOpen && !isVictoryOpen && (playerStats == null || !playerStats.isDead))
            {
                DrawMobileTouchControls();
            }

            if (isTeamMenuOpen && !isVictoryOpen)
            {
                DrawTeamProfileModal();
            }
            else if (isShopOpen && !isVictoryOpen)
            {
                DrawShopModal();
            }

            if (isVictoryOpen)
            {
                DrawVictoryScreen();
            }
            else if (playerStats != null && playerStats.isDead)
            {
                DrawGameOverScreen();
            }
        }

        // ==========================================
        // 1. COMPACT MOBILE HERO HUD (Top-Left)
        // ==========================================
        private void DrawPlayerHUD()
        {
            if (playerStats == null) return;

            float curHp = playerStats.CurrentHealth;
            float maxHp = Mathf.Max(playerStats.MaxHealth, 1f);
            float hpPct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(playerLagHp / maxHp);

            Rect panelRect = new Rect(14, 14, 248, 92);
            GUI.DrawTexture(panelRect, panelTex);

            if (hpPct <= 0.30f && !playerStats.isDead)
            {
                float pulse = Mathf.PingPong(Time.time * 4f, 1f);
                Color oldCol = GUI.color;
                GUI.color = new Color(1f, 0.2f, 0.2f, pulse * 0.65f);
                GUI.DrawTexture(panelRect, cardReadyTex);
                GUI.color = oldCol;
            }

            DrawShadowLabel(new Rect(24, 18, 155, 18), "🛡️ KSATRIA", boldCenterStyle, Color.white, Color.black);
            DrawShadowLabel(new Rect(180, 18, 72, 18), $"Lv.{playerStats.SkillLevel}", normalRightStyle, new Color(0.7f, 0.88f, 1f, 1f), Color.black);

            Rect slotRect = new Rect(24, 38, 228, 20);
            GUI.DrawTexture(slotRect, recessedBgTex);

            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4), lagBarTex);

            float fillW = Mathf.Max(0, (slotRect.width - 4) * hpPct);
            if (fillW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4), playerHpFillTex);

            DrawShadowLabel(slotRect, $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}", boldCenterStyle, Color.white, Color.black);

            // Compact bottom stats row: Gold | Atk | Crystals
            Rect goldRect = new Rect(24, 64, 86, 26);
            GUI.DrawTexture(goldRect, goldBadgeTex);
            if (GUI.Button(goldRect, $"💰 {playerStats.Gold}", goldStyle))
            {
                ToggleShop(!isShopOpen);
            }

            Rect atkRect = new Rect(114, 64, 58, 26);
            GUI.DrawTexture(atkRect, cardTex);
            DrawShadowLabel(atkRect, $"⚔️ {Mathf.RoundToInt(playerStats.AttackDamage)}", boldCenterStyle, Color.white, Color.black);

            int curCrystals = playerStats.Crystals;
            int reqCrystals = playerStats.RequiredCrystalsForStage2;
            bool allCrystals = curCrystals >= reqCrystals;
            Rect crysRect = new Rect(176, 64, 76, 26);
            GUI.DrawTexture(crysRect, allCrystals ? cardReadyTex : cardTex);
            DrawShadowLabel(crysRect, $"💎 {curCrystals}/{reqCrystals}", boldCenterStyle, allCrystals ? new Color(0.35f, 1f, 0.85f, 1f) : new Color(0.55f, 0.92f, 1f, 1f), Color.black);

            // Compact Squad Mini-Strip below Player HUD
            if (TeamManager.Instance != null)
            {
                var roster = TeamManager.Instance.Roster;
                if (roster.Count > 0)
                {
                    Rect stripRect = new Rect(14, 110, 248, 28);
                    int downed = TeamManager.Instance.GetDownedCount();
                    GUI.DrawTexture(stripRect, downed > 0 ? goldPanelTex : panelTex);

                    float slotW = (stripRect.width - 12f) / roster.Count;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var comp = roster[i];
                        if (comp == null) continue;
                        Rect cRect = new Rect(stripRect.x + 6 + i * slotW, stripRect.y + 4, slotW - 4, 20);
                        Color col;
                        string tag;
                        if (comp.IsWaitingRescue)
                        {
                            col = new Color(0.75f, 0.82f, 0.9f, 0.9f);
                            tag = $"🔒S{comp.RescueStage}";
                        }
                        else if (comp.IsDowned)
                        {
                            float pulse = Mathf.PingPong(Time.time * 4f, 1f);
                            col = Color.Lerp(Color.red, Color.yellow, pulse);
                            tag = $"💀{comp.DisplayName}";
                        }
                        else if (comp.IsBenched)
                        {
                            col = new Color(0.75f, 0.78f, 0.85f, 1f);
                            tag = $"⛺{comp.DisplayName}";
                        }
                        else
                        {
                            int hpPctComp = Mathf.RoundToInt(100f * comp.CurrentHealth / Mathf.Max(1f, comp.MaxHealth));
                            col = new Color(0.4f, 1f, 0.78f, 1f);
                            tag = $"✓{comp.DisplayName} {hpPctComp}%";
                        }

                        GUI.DrawTexture(cRect, comp.IsDowned ? goldBadgeTex : cardTex);
                        if (GUI.Button(cRect, GUIContent.none, GUIStyle.none))
                        {
                            selectedRosterIndex = i + 1;
                            ToggleTeamMenu(true);
                        }
                        DrawShadowLabel(cRect, tag, tinyLabelStyle, col, Color.black);
                    }
                }
            }
        }

        // ==========================================
        // 2. SLIM STAGE BANNER (Top-Center)
        // ==========================================
        private void DrawWaveBanner()
        {
            var wm = WaveManager.Instance;
            int stage = wm != null ? wm.CurrentStage : 1;
            string stageName = wm != null ? wm.CurrentStageName : "Hutan Emerald";
            string statusText = wm != null ? wm.GetStageStatusText() : "Eksplorasi";

            float w = Mathf.Min(360f, Screen.width - 540f);
            w = Mathf.Max(w, 260f);
            float h = 44f;
            float x = (Screen.width - w) / 2f;
            float y = 14f;

            bool inStage1Boss = stage == 1 && playerStats != null && playerStats.transform.position.x >= 325f && wm != null && !wm.IsBossDefeated;
            bool inStage2Boss = stage == 2 && activeBoss is ThunderDrakeBossAI && !activeBoss.IsDead && showBossBar;
            bool inStage3Boss = stage == 3 && activeBoss is AbyssalOverlordBossAI && !activeBoss.IsDead && showBossBar;

            Rect bannerRect = new Rect(x, y, w, h);
            GUI.DrawTexture(bannerRect, (inStage1Boss || inStage2Boss || inStage3Boss) ? goldPanelTex : panelTex);

            string title;
            Color titleCol;
            if (stage == 1)
            {
                title = inStage1Boss ? "🔥 STAGE 1/3 • SARANG NAGA" : $"📍 STAGE 1/3 • {stageName.ToUpper()}";
                titleCol = inStage1Boss ? new Color(1f, 0.78f, 0.25f, 1f) : Color.white;
            }
            else if (stage == 2)
            {
                title = inStage2Boss ? "⚡ STAGE 2/3 • THUNDER DRAKE" : $"🌙 STAGE 2/3 • {stageName.ToUpper()}";
                titleCol = new Color(0.55f, 0.94f, 1f, 1f);
            }
            else
            {
                title = inStage3Boss ? "🔥 STAGE 3/3 • RAJA OBSIDIAN" : $"🌋 STAGE 3/3 • {stageName.ToUpper()}";
                titleCol = new Color(1f, 0.6f, 0.88f, 1f);
            }

            DrawShadowLabel(new Rect(x, y + 3, w, 19), title, boldCenterStyle, titleCol, Color.black);
            DrawShadowLabel(new Rect(x, y + 21, w, 18), statusText, tinyLabelStyle, new Color(0.85f, 0.93f, 1f, 1f), Color.black);
        }

        // ==========================================
        // 3. TOP-RIGHT COMPACT ICON BUTTONS
        // ==========================================
        private void DrawTopRightQuickButtons()
        {
            int downed = TeamManager.Instance != null ? TeamManager.Instance.GetDownedCount() : 0;
            Rect rTeam = GetTopTeamIconRect();
            GUI.DrawTexture(rTeam, isTeamMenuOpen ? cardActiveTex : (downed > 0 ? goldPanelTex : cardReadyTex));
            if (GUI.Button(rTeam, "👥", buttonStyle))
            {
                ToggleTeamMenu(!isTeamMenuOpen);
            }
            DrawShadowLabel(new Rect(rTeam.x - 4, rTeam.y + 25, rTeam.width + 8, 14), "TIM", tinyLabelStyle, downed > 0 ? Color.yellow : Color.white, Color.black);

            Rect rShop = GetTopShopIconRect();
            GUI.DrawTexture(rShop, isShopOpen ? cardActiveTex : goldBadgeTex);
            GUI.DrawTexture(new Rect(rShop.x + 6, rShop.y + 6, rShop.width - 12, rShop.height - 12), iconShopTex);
            if (GUI.Button(rShop, GUIContent.none, GUIStyle.none))
            {
                ToggleShop(!isShopOpen);
            }

            Rect rHelp = GetTopHelpIconRect();
            GUI.DrawTexture(rHelp, showControls ? cardActiveTex : panelTex);
            if (GUI.Button(rHelp, showControls ? "✕" : "❔", buttonStyle))
            {
                showControls = !showControls;
            }

            if (showControls)
            {
                float w = 230f;
                float h = 198f;
                float x = Screen.width - w - 14f;
                float y = 62f;
                GUI.DrawTexture(new Rect(x, y, w, h), panelTex);
                DrawShadowLabel(new Rect(x, y + 6, w, 20), "Kontrol Keyboard / Sentuh", boldCenterStyle, Color.white, Color.black);
                DrawKeyRow(x + 12, y + 32, "[A / D / ◀▶]", "Gerak Kiri/Kanan");
                DrawKeyRow(x + 12, y + 54, "[Space / ⬆]", "Melompat");
                DrawKeyRow(x + 12, y + 76, "[J / ⚔️]", "Serang Kombo");
                DrawKeyRow(x + 12, y + 98, "[Shift / ⚡]", "Heavy Thrust");
                DrawKeyRow(x + 12, y + 120, "[K / 🛡️]", "Tangkis Perisai");
                DrawKeyRow(x + 12, y + 142, "[E / ✋]", "Toko / Tolong / Revive");
                DrawKeyRow(x + 12, y + 164, "[T / 👥]", "Menu Tim & Profil");
            }
        }

        private void DrawKeyRow(float x, float y, string key, string desc)
        {
            DrawShadowLabel(new Rect(x, y, 86, 18), key, keyBadgeStyle, new Color(1f, 0.85f, 0.3f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 88, y, 128, 18), desc, tinyLabelStyle, new Color(0.88f, 0.94f, 1f, 1f), Color.black);
        }

        // ==========================================
        // 4. TARGET & BOSS HEALTH BARS
        // ==========================================
        private void DrawTargetEnemyHUD()
        {
            if (targetEnemy == null || targetEnemy.IsDead) return;

            float alpha = Mathf.Clamp01(targetEnemyTimer / 0.5f);
            Color oldCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = 280;
            float h = 42;
            float x = (Screen.width - w) / 2f;
            float y = 62;

            GUI.DrawTexture(new Rect(x, y, w, h), panelTex);

            string stars = targetEnemy.Tier >= 3 ? "★ ELIT" : "";
            DrawShadowLabel(new Rect(x + 8, y + 2, w - 16, 16), $"{targetEnemy.EnemyName} {stars}", tinyLabelStyle, Color.white, Color.black);

            float curHp = targetEnemy.CurrentHealth;
            float maxHp = Mathf.Max(targetEnemy.MaxHealth, 1f);
            float pct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(targetLagHp / maxHp);

            Rect slotRect = new Rect(x + 12, y + 20, w - 24, 15);
            GUI.DrawTexture(slotRect, recessedBgTex);
            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4), lagBarTex);
            float fillW = Mathf.Max(0, (slotRect.width - 4) * pct);
            if (fillW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4), targetHpFillTex);
            DrawShadowLabel(slotRect, $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}", tinyLabelStyle, Color.white, Color.black);

            GUI.color = oldCol;
        }

        private void DrawBossHealthBar()
        {
            float w = Mathf.Min(500f, Screen.width - 280f);
            float h = 52;
            float x = (Screen.width - w) / 2f;
            float y = 62;

            GUI.DrawTexture(new Rect(x, y, w, h), goldPanelTex);

            bool isThunderDrake = activeBoss is ThunderDrakeBossAI;
            bool isOverlord = activeBoss is AbyssalOverlordBossAI;
            bool enraged = activeBoss is DragonBossAI dBoss ? dBoss.IsEnraged :
                (activeBoss is ThunderDrakeBossAI tBoss ? tBoss.IsEnraged :
                (activeBoss is AbyssalOverlordBossAI oBoss && oBoss.IsEnraged));

            string title = isOverlord
                ? (enraged ? "🔥 RAJA OBSIDIAN (ENRAGED!) 🔥" : "🔥 RAJA OBSIDIAN - FINAL BOSS STAGE 3 🔥")
                : (isThunderDrake
                    ? (enraged ? "⚡ THUNDER DRAKE (ENRAGED!) ⚡" : "⚡ THUNDER DRAKE - BOSS STAGE 2 ⚡")
                    : (enraged ? "🔥 DRAGON BOSS (ENRAGED!) 🔥" : "🐲 DRAGON BOSS NAGA - BOSS STAGE 1 🐲"));

            DrawShadowLabel(new Rect(x, y + 4, w, 18), title, boldCenterStyle, enraged ? new Color(1f, 0.55f, 0.3f, 1f) : new Color(1f, 0.88f, 0.35f, 1f), Color.black);

            float curHp = activeBoss.CurrentHealth;
            float maxHp = Mathf.Max(activeBoss.MaxHealth, 1f);
            float pct = Mathf.Clamp01(curHp / maxHp);
            float lagPct = Mathf.Clamp01(bossLagHp / maxHp);

            Rect slotRect = new Rect(x + 14, y + 24, w - 28, 20);
            GUI.DrawTexture(slotRect, recessedBgTex);
            float lagW = Mathf.Max(0, (slotRect.width - 4) * lagPct);
            if (lagW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, lagW, slotRect.height - 4), lagBarTex);
            float fillW = Mathf.Max(0, (slotRect.width - 4) * pct);
            if (fillW > 0) GUI.DrawTexture(new Rect(slotRect.x + 2, slotRect.y + 2, fillW, slotRect.height - 4), bossHpFillTex);
            DrawShadowLabel(slotRect, $"{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)} HP", boldCenterStyle, Color.white, Color.black);
        }

        // ==========================================
        // 5. SLIM ANNOUNCEMENT BANNER
        // ==========================================
        private void DrawAnnouncementBanner()
        {
            float alpha = Mathf.Clamp01(announcementTimer / 0.45f);
            Color oldCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = Mathf.Min(440f, Screen.width - 80f);
            float h = 60f;
            float x = (Screen.width - w) / 2f;
            float y = 118f;

            GUI.DrawTexture(new Rect(x, y, w, h), goldPanelTex);
            DrawShadowLabel(new Rect(x + 10, y + 6, w - 20, 24), announcementTitle, titleHeaderStyle, new Color(1f, 0.9f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 10, y + 32, w - 20, 20), announcementSub, tinyLabelStyle, Color.white, Color.black);

            GUI.color = oldCol;
        }

        // ==========================================
        // 6. MOBILE GAMEPAD BUTTONS (Bottom-Left & Bottom-Right)
        // ==========================================
        private void DrawMobileTouchControls()
        {
            float s = GetControlScale();

            // Left / Right D-Pad
            DrawMobileCircleButton(GetLeftBtnRect(s), btnLeftPressed ? circleBtnPressedTex : circleBtnNormalTex, iconLeftTex, "");
            DrawMobileCircleButton(GetRightBtnRect(s), btnRightPressed ? circleBtnPressedTex : circleBtnNormalTex, iconRightTex, "");

            // Attack (Primary large button)
            DrawMobileCircleButton(GetAttackBtnRect(s), btnAttackPressed ? circleBtnPressedTex : circleBtnAttackTex, iconSwordTex, "SERANG");

            // Jump
            DrawMobileCircleButton(GetJumpBtnRect(s), btnJumpPressed ? circleBtnPressedTex : circleBtnNormalTex, iconJumpTex, "LOMPAT");

            // Shield Guard
            bool blocking = btnBlockPressed || (playerStats != null && playerStats.isBlocking);
            DrawMobileCircleButton(GetBlockBtnRect(s), blocking ? circleBtnShieldActiveTex : circleBtnNormalTex, iconShieldTex, "TANGKIS");

            // Heavy Thrust Skill (with Cooldown wipe & timer)
            Rect rDash = GetDashBtnRect(s);
            float cdPct = playerCombat != null ? playerCombat.HeavyThrustCooldownPct : 0f;
            float cdSecs = playerCombat != null ? cdPct * playerCombat.GetHeavyThrustCooldownMax() : 0f;
            Texture2D dashBg = btnDashPressed ? circleBtnPressedTex : (cdPct <= 0.01f ? circleBtnSkillReadyTex : circleBtnNormalTex);
            DrawMobileCircleButton(rDash, dashBg, iconThrustTex, cdPct > 0.01f ? $"{cdSecs:F1}s" : "SKILL");
            if (cdPct > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(rDash, circleBtnPressedTex);
                GUI.color = prev;
                DrawShadowLabel(rDash, $"{cdSecs:F1}s", titleHeaderStyle, new Color(1f, 0.85f, 0.25f, 1f), Color.black);
            }

            // Contextual Interact Button: Revive Downed Ally > Rescue Trapped Ally > Shop/Checkpoint
            if (nearbyCompanion != null)
            {
                Rect rInteract = GetInteractBtnRect(s);
                string cap = nearbyCompanionIsRevive ? "REVIVE" : "TOLONG";
                Texture2D bg = btnShopPressed ? circleBtnPressedTex : (nearbyCompanionIsRevive ? circleBtnSkillReadyTex : circleBtnGoldTex);
                DrawMobileCircleButton(rInteract, bg, nearbyCompanionIsRevive ? iconThrustTex : iconShopTex, cap);
            }
            else if (isPromptVisible)
            {
                Rect rShop = GetInteractBtnRect(s);
                DrawMobileCircleButton(rShop, btnShopPressed ? circleBtnPressedTex : circleBtnGoldTex, iconShopTex, "TOKO");
            }
        }

        private void DrawMobileCircleButton(Rect rect, Texture2D bgTex, Texture2D iconTex, string caption)
        {
            GUI.DrawTexture(rect, bgTex);

            if (iconTex != null)
            {
                float pad = rect.width * 0.24f;
                Rect iconRect = new Rect(rect.x + pad, rect.y + pad * 0.8f, rect.width - pad * 2f, rect.height - pad * 2f);
                GUI.DrawTexture(iconRect, iconTex);
            }

            if (!string.IsNullOrEmpty(caption))
            {
                Rect lblRect = new Rect(rect.x - 4, rect.y + rect.height - 18f, rect.width + 8, 16f);
                DrawShadowLabel(lblRect, caption, tinyLabelStyle, new Color(0.95f, 0.98f, 1f, 0.95f), Color.black);
            }
        }

        // ==========================================
        // 7. SHOP MODAL & GAME OVER
        // ==========================================
        private void DrawShopModal()
        {
            var shop = ShopManager.Instance;
            if (shop == null || playerStats == null) return;

            float w = Mathf.Min(480f, Screen.width - 40f);
            float h = 390f;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUI.DrawTexture(new Rect(x, y, w, h), panelTex);

            GUI.DrawTexture(new Rect(x + 12, y + 12, w - 24, 54), goldPanelTex);
            DrawShadowLabel(new Rect(x, y + 16, w, 24), "🏰 TOKO & CHECKPOINT 🏰", titleHeaderStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 40, w, 20), $"💰 Gold: {playerStats.Gold}", goldStyle, new Color(1f, 0.92f, 0.4f, 1f), Color.black);

            float startY = y + 76;
            float rowH = 64;

            DrawShopRow(x, startY + 0 * rowH, w, "🧪 Pulihkan Darah (+50 HP)", "Sembuh instan saat bertarung", $"{shop.GetHealCost()} G", "Beli", () => shop.BuyHealPotion());
            DrawShopRow(x, startY + 1 * rowH, w, $"❤️ Max HP +25 [{GetLevelPips(shop.hpUpgradeLevel)}]", "Pertebal nyawa ksatria", $"{shop.GetMaxHpUpgradeCost()} G", "Upgrade", () => shop.BuyMaxHpUpgrade());
            DrawShopRow(x, startY + 2 * rowH, w, $"⚔️ Senjata +6 Dmg [{GetLevelPips(shop.damageUpgradeLevel)}]", "Perkuat tebasan pedang", $"{shop.GetDamageUpgradeCost()} G", "Upgrade", () => shop.BuyDamageUpgrade());
            DrawShopRow(x, startY + 3 * rowH, w, $"⚡ Heavy Thrust [{GetLevelPips(shop.skillUpgradeLevel)}]", "Perkuat skill tusukan", $"{shop.GetSkillUpgradeCost()} G", "Upgrade", () => shop.BuySkillUpgrade());

            if (GUI.Button(new Rect(x + (w - 160) / 2f, y + h - 44, 160, 32), "Tutup [E / ESC]", buttonStyle))
            {
                ToggleShop(false);
            }
        }

        private string GetLevelPips(int level, int max = 5)
        {
            string pips = "";
            for (int i = 1; i <= max; i++) pips += (i <= level) ? "●" : "○";
            return $"{pips} Lv.{level}";
        }

        private void DrawShopRow(float x, float y, float width, string title, string subtitle, string costText, string btnText, Action onBuy)
        {
            Rect rowRect = new Rect(x + 16, y, width - 32, 56);
            GUI.DrawTexture(rowRect, cardTex);

            DrawShadowLabel(new Rect(rowRect.x + 12, rowRect.y + 6, rowRect.width - 170, 20), title, boldCenterStyle, Color.white, Color.black);
            DrawShadowLabel(new Rect(rowRect.x + 12, rowRect.y + 28, rowRect.width - 170, 18), subtitle, tinyLabelStyle, new Color(0.75f, 0.85f, 0.95f, 1f), Color.black);
            DrawShadowLabel(new Rect(rowRect.x + rowRect.width - 168, rowRect.y + 16, 72, 24), costText, goldStyle, new Color(1f, 0.85f, 0.25f, 1f), Color.black);

            if (GUI.Button(new Rect(rowRect.x + rowRect.width - 92, rowRect.y + 12, 82, 32), btnText, buyButtonStyle))
            {
                onBuy?.Invoke();
            }
        }

        // ==========================================
        // 7B. TEAM PROFILE, STATS & WEAPON UPGRADE MENU
        // ==========================================
        private void DrawTeamProfileModal()
        {
            if (playerStats == null) return;

            var tm = TeamManager.Instance;
            var roster = tm != null ? tm.Roster : null;
            int totalEntries = 1 + (roster != null ? roster.Count : 0);
            selectedRosterIndex = Mathf.Clamp(selectedRosterIndex, 0, Mathf.Max(0, totalEntries - 1));

            float w = Mathf.Min(660f, Screen.width - 36f);
            float h = Mathf.Min(430f, Screen.height - 36f);
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUI.DrawTexture(new Rect(x, y, w, h), panelTex);

            // Header bar
            GUI.DrawTexture(new Rect(x + 12, y + 10, w - 24, 46), goldPanelTex);
            int rescuedCount = tm != null ? tm.GetRescuedCount() : 0;
            int rosterTotal = roster != null ? roster.Count : 0;
            DrawShadowLabel(new Rect(x + 18, y + 14, w - 180, 22), $"👥 PROFIL KARAKTER & TIM ({rescuedCount}/{rosterTotal} Rekan)", titleHeaderStyle, new Color(1f, 0.9f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + w - 190, y + 16, 165, 20), $"💰 Gold: {playerStats.Gold}", goldStyle, new Color(1f, 0.95f, 0.45f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 18, y + 34, w - 36, 16), "Klik karakter di kiri untuk lihat statistik terbaru, atur formasi & upgrade senjata!", tinyLabelStyle, new Color(0.88f, 0.95f, 1f, 1f), Color.black);

            // Left Column: Character Roster Cards
            float listX = x + 14f;
            float listY = y + 64f;
            float listW = 190f;
            float listH = h - 118f;
            GUI.DrawTexture(new Rect(listX, listY, listW, listH), recessedBgTex);

            DrawRosterSelectorCard(new Rect(listX + 6, listY + 6, listW - 12, 56), 0, "⭐ Ksatria Utama", "Hero Utama • Pedang", $"HP {Mathf.CeilToInt(playerStats.CurrentHealth)}/{Mathf.CeilToInt(playerStats.MaxHealth)}", cardActiveTex);

            if (roster != null)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    var c = roster[i];
                    if (c == null) continue;
                    Rect rCard = new Rect(listX + 6, listY + 6 + (i + 1) * 62, listW - 12, 56);
                    string roleIcon = c.Role == CompanionRole.Ranger ? "🏹" : (c.Role == CompanionRole.Vanguard ? "🛡️" : "🔮");
                    Texture2D bg = c.IsDowned ? goldPanelTex : (c.IsWaitingRescue ? cardTex : (c.IsBenched ? panelTex : cardReadyTex));
                    string sub = c.IsWaitingRescue ? $"Menunggu Stage {c.RescueStage}" : (c.IsDowned ? "Pingsan! Revive!" : (c.IsBenched ? "Camp (Istirahat)" : $"{c.RoleTitle} • Lv.{c.WeaponLevel}"));
                    DrawRosterSelectorCard(rCard, i + 1, $"{roleIcon} {c.DisplayName}", sub, c.GetWeaponName(), bg);
                }
            }

            // Right Column: Selected Hero Detailed Profile & Customization
            float detX = listX + listW + 12f;
            float detY = listY;
            float detW = w - (detX - x) - 14f;
            float detH = listH;
            GUI.DrawTexture(new Rect(detX, detY, detW, detH), cardTex);

            if (selectedRosterIndex == 0)
            {
                DrawMainHeroProfile(detX, detY, detW, detH);
            }
            else if (roster != null && (selectedRosterIndex - 1) < roster.Count)
            {
                DrawCompanionProfile(roster[selectedRosterIndex - 1], tm, detX, detY, detW, detH);
            }

            // Bottom Footer Actions
            float footY = y + h - 42f;
            if (tm != null && tm.GetRescuedCount() > 0)
            {
                Rect rSummon = new Rect(x + 14f, footY, 190f, 30f);
                GUI.DrawTexture(rSummon, cardActiveTex);
                if (GUI.Button(rSummon, "⚡ Kumpulkan Rekan", buyButtonStyle))
                {
                    tm.SummonAllActiveToPlayer();
                }
            }

            if (GUI.Button(new Rect(x + w - 174f, footY, 160f, 30f), "Tutup [T / ESC]", buttonStyle))
            {
                ToggleTeamMenu(false);
            }
        }

        private void DrawRosterSelectorCard(Rect r, int idx, string name, string line2, string line3, Texture2D baseBg)
        {
            bool selected = selectedRosterIndex == idx;
            GUI.DrawTexture(r, selected ? cardActiveTex : baseBg);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                selectedRosterIndex = idx;
            }
            DrawShadowLabel(new Rect(r.x + 8, r.y + 4, r.width - 16, 18), name, boldCenterStyle, selected ? new Color(1f, 0.92f, 0.4f, 1f) : Color.white, Color.black);
            DrawShadowLabel(new Rect(r.x + 8, r.y + 22, r.width - 16, 16), line2, tinyLabelStyle, new Color(0.8f, 0.92f, 1f, 1f), Color.black);
            DrawShadowLabel(new Rect(r.x + 8, r.y + 37, r.width - 16, 15), line3, tinyLabelStyle, new Color(0.65f, 1f, 0.8f, 1f), Color.black);
        }

        private void DrawMainHeroProfile(float x, float y, float w, float h)
        {
            var shop = ShopManager.Instance;
            Sprite heroSprite = playerStats != null ? playerStats.GetComponent<SpriteRenderer>()?.sprite : null;

            Rect portBox = new Rect(x + 14, y + 12, 68, 68);
            GUI.DrawTexture(portBox, recessedBgTex);
            DrawSpritePortrait(portBox, heroSprite);

            DrawShadowLabel(new Rect(x + 92, y + 12, w - 104, 24), "🛡️ KSATRIA UTAMA (KAMU)", titleHeaderStyle, new Color(1f, 0.9f, 0.35f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 92, y + 36, w - 104, 18), $"Pedang & Perisai Pelindung  •  Skill Thrust Lv.{playerStats.SkillLevel}", tinyLabelStyle, new Color(0.8f, 0.94f, 1f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 92, y + 54, w - 104, 18), $"Status: Aktif (Stage {WaveManager.Instance?.CurrentStage ?? 1}/3)  •  Kristal: {playerStats.Crystals}/{playerStats.RequiredCrystalsForStage2}", tinyLabelStyle, new Color(0.55f, 1f, 0.85f, 1f), Color.black);

            float sy = y + 90f;
            float bw = (w - 36f) / 2f;
            DrawStatBadge(new Rect(x + 12, sy, bw, 32), $"❤️ HP: {Mathf.CeilToInt(playerStats.CurrentHealth)} / {Mathf.CeilToInt(playerStats.MaxHealth)}");
            DrawStatBadge(new Rect(x + 24 + bw, sy, bw, 32), $"⚔️ Attack Dmg: {Mathf.RoundToInt(playerStats.AttackDamage)}");
            DrawStatBadge(new Rect(x + 12, sy + 38, bw, 32), $"🛡️ Block Shield: {Mathf.RoundToInt(playerStats.blockDamageReduction * 100)}%");
            DrawStatBadge(new Rect(x + 24 + bw, sy + 38, bw, 32), $"⚡ Skill Lv.{playerStats.SkillLevel} (Heavy Thrust)");

            if (shop != null)
            {
                float uy = sy + 82f;
                DrawShadowLabel(new Rect(x + 12, uy, w - 24, 18), "⚒️ Upgrade Langsung Hero Utama:", boldCenterStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
                DrawCompactUpgradeRow(x + 12, uy + 22, w - 24, $"⚔️ Pedang (+6 Dmg) [Lv.{shop.damageUpgradeLevel}]", $"{shop.GetDamageUpgradeCost()} G", () => shop.BuyDamageUpgrade());
                DrawCompactUpgradeRow(x + 12, uy + 62, w - 24, $"❤️ Max HP (+25 HP) [Lv.{shop.hpUpgradeLevel}]", $"{shop.GetMaxHpUpgradeCost()} G", () => shop.BuyMaxHpUpgrade());
                DrawCompactUpgradeRow(x + 12, uy + 102, w - 24, $"🧪 Pulihkan Darah (+50 HP)", $"{shop.GetHealCost()} G", () => shop.BuyHealPotion());
            }
        }

        private void DrawCompanionProfile(CompanionAI comp, TeamManager tm, float x, float y, float w, float h)
        {
            if (comp == null) return;

            Rect portBox = new Rect(x + 14, y + 12, 68, 68);
            GUI.DrawTexture(portBox, recessedBgTex);
            DrawSpritePortrait(portBox, comp.GetPortraitSprite());

            string titleColTag = comp.DisplayName.ToUpper();
            DrawShadowLabel(new Rect(x + 92, y + 12, w - 104, 24), $"{titleColTag} — {comp.RoleTitle}", titleHeaderStyle, new Color(0.55f, 0.98f, 1f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 92, y + 36, w - 104, 18), $"Senjata: {comp.GetWeaponName()} (Lv.{comp.WeaponLevel}/{CompanionAI.MaxWeaponLevel})", tinyLabelStyle, new Color(1f, 0.88f, 0.45f, 1f), Color.black);
            DrawShadowLabel(new Rect(x + 92, y + 54, w - 104, 18), $"Status: {comp.GetStatusLabel()}", tinyLabelStyle, comp.IsDowned ? new Color(1f, 0.4f, 0.4f, 1f) : new Color(0.55f, 1f, 0.8f, 1f), Color.black);

            float sy = y + 90f;
            float bw = (w - 36f) / 2f;
            DrawStatBadge(new Rect(x + 12, sy, bw, 30), $"❤️ HP: {Mathf.CeilToInt(comp.CurrentHealth)} / {Mathf.CeilToInt(comp.MaxHealth)}");
            DrawStatBadge(new Rect(x + 24 + bw, sy, bw, 30), $"⚔️ Dmg: {Mathf.RoundToInt(comp.AttackDamage)} (Crit {Mathf.RoundToInt(comp.CritChance * 100)}%)");
            DrawStatBadge(new Rect(x + 12, sy + 35, bw, 30), $"🛡️ Armor: {Mathf.RoundToInt(comp.Defense)}  |  Jarak: {comp.AttackRange:F1}m");
            DrawStatBadge(new Rect(x + 24 + bw, sy + 35, bw, 30), $"💀 Kill: {comp.KillCount}  |  💚 Revive: {comp.ReviveCount}x");

            if (!comp.IsRescued)
            {
                Rect lockBox = new Rect(x + 12, sy + 78, w - 24, 108);
                GUI.DrawTexture(lockBox, goldPanelTex);
                DrawShadowLabel(new Rect(lockBox.x + 12, lockBox.y + 12, lockBox.width - 24, 24), "🔒 REKAN BELUM DISELAMATKAN", titleHeaderStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
                DrawShadowLabel(new Rect(lockBox.x + 12, lockBox.y + 42, lockBox.width - 24, 22), $"📍 Lokasi: {comp.RescueLocationHint}", boldCenterStyle, Color.white, Color.black);
                DrawShadowLabel(new Rect(lockBox.x + 12, lockBox.y + 68, lockBox.width - 24, 22), "Dekati rekan di hutan lalu tekan [E] / Tombol TOLONG untuk merekrutnya!", tinyLabelStyle, new Color(0.65f, 1f, 0.85f, 1f), Color.black);
                return;
            }

            // Weapon Upgrade Row
            float uy = sy + 75f;
            int upCost = comp.GetUpgradeCost();
            string upCostTxt = upCost > 0 ? $"{upCost} G" : "MAX";
            DrawCompactUpgradeRow(x + 12, uy, w - 24,
                $"⚒️ Upgrade Senjata ({comp.GetWeaponName()} Lv.{comp.WeaponLevel})",
                upCostTxt,
                () => { if (tm != null) tm.TryUpgradeWeapon(comp); },
                upCost > 0);

            // Behavior Mode Selector ("Atur sesuka kita")
            float my = uy + 44f;
            DrawShadowLabel(new Rect(x + 12, my, w - 24, 18), $"🎮 Atur Gaya Bertarung (Saat ini: {comp.GetOrderModeLabel()}):", boldCenterStyle, new Color(0.85f, 0.94f, 1f, 1f), Color.black);
            float modeBtnW = (w - 36f) / 3f;
            DrawModePill(new Rect(x + 12, my + 20, modeBtnW, 28), "⚔️ Serbu", comp.OrderMode == CompanionOrderMode.Aggressive, () => comp.SetOrderMode(CompanionOrderMode.Aggressive));
            DrawModePill(new Rect(x + 18 + modeBtnW, my + 20, modeBtnW, 28), "🛡️ Jaga", comp.OrderMode == CompanionOrderMode.Guard, () => comp.SetOrderMode(CompanionOrderMode.Guard));
            DrawModePill(new Rect(x + 24 + modeBtnW * 2, my + 20, modeBtnW, 28), "📍 Tahan", comp.OrderMode == CompanionOrderMode.Hold, () => comp.SetOrderMode(CompanionOrderMode.Hold));

            // Deploy / Bench + Revive Row
            float ay = my + 56f;
            if (comp.IsDowned)
            {
                Rect rRev = new Rect(x + 12, ay, w - 24, 34);
                GUI.DrawTexture(rRev, cardReadyTex);
                if (GUI.Button(rRev, $"💚 Revive Jarak Jauh ({comp.DisplayName}) — 40 G  [Atau Dekati Gratis]", buyButtonStyle))
                {
                    if (tm != null) tm.TryRemoteRevive(comp, 40);
                }
            }
            else
            {
                bool isBenched = comp.IsBenched;
                Rect rToggle = new Rect(x + 12, ay, (w - 30f) / 2f, 32);
                GUI.DrawTexture(rToggle, isBenched ? cardReadyTex : cardTex);
                if (GUI.Button(rToggle, isBenched ? "✅ Turunkan ke Arena" : "⛺ Istirahatkan (Camp)", buyButtonStyle))
                {
                    comp.SetBenched(!isBenched);
                }

                Rect rHealPos = new Rect(x + 18 + (w - 30f) / 2f, ay, (w - 30f) / 2f, 32);
                GUI.DrawTexture(rHealPos, cardActiveTex);
                if (GUI.Button(rHealPos, "⚡ Panggil ke Sampingmu", buttonStyle))
                {
                    if (comp.IsBenched) comp.SetBenched(false);
                    comp.TeleportNearPlayer();
                }
            }
        }

        private void DrawStatBadge(Rect r, string text)
        {
            GUI.DrawTexture(r, recessedBgTex);
            DrawShadowLabel(r, text, tinyLabelStyle, Color.white, Color.black);
        }

        private void DrawCompactUpgradeRow(float x, float y, float w, string label, string costTxt, Action onClick, bool enabled = true)
        {
            Rect r = new Rect(x, y, w, 36);
            GUI.DrawTexture(r, panelTex);
            DrawShadowLabel(new Rect(r.x + 10, r.y + 8, r.width - 170, 20), label, tinyLabelStyle, Color.white, Color.black);
            DrawShadowLabel(new Rect(r.x + r.width - 160, r.y + 8, 65, 20), costTxt, goldStyle, new Color(1f, 0.88f, 0.35f, 1f), Color.black);
            GUI.enabled = enabled;
            if (GUI.Button(new Rect(r.x + r.width - 90, r.y + 5, 82, 26), enabled ? "Upgrade" : "Max", buyButtonStyle))
            {
                onClick?.Invoke();
            }
            GUI.enabled = true;
        }

        private void DrawModePill(Rect r, string label, bool active, Action onSelect)
        {
            GUI.DrawTexture(r, active ? cardReadyTex : panelTex);
            if (GUI.Button(r, label, buttonStyle))
            {
                onSelect?.Invoke();
            }
        }

        private void DrawSpritePortrait(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null)
            {
                DrawShadowLabel(box, "🦸", titleHeaderStyle, Color.white, Color.black);
                return;
            }
            Texture2D tex = sp.texture;
            Rect tr = sp.textureRect;
            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            float aspect = tr.width / Mathf.Max(1f, tr.height);
            float drawW = box.width - 8f;
            float drawH = drawW / Mathf.Max(0.25f, aspect);
            if (drawH > box.height - 8f)
            {
                drawH = box.height - 8f;
                drawW = drawH * aspect;
            }
            Rect drawRect = new Rect(box.x + (box.width - drawW) * 0.5f, box.y + (box.height - drawH) * 0.5f, drawW, drawH);
            GUI.DrawTextureWithTexCoords(drawRect, tex, uv);
        }

        private void DrawGameOverScreen()
        {
            float w = 400;
            float h = 210;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUI.DrawTexture(new Rect(x, y, w, h), panelTex);
            DrawShadowLabel(new Rect(x, y + 24, w, 34), "☠️ KAMU GUGUR ☠️", titleHeaderStyle, new Color(1f, 0.28f, 0.28f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 66, w, 24), "Bangkit di Checkpoint terdekat dan lanjut bertarung!", normalStyle, new Color(0.9f, 0.95f, 1f, 1f), Color.black);

            if (GUI.Button(new Rect(x + (w - 220) / 2f, y + 126, 220, 44), "🔄 Bangkit di Checkpoint", buyButtonStyle))
            {
                if (playerStats != null) playerStats.Respawn();
                if (TeamManager.Instance != null) TeamManager.Instance.SummonAllActiveToPlayer();
            }
        }

        private void DrawVictoryScreen()
        {
            float w = Mathf.Min(470f, Screen.width - 40f);
            float h = 285f;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUI.DrawTexture(new Rect(x, y, w, h), panelTex);
            GUI.DrawTexture(new Rect(x + 14, y + 14, w - 28, 60), goldPanelTex);

            DrawShadowLabel(new Rect(x, y + 18, w, 30), "🎉 YEY! KAMU MENANG! 🎉", titleHeaderStyle, new Color(1f, 0.90f, 0.30f, 1f), Color.black);
            DrawShadowLabel(new Rect(x, y + 46, w, 22), "Stage 1, Stage 2 & Stage 3 Berhasil Ditaklukkan!", boldCenterStyle, Color.white, Color.black);

            int rescued = TeamManager.Instance != null ? TeamManager.Instance.GetRescuedCount() : 0;
            int totalTeam = TeamManager.Instance != null ? TeamManager.Instance.Roster.Count : 3;
            string summary = playerStats != null
                ? $"💰 Gold: {playerStats.Gold}  |  ⚔️ Lv.{playerStats.SkillLevel}  |  👥 Tim: {rescued}/{totalTeam}"
                : "Semua Boss telah dikalahkan!";
            Rect statCard = new Rect(x + 24, y + 92, w - 48, 44);
            GUI.DrawTexture(statCard, cardReadyTex);
            DrawShadowLabel(statCard, summary, boldCenterStyle, new Color(0.55f, 1f, 0.85f, 1f), Color.black);

            DrawShadowLabel(new Rect(x + 20, y + 146, w - 40, 26), "Mau main lagi dari awal atau tutup game?", normalStyle, new Color(0.88f, 0.94f, 1f, 1f), Color.black);

            float btnW = 165f;
            float btnH = 46f;
            float gap = 20f;
            float startBtnX = x + (w - (btnW * 2f + gap)) / 2f;
            float btnY = y + 194f;

            Rect rReplay = new Rect(startBtnX, btnY, btnW, btnH);
            GUI.DrawTexture(rReplay, cardReadyTex);
            if (GUI.Button(rReplay, "🔄 Main Lagi", buyButtonStyle))
            {
                RestartGame();
            }

            Rect rQuit = new Rect(startBtnX + btnW + gap, btnY, btnW, btnH);
            GUI.DrawTexture(rQuit, cardTex);
            if (GUI.Button(rQuit, "🚪 Tutup Game", buttonStyle))
            {
                QuitGame();
            }
        }

        // ==========================================
        // PROCEDURAL UI & PIXEL-ART ICON TEXTURES
        // ==========================================
        private void CreateHDTextures()
        {
            panelTex = MakeRoundedGlassTex(32, 32, 6f, new Color(0.05f, 0.08f, 0.13f, 0.88f), new Color(0.24f, 0.38f, 0.54f, 0.82f), new Color(0.45f, 0.65f, 0.9f, 0.4f));
            goldPanelTex = MakeRoundedGlassTex(32, 32, 6f, new Color(0.11f, 0.08f, 0.04f, 0.92f), new Color(0.95f, 0.68f, 0.15f, 0.92f), new Color(1f, 0.88f, 0.45f, 0.45f));
            cardTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.08f, 0.12f, 0.18f, 0.88f), new Color(0.28f, 0.40f, 0.58f, 0.72f), new Color(0.45f, 0.65f, 0.9f, 0.28f));
            cardReadyTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.05f, 0.16f, 0.11f, 0.90f), new Color(0.1f, 0.85f, 0.45f, 0.92f), new Color(0.4f, 1f, 0.7f, 0.45f));
            cardActiveTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.06f, 0.14f, 0.24f, 0.90f), new Color(0.2f, 0.75f, 1f, 0.92f), new Color(0.5f, 0.9f, 1f, 0.45f));
            goldBadgeTex = MakeRoundedGlassTex(32, 32, 5f, new Color(0.22f, 0.16f, 0.04f, 0.92f), new Color(0.98f, 0.78f, 0.18f, 0.92f), new Color(1f, 0.92f, 0.55f, 0.5f));

            recessedBgTex = MakeRecessedBarBgTex(32, 16, new Color(0.04f, 0.05f, 0.08f, 0.96f), new Color(0.18f, 0.24f, 0.34f, 0.9f));
            playerHpFillTex = MakeGradientBarTex(32, 16, new Color(0.98f, 0.22f, 0.24f, 1f), new Color(0.82f, 0.10f, 0.12f, 1f), new Color(1f, 0.55f, 0.55f, 1f));
            bossHpFillTex = MakeGradientBarTex(32, 16, new Color(1f, 0.45f, 0.08f, 1f), new Color(0.92f, 0.12f, 0.16f, 1f), new Color(1f, 0.8f, 0.4f, 1f));
            targetHpFillTex = MakeGradientBarTex(32, 16, new Color(0.95f, 0.2f, 0.35f, 1f), new Color(0.8f, 0.1f, 0.2f, 1f), new Color(1f, 0.6f, 0.7f, 1f));
            lagBarTex = MakeGradientBarTex(32, 16, new Color(1f, 0.78f, 0.18f, 1f), new Color(0.92f, 0.65f, 0.10f, 1f), new Color(1f, 0.92f, 0.5f, 1f));
            cooldownOverlayTex = MakeSolidTex(new Color(0f, 0f, 0f, 0.65f));
        }

        private void CreateMobileControlAssets()
        {
            circleBtnNormalTex = MakeCircleGlassTex(64, new Color(0.08f, 0.12f, 0.20f, 0.62f), new Color(0.45f, 0.65f, 0.88f, 0.72f));
            circleBtnPressedTex = MakeCircleGlassTex(64, new Color(0.18f, 0.30f, 0.48f, 0.82f), new Color(0.75f, 0.92f, 1f, 0.95f));
            circleBtnAttackTex = MakeCircleGlassTex(64, new Color(0.32f, 0.08f, 0.10f, 0.75f), new Color(1f, 0.45f, 0.25f, 0.92f));
            circleBtnSkillReadyTex = MakeCircleGlassTex(64, new Color(0.06f, 0.22f, 0.15f, 0.75f), new Color(0.25f, 0.95f, 0.55f, 0.92f));
            circleBtnShieldActiveTex = MakeCircleGlassTex(64, new Color(0.08f, 0.24f, 0.38f, 0.85f), new Color(0.35f, 0.92f, 1f, 0.98f));
            circleBtnGoldTex = MakeCircleGlassTex(64, new Color(0.28f, 0.20f, 0.05f, 0.85f), new Color(1f, 0.82f, 0.25f, 0.98f));

            iconLeftTex = MakeArrowIconTex(false, false);
            iconRightTex = MakeArrowIconTex(true, false);
            iconJumpTex = MakeArrowIconTex(false, true);
            iconSwordTex = MakeSwordIconTex();
            iconShieldTex = MakeShieldIconTex();
            iconThrustTex = MakeBoltIconTex();
            iconShopTex = MakeBagIconTex();
        }

        private Texture2D MakeCircleGlassTex(int size, Color fill, Color border)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.46f;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (d >= r - 2.6f)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        float gloss = Mathf.Clamp01((y - center.y) / r) * 0.18f;
                        tex.SetPixel(x, y, Color.Lerp(fill, Color.white, gloss));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeArrowIconTex(bool right, bool up)
        {
            int s = 24;
            Texture2D tex = NewBlankIcon(s);
            Color fg = Color.white;
            for (int y = 5; y < 19; y++)
            {
                for (int x = 5; x < 19; x++)
                {
                    if (up)
                    {
                        int dy = 18 - y;
                        if (Mathf.Abs(x - 12) <= dy * 0.6f && y >= 9) tex.SetPixel(x, y, fg);
                        else if (Mathf.Abs(x - 12) <= 2 && y < 10 && y >= 5) tex.SetPixel(x, y, fg);
                    }
                    else
                    {
                        int dx = right ? (18 - x) : (x - 5);
                        if (Mathf.Abs(y - 12) <= dx * 0.7f && ((right && x >= 9) || (!right && x <= 14))) tex.SetPixel(x, y, fg);
                        else if (Mathf.Abs(y - 12) <= 2 && ((right && x < 10 && x >= 5) || (!right && x > 13 && x <= 18))) tex.SetPixel(x, y, fg);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeSwordIconTex()
        {
            int s = 24;
            Texture2D tex = NewBlankIcon(s);
            Color blade = new Color(0.95f, 0.98f, 1f, 1f);
            Color guard = new Color(1f, 0.82f, 0.25f, 1f);
            for (int i = 7; i <= 19; i++)
            {
                tex.SetPixel(i, i, blade);
                if (i + 1 < s) tex.SetPixel(i + 1, i, blade);
                if (i - 1 >= 0) tex.SetPixel(i, i - 1, blade);
            }
            for (int g = -3; g <= 3; g++)
            {
                tex.SetPixel(8 + g, 8 - g, guard);
            }
            for (int h = 4; h <= 7; h++)
            {
                tex.SetPixel(h, h, guard);
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeShieldIconTex()
        {
            int s = 24;
            Texture2D tex = NewBlankIcon(s);
            Color rim = new Color(0.45f, 0.95f, 1f, 1f);
            Color inner = new Color(0.85f, 0.96f, 1f, 1f);
            for (int y = 4; y <= 19; y++)
            {
                float halfW = y > 11 ? 7f : Mathf.Lerp(1f, 7f, (y - 4f) / 7f);
                for (int x = 4; x <= 19; x++)
                {
                    float dx = Mathf.Abs(x - 11.5f);
                    if (dx <= halfW)
                    {
                        bool isEdge = y == 19 || dx >= halfW - 1.4f;
                        tex.SetPixel(x, y, isEdge ? rim : inner);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeBoltIconTex()
        {
            int s = 24;
            Texture2D tex = NewBlankIcon(s);
            Color bolt = new Color(0.4f, 1f, 0.72f, 1f);
            for (int y = 4; y <= 20; y++)
            {
                int cx = y >= 12 ? (14 - (y - 12) / 2) : (10 + (12 - y) / 2);
                int w = y == 12 ? 4 : 2;
                for (int x = cx - w; x <= cx + w; x++)
                {
                    if (x >= 3 && x < s - 3) tex.SetPixel(x, y, bolt);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeBagIconTex()
        {
            int s = 24;
            Texture2D tex = NewBlankIcon(s);
            Color gold = new Color(1f, 0.85f, 0.25f, 1f);
            Color tie = new Color(0.95f, 0.45f, 0.15f, 1f);
            for (int y = 5; y <= 14; y++)
            {
                for (int x = 6; x <= 17; x++) tex.SetPixel(x, y, gold);
            }
            for (int x = 8; x <= 15; x++) tex.SetPixel(x, 15, tie);
            for (int y = 16; y <= 18; y++)
            {
                for (int x = 8; x <= 15; x++) tex.SetPixel(x, y, gold);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D NewBlankIcon(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] clear = new Color[size * size];
            tex.SetPixels(clear);
            return tex;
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
                    tex.SetPixel(x, y, isBorder ? borderCol : (y >= h - 2 ? Color.Lerp(bgFill, Color.black, 0.6f) : bgFill));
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
                    if (y >= h - 3) baseCol = Color.Lerp(baseCol, glossCol, 0.55f);
                    else if (y == 0) baseCol = Color.Lerp(baseCol, Color.black, 0.4f);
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
                    if (isBorder) tex.SetPixel(x, y, borderCol);
                    else
                    {
                        Color c = Color.Lerp(bgFill, bgFill * 1.15f, normY);
                        if (y >= h - 4) c = Color.Lerp(c, highlightCol, 0.45f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private void InitHDStyles()
        {
            if (titleHeaderStyle != null) return;

            titleHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            boldCenterStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            normalStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            normalRightStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            goldStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
            buyButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
            keyBadgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            tinyLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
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
