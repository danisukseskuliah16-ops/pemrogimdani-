using UnityEngine;
using DaniGame.Player;
using DaniGame.Enemies;
using DaniGame.Wave;
using DaniGame.Shop;
using DaniGame.UI;
using DaniGame.Core;
using DaniGame.Animation;

#if UNITY_EDITOR
using UnityEditor;
using System.Linq;
using System.IO;
using System.Collections.Generic;
#endif

namespace DaniGame.Setup
{
    public class GameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeRuntimeGame()
        {
            var existingBootstrap = FindFirstObjectByType<GameBootstrap>();
            if (existingBootstrap == null)
            {
                var bootObj = new GameObject("[GameBootstrap]");
                bootObj.AddComponent<GameBootstrap>();
                DontDestroyOnLoad(bootObj);
            }
        }

        private void Awake()
        {
            SetupGameManagers();
            SetupGround();
            SetupPlayer();
            SetupEnemies();
            SetupAmbientBirds();
            SetupShops();
            SetupCamera();
        }

        private void SetupGameManagers()
        {
            var gm = GameObject.Find("GameManager");
            if (gm == null) gm = new GameObject("GameManager");

            if (gm.GetComponent<GameUIManager>() == null) gm.AddComponent<GameUIManager>();
            if (gm.GetComponent<WaveManager>() == null) gm.AddComponent<WaveManager>();
            if (gm.GetComponent<ShopManager>() == null) gm.AddComponent<ShopManager>();
            if (gm.GetComponent<FloatingTextManager>() == null) gm.AddComponent<FloatingTextManager>();
        }

        private void SetupGround()
        {
            float targetTopY = -3.80f; // Grass platform surface level where feet touch the grass
            float colHeight = 6.0f;

            // 1. Setup primary ground collider (Stage 1-4)
            var ground = GameObject.Find("10_ground_center_1_32x32_0");
            if (ground != null)
            {
                var col = ground.GetComponent<BoxCollider2D>();
                if (col == null) col = ground.AddComponent<BoxCollider2D>();
                float groundY = ground.transform.position.y;
                float offsetY = (targetTopY - groundY) - (colHeight / 2f);
                col.size = new Vector2(400f, colHeight);
                col.offset = new Vector2(0f, offsetY);
            }

            // 2. Setup secondary ground collider (Stage 5 / new stage being built)
            var ground2 = GameObject.Find("10_ground_center_1_32x32_0 (1)");
            if (ground2 != null)
            {
                var col2 = ground2.GetComponent<BoxCollider2D>();
                if (col2 == null) col2 = ground2.AddComponent<BoxCollider2D>();
                float g2Y = ground2.transform.position.y;
                float off2Y = (targetTopY - g2Y) - (colHeight / 2f);
                col2.size = new Vector2(400f, colHeight);
                col2.offset = new Vector2(0f, off2Y);
            }

            // 3. Continuous unbreakable safety floor spanning the entire world (x: -50 to x: 1050)
            var worldGround = GameObject.Find("[WorldGroundCollider]");
            if (worldGround == null)
            {
                worldGround = new GameObject("[WorldGroundCollider]");
                worldGround.transform.position = new Vector3(450f, targetTopY - (colHeight / 2f), 0f);
                var worldCol = worldGround.AddComponent<BoxCollider2D>();
                worldCol.size = new Vector2(1100f, colHeight);
                worldCol.offset = Vector2.zero;
            }
        }

        private void SetupPlayer()
        {
            var playerObj = GameObject.Find("player");
            if (playerObj == null) return;

            var rb = playerObj.GetComponent<Rigidbody2D>();
            if (rb == null) rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = playerObj.GetComponent<BoxCollider2D>();
            if (col == null) col = playerObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 2.1f);
            col.offset = new Vector2(0f, -0.1f);

            var anim = playerObj.GetComponent<FrameAnimation2D>();
            if (anim == null) anim = playerObj.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
            if (!anim.HasClip("attack1"))
            {
                LoadKnightClipsRuntime(anim);
            }
#endif

