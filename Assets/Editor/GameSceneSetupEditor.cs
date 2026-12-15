using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DaniGame.Animation;
using DaniGame.Player;
using DaniGame.Enemies;
using DaniGame.Wave;
using DaniGame.Shop;
using DaniGame.UI;
using DaniGame.Core;

namespace DaniGame.EditorTools
{
    [InitializeOnLoad]
    public static class GameSceneSetupEditor
    {
        static GameSceneSetupEditor()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SetupScene(false);
                }
            };
        }

        [MenuItem("Tools/Setup Dani Game Arena")]
        public static void SetupSceneFromMenu()
        {
            SetupScene(true);
        }

        public static void SetupScene(bool showDialog)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) return;

            Debug.Log($"[GameSetup] Configuring Dani Game Arena in scene: {scene.name}...");

            SetupManagers();
            SetupGround();
            SetupPlayer();
            SetupEnemies();
            SetupShops();
            SetupCamera();
            Stage2BuilderEditor.EnsureStage2Built(forceRebuild: false, showDialog: false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GameSetup] Scene setup successfully verified and saved!");

            if (showDialog)
            {
                EditorUtility.DisplayDialog("Dani Game Arena", "Setup Arena Berhasil!\n\n- Ground Collider diselaraskan di atas rumput (Skeleton & Player tidak tenggelam!)\n- Toko Checkpoint Rumah Aktif ([E] / Klik mouse untuk belanja)\n- Kamera POV dimundurkan (Orthographic Size 7.0 & Zoom Scroll)\n- Animasi & Combat Lengkap\n\nTekan tombol Play untuk mulai bertarung!", "Gas!");
            }
        }

        private static void SetupManagers()
        {
            var gm = GameObject.Find("GameManager");
            if (gm == null) gm = new GameObject("GameManager");

            EnsureComponent<GameUIManager>(gm);
            EnsureComponent<WaveManager>(gm);
            EnsureComponent<ShopManager>(gm);
            EnsureComponent<FloatingTextManager>(gm);
            EnsureComponent<TeamManager>(gm);
        }

        private static void SetupGround()
        {
            var ground = GameObject.Find("10_ground_center_1_32x32_0");
            if (ground == null) ground = GameObject.Find("tile_014_0");

            if (ground != null)
            {
                var col = EnsureComponent<BoxCollider2D>(ground);
                // Top edge of collider (-5.18 + 0.03 + 2.0 = -3.15) matches the grass surface perfectly
                col.size = new Vector2(395f, 4.0f);
                col.offset = new Vector2(0.08f, 0.03f);
            }
        }

        private static void SetupPlayer()
        {
            var player = GameObject.Find("player");
            if (player == null) return;

            var rb = EnsureComponent<Rigidbody2D>(player);
            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Auto-fit BoxCollider2D to match Knight pixel art feet
            var col = EnsureComponent<BoxCollider2D>(player);
            col.size = new Vector2(0.9f, 2.1f);
            col.offset = new Vector2(0f, -0.1f);

            var anim = EnsureComponent<FrameAnimation2D>(player);
            LoadKnightAnimations(anim);

            EnsureComponent<PlayerStats>(player);
            EnsureComponent<PlayerController>(player);
            EnsureComponent<PlayerCombat>(player);
        }

        private static void LoadKnightAnimations(FrameAnimation2D anim)
        {
            string basePath = "Assets/Sprites/FREE_Knight 2D Pixel Art v1.2/FREE_Knight 2D Pixel Art v1.2/Sprites";

            AddSlicedClip(anim, "idle", $"{basePath}/IDLE.png", 10f, true);
            AddSlicedClip(anim, "walk", $"{basePath}/WALK.png", 10f, true);
            AddSlicedClip(anim, "run", $"{basePath}/RUN.png", 12f, true);
            AddSlicedClip(anim, "attack1", $"{basePath}/ATTACK 1.png", 14f, false);
            AddSlicedClip(anim, "attack2", $"{basePath}/ATTACK 2.png", 14f, false);
            AddSlicedClip(anim, "attack3", $"{basePath}/ATTACK 3.png", 14f, false);
            AddSlicedClip(anim, "block", $"{basePath}/BLOCK.png", 8f, true);
            AddSlicedClip(anim, "hurt", $"{basePath}/HURT.png", 12f, false);
            AddSlicedClip(anim, "death", $"{basePath}/DEATH.png", 10f, false);
            AddSlicedClip(anim, "jump_start", $"{basePath}/JUMP-START.png", 10f, false);
            AddSlicedClip(anim, "jump_fall", $"{basePath}/JUMP-FALL.png", 10f, true);

            anim.RebuildDictionary();
        }

        private static void SetupEnemies()
        {
            // Enemy 1: White Skeleton
            var e1 = GameObject.Find("enemy");
            if (e1 != null)
            {
                var rb = EnsureComponent<Rigidbody2D>(e1);
                rb.gravityScale = 3.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                var col = EnsureComponent<BoxCollider2D>(e1);
                col.size = new Vector2(0.85f, 2.7f);
                col.offset = new Vector2(0f, -0.1f);

                var anim = EnsureComponent<FrameAnimation2D>(e1);
                LoadSkeletonAnimations(anim, "White");

                EnsureComponent<SkeletonMeleeAI>(e1);
                GroundSnapUtility.SnapColliderAndTransformToGround(e1);
            }

            // Enemy 2: Kobold Warrior (height 4.0 units, feet at -2.0)
            var e2 = GameObject.Find("enemy2");
            if (e2 != null)
            {
                var rb = EnsureComponent<Rigidbody2D>(e2);
                rb.gravityScale = 3.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                var col = EnsureComponent<BoxCollider2D>(e2);
                col.size = new Vector2(1.0f, 3.1f);
                col.offset = new Vector2(0f, -0.10f);

                var anim = EnsureComponent<FrameAnimation2D>(e2);
                LoadKoboldAnimations(anim);

                EnsureComponent<KoboldWarriorAI>(e2);
                GroundSnapUtility.SnapColliderAndTransformToGround(e2);
            }

            // Enemy 3: Yellow Skeleton
            var e3 = GameObject.Find("enemy3");
            if (e3 != null)
            {
                var rb = EnsureComponent<Rigidbody2D>(e3);
                rb.gravityScale = 3.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                var col = EnsureComponent<BoxCollider2D>(e3);
                col.size = new Vector2(0.85f, 2.7f);
                col.offset = new Vector2(0f, -0.1f);

                var anim = EnsureComponent<FrameAnimation2D>(e3);
                LoadSkeletonAnimations(anim, "Yellow");

                EnsureComponent<SkeletonMeleeAI>(e3);
                GroundSnapUtility.SnapColliderAndTransformToGround(e3);
            }

            // Boss: Dragon Boss
            var boss = GameObject.Find("boss");
            if (boss != null)
            {
                var rb = EnsureComponent<Rigidbody2D>(boss);
                rb.gravityScale = 3.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.mass = 12f;

                var col = EnsureComponent<BoxCollider2D>(boss);
                col.size = new Vector2(7.5f, 9.5f);
                col.offset = new Vector2(0f, 4.75f);

                var anim = EnsureComponent<FrameAnimation2D>(boss);
                LoadDragonBossAnimations(anim);

                EnsureComponent<DragonBossAI>(boss);
                GroundSnapUtility.SnapColliderAndTransformToGround(boss);
            }
        }

        private static void LoadSkeletonAnimations(FrameAnimation2D anim, string variant)
        {
            string basePath = $"Assets/Sprites/Skeletons_Free_Pack/Skeletons_Free_Pack/Skeleton_Sword/Skeleton_{variant}/Skeleton_With_VFX";
            AddSlicedClip(anim, "idle", $"{basePath}/Skeleton_01_{variant}_Idle.png", 10f, true);
            AddSlicedClip(anim, "walk", $"{basePath}/Skeleton_01_{variant}_Walk.png", 10f, true);
            AddSlicedClip(anim, "attack1", $"{basePath}/Skeleton_01_{variant}_Attack1.png", 12f, false);
            AddSlicedClip(anim, "attack2", $"{basePath}/Skeleton_01_{variant}_Attack2.png", 12f, false);
            AddSlicedClip(anim, "hurt", $"{basePath}/Skeleton_01_{variant}_Hurt.png", 12f, false);
            AddSlicedClip(anim, "die", $"{basePath}/Skeleton_01_{variant}_Die.png", 12f, false);

            anim.RebuildDictionary();
        }

        private static void LoadKoboldAnimations(FrameAnimation2D anim)
        {
            string basePath = "Assets/Sprites/FREE_Kobold Warrior 2D Pixel Art/FREE_Kobold Warrior 2D Pixel Art/Sprites/with_outline";
            AddSlicedClip(anim, "idle", $"{basePath}/IDLE.png", 10f, true);
            AddSlicedClip(anim, "run", $"{basePath}/RUN.png", 12f, true);
            AddSlicedClip(anim, "attack1", $"{basePath}/ATTACK 1.png", 12f, false);

            anim.RebuildDictionary();
        }

        private static void LoadDragonBossAnimations(FrameAnimation2D anim)
        {
            string root = "Assets/Sprites/Paket_Tileset_4_Forest_dan_Boss_Naga_2D/Forest_Tileset_dan_Dragon_Boss_2D_Pack/03_Dragon_Boss_Sprites_Sliced";

            AddFolderClip(anim, "idle", $"{root}/01_Idle", 6f, true);
            AddFolderClip(anim, "walk", $"{root}/03_Walking", 8f, true);
            AddFolderClip(anim, "stomp", $"{root}/04_Stomp_Attack", 7f, false);
            AddFolderClip(anim, "fire_breath", $"{root}/05_Fire_Breath", 9f, false);
            AddFolderClip(anim, "hurt", $"{root}/06_Hurt", 8f, false);
            AddFolderClip(anim, "die", $"{root}/07_Death", 8f, false);

            anim.RebuildDictionary();
        }

        private static void SetupShops()
        {
            SetupShopTrigger("rumah checkpoint", 8.5f, "Toko Pemula & Checkpoint");
            SetupShopTrigger("rumah checkpoint (1)", 8.5f, "Toko Gerbang Mistik & Checkpoint");
            SetupShopTrigger("rumah checkpoint_stage2_mid", 8.5f, "Pos Hutan Mistik & Checkpoint");
            SetupShopTrigger("rumah checkpoint_stage2_boss", 8.5f, "Sanctuary Kuil Petir & Checkpoint");
            SetupShopTrigger("rumah checkpoint_stage3_start", 8.5f, "Pos Ngarai Obsidian & Checkpoint");
            SetupShopTrigger("rumah checkpoint_stage3_boss", 8.5f, "Kuil Raja Obsidian & Checkpoint");
            SetupShopTrigger("shop1", 6.5f, "Toko Hutan Tengah");
            SetupShopTrigger("shop2", 6.5f, "Toko Pos Terdepan");
        }

        private static void SetupShopTrigger(string objName, float radius, string shopName)
        {
            var shop = GameObject.Find(objName);
            if (shop == null) return;

            var col = EnsureComponent<BoxCollider2D>(shop);
            col.isTrigger = true;
            col.size = new Vector2(6.5f, 4.5f);

            var trigger = EnsureComponent<ShopTrigger>(shop);
            trigger.SetRadius(radius);
            trigger.SetShopName(shopName);
        }

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = GameObject.Find("Main Camera");
                if (camObj != null) cam = camObj.GetComponent<Camera>();
            }

            if (cam != null)
            {
                cam.orthographic = true;
                if (cam.orthographicSize < 6.8f) cam.orthographicSize = 7.0f;
                EnsureComponent<CameraFollow2D>(cam.gameObject);
            }
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void AddSlicedClip(FrameAnimation2D anim, string clipName, string assetPath, float fps, bool loop)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => ExtractTrailingNumber(s.name))
                .ToArray();

            if (sprites != null && sprites.Length > 0)
            {
                anim.AddClip(clipName, sprites, fps, loop);
            }
        }

        private static void AddFolderClip(FrameAnimation2D anim, string clipName, string folderPath, float fps, bool loop)
        {
            if (!Directory.Exists(folderPath)) return;

            var files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly)
                .OrderBy(f => f)
                .ToArray();

            List<Sprite> spriteList = new List<Sprite>();
            foreach (var f in files)
            {
                string normPath = f.Replace("\\", "/");
                var subSprites = AssetDatabase.LoadAllAssetsAtPath(normPath).OfType<Sprite>().ToArray();
                if (subSprites.Length > 0)
                {
                    spriteList.AddRange(subSprites);
                }
            }

            if (spriteList.Count > 0)
            {
                anim.AddClip(clipName, spriteList.ToArray(), fps, loop);
            }
        }

        private static int ExtractTrailingNumber(string name)
        {
            int underscore = name.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int num))
            {
                return num;
            }
            return 0;
        }
    }
}