            if (playerObj.GetComponent<PlayerStats>() == null) playerObj.AddComponent<PlayerStats>();
            if (playerObj.GetComponent<PlayerController>() == null) playerObj.AddComponent<PlayerController>();
            if (playerObj.GetComponent<PlayerCombat>() == null) playerObj.AddComponent<PlayerCombat>();
        }

        private void SetupEnemies()
        {
            // Enemy 1: White Skeleton (height 2.94 units, feet at -1.47)
            var e1 = GameObject.Find("enemy");
            if (e1 != null)
            {
                SetupEnemyObject(e1, typeof(SkeletonMeleeAI), new Vector2(0.85f, 2.7f), -0.1f, "White");
            }

            // Enemy Slime: Flame Slime (Stage 1 bouncy fire monster)
            var slime = GameObject.Find("enemy 1.1");
            if (slime == null) slime = GameObject.Find("enemy_slime");
            if (slime != null)
            {
                // Remove SkeletonMeleeAI if it was copied from enemy
                var oldSkel = slime.GetComponent<SkeletonMeleeAI>();
                if (oldSkel != null) Destroy(oldSkel);

                var rb = slime.GetComponent<Rigidbody2D>();
                if (rb == null) rb = slime.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.5f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var col = slime.GetComponent<BoxCollider2D>();
                if (col == null) col = slime.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.2f, 0.9f);
                col.offset = new Vector2(0f, -0.1f);

                var anim = slime.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = slime.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
                if (!anim.HasClip("attack") && !anim.HasClip("attack1"))
                {
                    LoadSlimeClipsRuntime(anim);
                }
#endif

                if (slime.GetComponent<FlameSlimeAI>() == null) slime.AddComponent<FlameSlimeAI>();
            }

            // Enemy 2: Kobold Warrior (height 4.0 units, feet at -2.0)
            var e2 = GameObject.Find("enemy2");
            if (e2 != null)
            {
                SetupEnemyObject(e2, typeof(KoboldWarriorAI), new Vector2(1.0f, 3.6f), -0.15f, "Kobold");
            }

            // Enemy 3: Yellow Skeleton (imposing gold elite, 1.3x scale)
            var e3 = GameObject.Find("enemy3");
            if (e3 != null)
            {
                e3.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
                SetupEnemyObject(e3, typeof(SkeletonMeleeAI), new Vector2(0.85f, 2.7f), -0.1f, "Yellow");
            }

            // Enemy Bat: Shadow Bat (flying aerial enemy)
            var bat = GameObject.Find("enemy2.1");
            if (bat == null) bat = GameObject.Find("enemy_bat");
            if (bat != null)
            {
                // Remove KoboldWarriorAI if it was copied from enemy2
                var oldKobold = bat.GetComponent<KoboldWarriorAI>();
                if (oldKobold != null) Destroy(oldKobold);

                var rb = bat.GetComponent<Rigidbody2D>();
                if (rb == null) rb = bat.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.linearDamping = 1.2f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                var col = bat.GetComponent<BoxCollider2D>();
                if (col == null) col = bat.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.6f, 1.2f);
                col.offset = Vector2.zero;

                var anim = bat.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = bat.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
                if (!anim.HasClip("attack1"))
                {
                    LoadBatClipsRuntime(anim);
                }
#endif

                if (bat.GetComponent<ShadowBatAI>() == null) bat.AddComponent<ShadowBatAI>();
            }

            // Boss: Dragon Boss (Feet at Y = -3.80 on grass, bottom pivot)
            var boss = GameObject.Find("boss");
            if (boss != null)
            {
                boss.transform.position = new Vector3(364.17f, -3.80f, 0f);
                boss.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

                var rb = boss.GetComponent<Rigidbody2D>();
                if (rb == null) rb = boss.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.mass = 12f;

                var col = boss.GetComponent<BoxCollider2D>();
                if (col == null) col = boss.AddComponent<BoxCollider2D>();
                col.size = new Vector2(7.5f, 9.5f);
                col.offset = new Vector2(0f, 4.75f);

                var anim = boss.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = boss.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
                LoadDragonClipsRuntime(anim);
#endif

                if (boss.GetComponent<DragonBossAI>() == null) boss.AddComponent<DragonBossAI>();
            }
        }

        private EnemyBase SetupEnemyObject(GameObject obj, System.Type aiType, Vector2 colSize, float offsetY, string variant)
        {
            var rb = obj.GetComponent<Rigidbody2D>();
            if (rb == null) rb = obj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = obj.GetComponent<BoxCollider2D>();
            if (col == null) col = obj.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = new Vector2(0f, offsetY);

            var anim = obj.GetComponent<FrameAnimation2D>();
            if (anim == null) anim = obj.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
            if (!anim.HasClip("attack1"))
            {
                if (variant == "Kobold") LoadKoboldClipsRuntime(anim);
                else LoadSkeletonClipsRuntime(anim, variant);
            }
#endif

            EnemyBase enemy = obj.GetComponent(aiType) as EnemyBase;
            if (enemy == null) enemy = obj.AddComponent(aiType) as EnemyBase;

            return enemy;
        }

        private void SetupShops()
        {
            var s0 = GameObject.Find("rumah checkpoint");
            if (s0 != null) SetupShopObject(s0, 8.5f, "Toko Pemula & Checkpoint");

            var s0_1 = GameObject.Find("rumah checkpoint (1)");
            if (s0_1 != null) SetupShopObject(s0_1, 8.5f, "Toko Akhir & Sanctuary");

            var s1 = GameObject.Find("shop1");
            if (s1 != null) SetupShopObject(s1, 6.5f, "Toko Hutan Tengah");

            var s2 = GameObject.Find("shop2");
            if (s2 != null) SetupShopObject(s2, 6.5f, "Toko Pos Terdepan");
        }

        private void SetupShopObject(GameObject shop, float radius, string shopName)
        {
            var col = shop.GetComponent<BoxCollider2D>();
            if (col == null) col = shop.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(6.5f, 4.5f);

            var trigger = shop.GetComponent<ShopTrigger>();
            if (trigger == null) trigger = shop.AddComponent<ShopTrigger>();
            trigger.SetRadius(radius);
            trigger.SetShopName(shopName);
        }

        private void SetupCamera()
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

                if (cam.GetComponent<CameraFollow2D>() == null)
                {
                    cam.gameObject.AddComponent<CameraFollow2D>();
                }
            }
        }

        private void SetupAmbientBirds()
        {
            string[] birdNames = { "bird stage 1.1", "bird stage 1.2", "bird stage 2.1", "bird stage 2.2" };
            string[] creatureDirs = { "05_jungle_archaeopteryx", "04_amber_pteranodon", "03_thunder_phoenix", "01_crimson_falcon" };

            for (int i = 0; i < birdNames.Length; i++)
            {
                var birdObj = GameObject.Find(birdNames[i]);
                if (birdObj == null) continue;

                var sr = birdObj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.drawMode = SpriteDrawMode.Simple;
                    sr.size = Vector2.one;
                    sr.sortingOrder = 3;
                }

                var anim = birdObj.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = birdObj.AddComponent<FrameAnimation2D>();

#if UNITY_EDITOR
                if (!anim.HasClip("fly_left") && !anim.HasClip("fly"))
                {
                    LoadBirdClipsRuntime(anim, creatureDirs[i]);
                }
#endif

                if (birdObj.GetComponent<DaniGame.Ambient.AmbientBird>() == null)
                {
                    birdObj.AddComponent<DaniGame.Ambient.AmbientBird>();
                }
            }
        }

#if UNITY_EDITOR
        private static void LoadKnightClipsRuntime(FrameAnimation2D anim)
        {
            string basePath = "Assets/Sprites/FREE_Knight 2D Pixel Art v1.2/FREE_Knight 2D Pixel Art v1.2/Sprites";
            AddSliced(anim, "idle", $"{basePath}/IDLE.png", 10f, true);
            AddSliced(anim, "walk", $"{basePath}/WALK.png", 10f, true);
            AddSliced(anim, "run", $"{basePath}/RUN.png", 12f, true);
            AddSliced(anim, "attack1", $"{basePath}/ATTACK 1.png", 14f, false);
            AddSlicedClip(anim, "attack2", $"{basePath}/ATTACK 2.png", 14f, false);
            AddSlicedClip(anim, "attack3", $"{basePath}/ATTACK 3.png", 14f, false);
            AddSlicedClip(anim, "block", $"{basePath}/BLOCK.png", 8f, true);
            AddSlicedClip(anim, "hurt", $"{basePath}/HURT.png", 12f, false);
            AddSlicedClip(anim, "death", $"{basePath}/DEATH.png", 10f, false);
            AddSlicedClip(anim, "jump_start", $"{basePath}/JUMP-START.png", 10f, false);
            AddSlicedClip(anim, "jump_fall", $"{basePath}/JUMP-FALL.png", 10f, true);
            anim.RebuildDictionary();
        }

        private static void LoadSkeletonClipsRuntime(FrameAnimation2D anim, string variant)
        {
            string sub = variant == "Yellow" ? "Skeleton_Without_VFX" : "Skeleton_With_VFX";
            string basePath = $"Assets/Sprites/Skeletons_Free_Pack/Skeletons_Free_Pack/Skeleton_Sword/Skeleton_{variant}/{sub}";
            AddSlicedClip(anim, "idle", $"{basePath}/Skeleton_01_{variant}_Idle.png", 10f, true);
            AddSlicedClip(anim, "walk", $"{basePath}/Skeleton_01_{variant}_Walk.png", 10f, true);
            AddSlicedClip(anim, "attack1", $"{basePath}/Skeleton_01_{variant}_Attack1.png", 12f, false);
            AddSlicedClip(anim, "attack2", $"{basePath}/Skeleton_01_{variant}_Attack2.png", 12f, false);
            AddSlicedClip(anim, "hurt", $"{basePath}/Skeleton_01_{variant}_Hurt.png", 12f, false);
            AddSlicedClip(anim, "die", $"{basePath}/Skeleton_01_{variant}_Die.png", 12f, false);
            anim.RebuildDictionary();
        }

        private static void LoadKoboldClipsRuntime(FrameAnimation2D anim)
        {
            string basePath = "Assets/Sprites/FREE_Kobold Warrior 2D Pixel Art/FREE_Kobold Warrior 2D Pixel Art/Sprites/with_outline";
            AddSlicedClip(anim, "idle", $"{basePath}/IDLE.png", 10f, true);
            AddSlicedClip(anim, "run", $"{basePath}/RUN.png", 12f, true);
            AddSlicedClip(anim, "attack1", $"{basePath}/ATTACK 1.png", 12f, false);
            anim.RebuildDictionary();
        }

        private static void LoadDragonClipsRuntime(FrameAnimation2D anim)
        {
            string root = "Assets/Sprites/Paket_Tileset_4_Forest_dan_Boss_Naga_2D/Forest_Tileset_dan_Dragon_Boss_2D_Pack/03_Dragon_Boss_Sprites_Sliced";
            AddFolder(anim, "idle", $"{root}/01_Idle", 6f, true);
            AddFolder(anim, "walk", $"{root}/03_Walking", 8f, true);
            AddFolder(anim, "stomp", $"{root}/04_Stomp_Attack", 7f, false);
            AddFolder(anim, "fire_breath", $"{root}/05_Fire_Breath", 9f, false);
            AddFolder(anim, "hurt", $"{root}/06_Hurt", 8f, false);
            AddFolder(anim, "die", $"{root}/07_Death", 8f, false);
            anim.RebuildDictionary();
        }

        private static void LoadBatClipsRuntime(FrameAnimation2D anim)
        {
            string root = "Assets/Sprites/pixel_art_monsters_2d_pack/pixel_art_monsters_2d_pack/monsters/02_shadow_bat/frames_32x32_native";
            AddFolder(anim, "idle", $"{root}/idle", 10f, true);
            AddFolder(anim, "fly", $"{root}/walk_right", 12f, true);
            AddFolder(anim, "walk_left", $"{root}/walk_left", 12f, true);
            AddFolder(anim, "walk_right", $"{root}/walk_right", 12f, true);
            AddFolder(anim, "attack1", $"{root}/attack", 12f, false);
            AddFolder(anim, "skill", $"{root}/skill", 12f, false);
            AddFolder(anim, "hurt", $"{root}/hurt", 10f, false);
            AddFolder(anim, "die", $"{root}/death", 10f, false);
            anim.RebuildDictionary();
        }

        private static void LoadSlimeClipsRuntime(FrameAnimation2D anim)
        {
            string root = "Assets/Sprites/pixel_art_monsters_2d_pack/pixel_art_monsters_2d_pack/monsters/01_flame_slime/frames_32x32_native";
            AddFolder(anim, "idle", $"{root}/idle", 10f, true);
            AddFolder(anim, "walk", $"{root}/walk_right", 12f, true);
            AddFolder(anim, "walk_left", $"{root}/walk_left", 12f, true);
            AddFolder(anim, "walk_right", $"{root}/walk_right", 12f, true);
            AddFolder(anim, "attack", $"{root}/attack", 12f, false);
            AddFolder(anim, "attack1", $"{root}/attack", 12f, false);
            AddFolder(anim, "skill", $"{root}/skill", 12f, false);
            AddFolder(anim, "hurt", $"{root}/hurt", 10f, false);
            AddFolder(anim, "die", $"{root}/death", 10f, false);
            anim.RebuildDictionary();
        }

        private static void LoadBirdClipsRuntime(FrameAnimation2D anim, string creatureFolder)
        {
            string root = $"Assets/Sprites/flying_birds_and_dinos_2d_pack/flying_birds_and_dinos_2d_pack/creatures/{creatureFolder}/frames_48x48_native";
            AddFolder(anim, "fly_left", $"{root}/fly_left", 12f, true);
            AddFolder(anim, "fly_right", $"{root}/fly_right", 12f, true);
            AddFolder(anim, "fly", $"{root}/fly_right", 12f, true);
            AddFolder(anim, "glide_left", $"{root}/glide_left", 8f, true);
            AddFolder(anim, "glide_right", $"{root}/glide_right", 8f, true);
            AddFolder(anim, "glide", $"{root}/glide_right", 8f, true);
            anim.RebuildDictionary();
        }

        private static void AddSliced(FrameAnimation2D anim, string clip, string path, float fps, bool loop)
        {
            AddSlicedClip(anim, clip, path, fps, loop);
        }

        private static void AddSlicedClip(FrameAnimation2D anim, string clipName, string assetPath, float fps, bool loop)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => ExtractTrailingNum(s.name))
                .ToArray();

            if (sprites != null && sprites.Length > 0)
            {
                anim.AddClip(clipName, sprites, fps, loop);
            }
        }

        private static void AddFolder(FrameAnimation2D anim, string clipName, string folderPath, float fps, bool loop)
        {
            if (!Directory.Exists(folderPath)) return;
            var files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
            List<Sprite> list = new List<Sprite>();
            foreach (var f in files)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(f.Replace("\\", "/"));
                if (sprite != null)
                {
                    list.Add(sprite);
                }
                else
                {
                    var subs = AssetDatabase.LoadAllAssetsAtPath(f.Replace("\\", "/")).OfType<Sprite>().ToArray();
                    if (subs.Length > 0) list.AddRange(subs);
                }
            }
            if (list.Count > 0) anim.AddClip(clipName, list.ToArray(), fps, loop);
        }

        private static int ExtractTrailingNum(string name)
        {
            int underscore = name.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int num)) return num;
            return 0;
        }
#endif
    }
}
