#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DaniGame.Ambient;
using DaniGame.Animation;
using DaniGame.Core;
using DaniGame.Enemies;
using DaniGame.Player;
using DaniGame.Shop;
using DaniGame.Wave;

namespace DaniGame.EditorTools
{
    public static class Stage2BuilderEditor
    {
        private const string STAGE1_ENHANCE_NAME = "[Stage1_Enhancements]";
        private const string STAGE2_ROOT_NAME = "[Stage2_World]";
        private const string STAGE3_ROOT_NAME = "[Stage3_World]";

        private const string S1_V4_MARKER = "comp_lyra";
        private const string S2_V4_MARKER = "comp_aldric";
        private const string S3_V4_MARKER = "comp_selena";
        private const string S3_GROUND_FIX_MARKER = "S3_FloorBridge_1";
        private const float GROUND_TOP_Y = GroundSnapUtility.GroundTopY;

        private const string BG_ROOT = "Assets/Sprites/Paket_Tileset_4_Forest_dan_Boss_Naga_2D/Forest_Tileset_dan_Dragon_Boss_2D_Pack/02_Forest_Backgrounds_and_Parallax";
        private const string TILESETS_ROOT = "Assets/Sprites/Paket_Tileset_4_Forest_dan_Boss_Naga_2D/Forest_Tileset_dan_Dragon_Boss_2D_Pack/01_Forest_Tilesets";
        private const string EMERALD_TILES_DIR = TILESETS_ROOT + "/01_Emerald_Forest/tiles_32x32_individual";
        private const string AUTUMN_TILES_DIR = TILESETS_ROOT + "/03_Autumn_Ruins_Forest/tiles_32x32_individual";

        private const string MYSTIC_EXP_ROOT = "Assets/Sprites/Mystic_Night_Forest_Expansion_Pack";
        private const string VOLCANIC_PACK_ROOT = "Assets/Sprites/Unity2D_VolcanicMonsters_PixelAssetPack";
        private const string HEROES_PACK_ROOT = "Assets/Sprites/Unity2D_FantasyHeroes_PixelAssetPack";

        private const string TILESET_NATIVE = "Assets/Sprites/pixel_art_tileset_pack/02_sliced_tiles_native";
        private const string PIXEL_MONSTERS_ROOT = "Assets/Sprites/pixel_art_monsters_2d_pack/pixel_art_monsters_2d_pack/monsters";
        private const string BONE_MONSTERS_ROOT = "Assets/Sprites/bone_monsters_2d_pack/bone_monsters_2d_pack/monsters";
        private const string BIRDS_ROOT = "Assets/Sprites/flying_birds_and_dinos_2d_pack/flying_birds_and_dinos_2d_pack/creatures";

        [MenuItem("Tools/Build Stage 2 & Stage 3 World")]
        public static void BuildIfMissingMenu()
        {
            EnsureStage2Built(forceRebuild: false, showDialog: true);
        }

        [MenuItem("Tools/Rebuild Stage 2 (Reset Layout)")]
        public static void RebuildStage2Menu()
        {
            EnsureStage2Built(forceRebuild: true, showDialog: true);
        }

        public static void EnsureStage2Built(bool forceRebuild = false, bool showDialog = false)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;

            bool texturesUpdated = CalibrateAllPackTextures();

            bool needStage1 = forceRebuild || texturesUpdated || GameObject.Find(STAGE1_ENHANCE_NAME) == null || GameObject.Find(S1_V4_MARKER) == null;
            var existingStage2 = GameObject.Find(STAGE2_ROOT_NAME);
            bool needStage2 = forceRebuild || texturesUpdated || existingStage2 == null || GameObject.Find(S2_V4_MARKER) == null;
            var existingStage3 = GameObject.Find(STAGE3_ROOT_NAME);
            bool needStage3 = forceRebuild || texturesUpdated || existingStage3 == null || GameObject.Find(S3_V4_MARKER) == null || GameObject.Find(S3_GROUND_FIX_MARKER) == null;

            if (!needStage1 && !needStage2 && !needStage3)
            {
                bool repaired = RepairSceneVisualsAndHeroScales(forceRepair: false);
                bool gateRepaired = EnsureGateAndBoundsExist(forceRefreshAssets: repaired);
                SnapAllGroundedActorsInScene();
                if (repaired || gateRepaired)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                return;
            }

            if (needStage1)
            {
                var oldS1 = GameObject.Find(STAGE1_ENHANCE_NAME);
                if (oldS1 != null) Undo.DestroyObjectImmediate(oldS1);

                var s1Root = new GameObject(STAGE1_ENHANCE_NAME);
                Undo.RegisterCreatedObjectUndo(s1Root, "Enhance Stage 1 World");
                BuildStage1Enhancements(s1Root.transform);
            }

            if (needStage2)
            {
                if (existingStage2 != null) Undo.DestroyObjectImmediate(existingStage2);

                var s2Root = new GameObject(STAGE2_ROOT_NAME);
                Undo.RegisterCreatedObjectUndo(s2Root, "Build Stage 2 World");
                BuildStage2Background(s2Root.transform);
                BuildStage2TreesAndProps(s2Root.transform);
                BuildStage2BuildingsAndCheckpoints(s2Root.transform);
                BuildStage2Monsters(s2Root.transform);
                BuildStage2AmbientBirds(s2Root.transform);
            }

            if (needStage3)
            {
                if (existingStage3 != null) Undo.DestroyObjectImmediate(existingStage3);

                var s3Root = new GameObject(STAGE3_ROOT_NAME);
                Undo.RegisterCreatedObjectUndo(s3Root, "Build Stage 3 World");
                BuildStage3Ground(s3Root.transform);
                BuildStage3Background(s3Root.transform);
                BuildStage3PropsAndCheckpoints(s3Root.transform);
                BuildStage3Monsters(s3Root.transform);
                BuildStage3AmbientBirds(s3Root.transform);
            }

            EnsureGateAndBoundsExist(forceRefreshAssets: true);
            RepairSceneVisualsAndHeroScales(forceRepair: true);
            SnapAllGroundedActorsInScene();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "3-Stage Adventure & Team Builder",
                    "Dunia 3 Stage & Sistem Tim Rekan Berhasil Diperbarui!\n\n" +
                    "- Semua monster Stage 1, 2 & 3 dikalibrasi kakinya agar menempel di tanah!\n" +
                    "- 3 Rekan Setim bisa diselamatkan (Lyra S1, Aldric S2, Selena S3), di-Revive, diatur AI & upgrade senjata di Menu Tim [T / 👥]!\n" +
                    "- Stage 1 (Hutan Emerald) -> Gerbang Kristal -> Stage 2 (Hutan Mistik) -> Gerbang Petir -> Stage 3 (Ngarai Obsidian + Raja Obsidian Boss)!",
                    "Gas!"
                );
            }
        }

        private static void SnapAllGroundedActorsInScene()
        {
            var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach (var e in enemies)
            {
                if (e == null) continue;
                var rb = e.GetComponent<Rigidbody2D>();
                if (rb == null || rb.gravityScale > 0.05f)
                {
                    GroundSnapUtility.SnapColliderAndTransformToGround(e.gameObject);
                    EditorUtility.SetDirty(e.gameObject);
                }
            }

            var comps = Object.FindObjectsByType<CompanionAI>(FindObjectsSortMode.None);
            foreach (var c in comps)
            {
                if (c == null) continue;
                GroundSnapUtility.SnapColliderAndTransformToGround(c.gameObject, 0.055f, GroundSnapUtility.GroundTopY);
                EditorUtility.SetDirty(c.gameObject);
            }
        }

        private static bool RepairSceneVisualsAndHeroScales(bool forceRepair)
        {
            bool changed = false;

            // 1. Ensure Stage 1 Flame Slime (enemy 1.1), Shadow Bat (enemy2.1) & Ambient Birds have valid sprites/clips
            bool needBatBirdFix = forceRepair;
            if (!needBatBirdFix)
            {
                string[] checkNames = { "enemy 1.1", "enemy2.1", "bird stage 1.1", "bird stage 1.2", "bird stage 2.1", "bird stage 2.2" };
                foreach (var n in checkNames)
                {
                    var go = GameObject.Find(n);
                    if (go == null) continue;
                    var sr = go.GetComponent<SpriteRenderer>();
                    var anim = go.GetComponent<FrameAnimation2D>();
                    bool isBird = n.StartsWith("bird ");
                    if (sr == null || sr.sprite == null || anim == null ||
                        !anim.HasValidClip(isBird ? "fly_right" : "idle") ||
                        (!isBird && !anim.HasValidClip("attack1")))
                    {
                        needBatBirdFix = true;
                        break;
                    }
                }
            }
            if (needBatBirdFix)
            {
                BatAndBirdAssetSetup.ApplyCalibration(false);
                changed = true;
            }

            // 2. Verify & heal all Pack Monsters + Stage 2/3 Bosses + Birds
            var mystics = Object.FindObjectsByType<MysticMonsterAI>(FindObjectsSortMode.None);
            foreach (var m in mystics)
            {
                if (m == null) continue;
                var sr = m.GetComponent<SpriteRenderer>();
                var anim = m.GetComponent<FrameAnimation2D>();
                if (anim == null) { anim = m.gameObject.AddComponent<FrameAnimation2D>(); changed = true; }
                anim.RebuildDictionary();

                if (forceRepair || !anim.HasValidClip("idle") || !anim.HasValidClip("attack"))
                {
                    var kind = MysticMonsterAI.GetPackKind(m.Archetype);
                    string folder = MysticMonsterAI.GetFolderName(m.Archetype);
                    if (kind == MonsterPackKind.Bone48) LoadBoneMonsterClips(anim, folder);
                    else if (kind == MonsterPackKind.Volcanic128) LoadVolcanicMonsterClips(anim, folder, MysticMonsterAI.GetVolcanicPrefix(m.Archetype));
                    else LoadPixelMonsterClips(anim, folder);
                    EditorUtility.SetDirty(anim);
                    changed = true;
                }

                if (sr != null && sr.sprite == null)
                {
                    var sp = anim.GetClipFirstSprite("idle") ?? anim.GetClipFirstSprite("walk_right");
                    if (sp != null)
                    {
                        sr.sprite = sp;
                        EditorUtility.SetDirty(sr);
                        changed = true;
                    }
                }
            }

            var drake = Object.FindAnyObjectByType<ThunderDrakeBossAI>();
            if (drake != null)
            {
                var anim = drake.GetComponent<FrameAnimation2D>();
                var sr = drake.GetComponent<SpriteRenderer>();
                if (anim != null)
                {
                    anim.RebuildDictionary();
                    if (forceRepair || !anim.HasValidClip("idle") || !anim.HasValidClip("attack"))
                    {
                        LoadPixelMonsterClips(anim, "08_thunder_drake");
                        EditorUtility.SetDirty(anim);
                        changed = true;
                    }
                    if (sr != null && sr.sprite == null)
                    {
                        var sp = anim.GetClipFirstSprite("idle");
                        if (sp != null) { sr.sprite = sp; EditorUtility.SetDirty(sr); changed = true; }
                    }
                }
            }

            var overlord = Object.FindAnyObjectByType<AbyssalOverlordBossAI>();
            if (overlord != null)
            {
                var anim = overlord.GetComponent<FrameAnimation2D>();
                var sr = overlord.GetComponent<SpriteRenderer>();
                if (anim != null)
                {
                    anim.RebuildDictionary();
                    if (forceRepair || !anim.HasValidClip("idle") || !anim.HasValidClip("attack"))
                    {
                        LoadVolcanicMonsterClips(anim, "01_RedSkullBull/Molten_Gold", "RedSkullBull_Molten_Gold");
                        EditorUtility.SetDirty(anim);
                        changed = true;
                    }
                    if (sr != null && sr.sprite == null)
                    {
                        var sp = anim.GetClipFirstSprite("idle");
                        if (sp != null) { sr.sprite = sp; EditorUtility.SetDirty(sr); changed = true; }
                    }
                }
            }

            // 3. Match Companion Hero scales cleanly with Player Knight (~2.31u world height)
            var companions = Object.FindObjectsByType<CompanionAI>(FindObjectsSortMode.None);
            foreach (var c in companions)
            {
                if (c == null) continue;
                float targetScale = CompanionAI.GetRecommendedScaleForHero(c.CompanionId, 0.66f);
                if (Mathf.Abs(Mathf.Abs(c.transform.localScale.x) - targetScale) > 0.01f)
                {
                    float signX = c.transform.localScale.x < 0f ? -1f : 1f;
                    c.transform.localScale = new Vector3(signX * targetScale, targetScale, 1f);
                    GroundSnapUtility.SnapColliderAndTransformToGround(c.gameObject, 0.055f, GroundSnapUtility.GroundTopY);
                    EditorUtility.SetDirty(c.gameObject);
                    changed = true;
                }

                var anim = c.GetComponent<FrameAnimation2D>();
                var sr = c.GetComponent<SpriteRenderer>();
                if (anim != null && sr != null && sr.sprite == null)
                {
                    anim.RebuildDictionary();
                    var sp = anim.GetClipFirstSprite("idle");
                    if (sp != null) { sr.sprite = sp; EditorUtility.SetDirty(sr); changed = true; }
                }
            }

            return changed;
        }

        // =====================================================
        // STAGE 1 ENHANCEMENTS + COMPANION #1 (LYRA)
        // =====================================================
        private static void BuildStage1Enhancements(Transform root)
        {
            var bg1 = GameObject.Find("bg1");
            if (bg1 != null)
            {
                bg1.SetActive(false);
                EditorUtility.SetDirty(bg1);
            }

            var bgParent = new GameObject("Stage1_Backgrounds");
            bgParent.transform.SetParent(root, false);

            TileBackgroundStrip(bgParent.transform, "EmeraldBG",
                $"{BG_ROOT}/01_Emerald_Forest/01_Emerald_Forest_Full_Background_1376x768.png",
                -18f, 244f, 5.6f, 2.8f, -5, Color.white);
            TileBackgroundStrip(bgParent.transform, "EmeraldMist",
                $"{BG_ROOT}/01_Emerald_Forest/01_Emerald_Forest_Layer3_Foreground_Floor_Strip.png",
                -18f, 244f, -2.35f, 2.0f, -3, new Color(1f, 1f, 1f, 0.9f));

            TileBackgroundStrip(bgParent.transform, "AutumnBG",
                $"{BG_ROOT}/03_Autumn_Ruins_Forest/03_Autumn_Ruins_Forest_Full_Background_1376x768.png",
                244f, 325f, 5.6f, 2.8f, -5, Color.white);
            TileBackgroundStrip(bgParent.transform, "AutumnMist",
                $"{BG_ROOT}/03_Autumn_Ruins_Forest/03_Autumn_Ruins_Forest_Layer3_Foreground_Floor_Strip.png",
                244f, 325f, -2.35f, 2.0f, -3, new Color(1f, 1f, 1f, 0.9f));

            TileBackgroundStrip(bgParent.transform, "VolcanicBG",
                $"{BG_ROOT}/04_Volcanic_Boss_Arena/04_Volcanic_Boss_Arena_Full_Background_1376x768.png",
                325f, 377.2f, 5.6f, 2.8f, -5, Color.white);
            TileBackgroundStrip(bgParent.transform, "VolcanicMist",
                $"{BG_ROOT}/04_Volcanic_Boss_Arena/04_Volcanic_Boss_Arena_Layer3_Foreground_Floor_Strip.png",
                325f, 377.2f, -2.35f, 2.0f, -3, new Color(1f, 1f, 1f, 0.9f));

            var decoParent = new GameObject("Stage1_Colorful_Flora_Buildings");
            decoParent.transform.SetParent(root, false);

            string s1 = $"{TILESET_NATIVE}/sheet_01_buildings_and_shop";
            string s2 = $"{TILESET_NATIVE}/sheet_02_medieval_rpg_town";
            string s3 = $"{TILESET_NATIVE}/sheet_03_forest_trees_and_vines";
            string s4 = $"{TILESET_NATIVE}/sheet_04_plants_flowers_and_trees";
            string volcProps = $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Volcanic_Lava_Original/props";

            var s1Trees = new (string path, float x, float scale, int so, Color tint, bool flip)[]
            {
                ($"{s4}/tile_063.png", 16.5f, 0.36f, -2, Color.white, false),
                ($"{s4}/tile_066.png", 35.0f, 0.35f, -2, Color.white, true),
                ($"{s3}/tile_008.png", 62.0f, 0.38f, -2, Color.white, false),
                ($"{s4}/tile_065.png", 83.0f, 0.34f, -2, Color.white, false),
                ($"{s4}/tile_064.png", 118.0f, 0.38f, -2, Color.white, true),
                ($"{s3}/tile_043.png", 142.0f, 0.50f, -2, Color.white, false),
                ($"{s4}/tile_066.png", 162.0f, 0.36f, -2, Color.white, false),
                ($"{s3}/tile_009.png", 196.0f, 0.36f, -2, Color.white, true),
                ($"{s4}/tile_065.png", 218.0f, 0.35f, -2, Color.white, false),
                ($"{s3}/tile_046.png", 256.0f, 0.48f, -2, new Color(1f, 0.78f, 0.52f, 1f), false),
                ($"{s4}/tile_067.png", 272.0f, 0.36f, -2, new Color(1f, 0.85f, 0.7f, 1f), true),
                ($"{s4}/tile_064.png", 286.0f, 0.37f, -2, new Color(1f, 0.72f, 0.45f, 1f), false),
                ($"{s4}/tile_067.png", 312.0f, 0.38f, -2, new Color(0.95f, 0.75f, 0.65f, 1f), false),
            };
            for (int i = 0; i < s1Trees.Length; i++)
            {
                var t = s1Trees[i];
                PlaceGroundedSprite(decoParent.transform, $"S1_Tree_{i + 1}", t.path, t.x, GROUND_TOP_Y - 0.12f, t.scale, t.so, t.tint, t.flip);
            }

            PlaceGroundedSprite(decoParent.transform, "S1_Well_Start", $"{s2}/tile_107.png", 3.5f, GROUND_TOP_Y - 0.08f, 0.24f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_Stall_Start", $"{s1}/tile_004.png", 13.5f, GROUND_TOP_Y - 0.10f, 0.25f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VillageHouse_Mid", $"{s1}/tile_001.png", 111.5f, GROUND_TOP_Y - 0.12f, 0.19f, -2, new Color(0.96f, 0.96f, 1f, 1f), false);
            PlaceGroundedSprite(decoParent.transform, "S1_MarketAwning_Mid", $"{s2}/tile_088.png", 98.5f, GROUND_TOP_Y - 0.08f, 0.24f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_Well_Ruins", $"{s2}/tile_107.png", 236.5f, GROUND_TOP_Y - 0.08f, 0.24f, -1, Color.white, true);

            string[] colorfulPlants = { $"{s4}/tile_006.png", $"{s4}/tile_007.png", $"{s4}/tile_018.png", $"{s4}/tile_027.png", $"{s4}/tile_038.png", $"{s4}/tile_039.png" };
            float[] flowerXs = { 1.5f, 19f, 24f, 32f, 46f, 59f, 66f, 80f, 95f, 122f, 138f, 158f, 170f, 192f, 214f, 229f, 253f, 268f, 294f, 314f };
            for (int i = 0; i < flowerXs.Length; i++)
            {
                string plant = colorfulPlants[i % colorfulPlants.Length];
                Color c = flowerXs[i] > 245f ? new Color(1f, 0.85f, 0.65f, 1f) : Color.white;
                PlaceGroundedSprite(decoParent.transform, $"S1_FlowerBush_{i + 1}", plant, flowerXs[i], GROUND_TOP_Y - 0.05f, 0.15f, 0, c, i % 2 == 1);
            }

            PlaceGroundedSprite(decoParent.transform, "S1_EmeraldProp_1", $"{EMERALD_TILES_DIR}/29_prop_deco_1_32x32.png", 44f, GROUND_TOP_Y - 0.05f, 0.75f, 0, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_EmeraldProp_2", $"{EMERALD_TILES_DIR}/30_prop_deco_2_32x32.png", 91f, GROUND_TOP_Y - 0.05f, 1.0f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_AutumnPillar_1", $"{AUTUMN_TILES_DIR}/23_pillar_top_32x32.png", 260f, GROUND_TOP_Y - 0.05f, 1.3f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_AutumnPillar_2", $"{AUTUMN_TILES_DIR}/30_prop_deco_2_32x32.png", 302f, GROUND_TOP_Y - 0.05f, 1.05f, -1, Color.white, false);

            // Volcanic props in Sarang Naga (x = 328 .. 374)
            PlaceGroundedSprite(decoParent.transform, "S1_VolcPillar_1", $"{volcProps}/prop_stone_pillar.png", 329f, GROUND_TOP_Y - 0.06f, 0.85f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VolcCrystal_1", $"{volcProps}/prop_obsidian_crystal.png", 336f, GROUND_TOP_Y - 0.06f, 0.75f, 0, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VolcSkulls_1", $"{volcProps}/prop_skull_pile.png", 345f, GROUND_TOP_Y - 0.06f, 0.75f, 0, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VolcSpikes_1", $"{volcProps}/prop_lava_spikes.png", 356f, GROUND_TOP_Y - 0.06f, 0.80f, -1, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VolcRubble_1", $"{volcProps}/prop_lava_rubble.png", 369f, GROUND_TOP_Y - 0.06f, 0.75f, 0, Color.white, false);
            PlaceGroundedSprite(decoParent.transform, "S1_VolcCrystal_2", $"{volcProps}/prop_obsidian_crystal.png", 373f, GROUND_TOP_Y - 0.06f, 0.85f, 0, Color.white, true);

            // Rescuable Companion #1 in Stage 1 Forest (Lyra the Ranger) - matched to Hero ~2.31u height
            CreateCompanionObject(root, S1_V4_MARKER, "Lyra", "Pemanah Rimba", CompanionRole.Ranger, 1,
                "Hutan Emerald dekat rumah desa (sekitar x=122)", "05_Blonde_Ranger", "Forest_Original", 122f, 0.68f, 0);

            var monParent = new GameObject("Stage1_ExtraMonsters");
            monParent.transform.SetParent(root, false);

            CreatePackMonster(monParent.transform, "s1_hound_1", MysticArchetype.SkeletonHound, 40f, 1.20f, new Vector2(1.55f, 1.0f), -0.65f, false);
            CreatePackMonster(monParent.transform, "s1_shroom_1", MysticArchetype.VenomShroom, 74f, 1.25f, new Vector2(1.1f, 1.0f), -0.27f, false);
            CreatePackMonster(monParent.transform, "s1_archer_1", MysticArchetype.SkullArcher, 152f, 1.25f, new Vector2(1.1f, 1.45f), -0.425f, false);
            CreatePackMonster(monParent.transform, "s1_brute_moss", MysticArchetype.VolcanicBruteMoss, 188f, 1.15f, new Vector2(1.8f, 2.6f), -0.54f, false);
            CreatePackMonster(monParent.transform, "s1_hound_2", MysticArchetype.SkeletonHound, 214f, 1.20f, new Vector2(1.55f, 1.0f), -0.65f, false);
            CreatePackMonster(monParent.transform, "s1_skel_jade", MysticArchetype.VolcanicSkelJade, 258f, 1.00f, new Vector2(1.3f, 2.9f), -0.39f, false);
            CreatePackMonster(monParent.transform, "s1_knight_1", MysticArchetype.CursedBoneKnight, 282f, 1.35f, new Vector2(1.15f, 1.70f), -0.30f, false);
            CreatePackMonster(monParent.transform, "s1_reaper_1", MysticArchetype.BoneReaper, 308f, 1.35f, new Vector2(1.15f, 1.65f), -0.325f, false);
            CreatePackMonster(monParent.transform, "s1_bull_crimson", MysticArchetype.VolcanicBullCrimson, 335f, 1.20f, new Vector2(2.2f, 2.3f), -0.69f, false);
            CreatePackMonster(monParent.transform, "s1_demon_inferno", MysticArchetype.VolcanicDemonInferno, 350f, 1.20f, new Vector2(1.7f, 2.7f), -0.49f, false);
        }

        // =====================================================
        // STAGE 2 WORLD (Mystic Night Forest + Companion #2 Aldric)
        // =====================================================
        private static void BuildStage2Background(Transform root)
        {
            var bgParent = new GameObject("Background");
            bgParent.transform.SetParent(root, false);

            TileBackgroundStrip(bgParent.transform, "MysticBG",
                $"{BG_ROOT}/02_Mystic_Night_Forest/02_Mystic_Night_Forest_Full_Background_1376x768.png",
                377.2f, 651.2f, 5.6f, 2.8f, -5, Color.white);

            TileBackgroundStrip(bgParent.transform, "MysticFloorMist",
                $"{BG_ROOT}/02_Mystic_Night_Forest/02_Mystic_Night_Forest_Layer3_Foreground_Floor_Strip.png",
                377.2f, 651.2f, -2.35f, 2.0f, -3, new Color(1f, 1f, 1f, 0.85f));
        }

        private static void BuildStage2TreesAndProps(Transform root)
        {
            var envParent = new GameObject("Environment_Trees_Props");
            envParent.transform.SetParent(root, false);

            string treesDir = $"{MYSTIC_EXP_ROOT}/02_Trees_Many_Variants";
            string mysticTiles = $"{MYSTIC_EXP_ROOT}/01_Tileset_32x32/tiles_32x32_individual";

            var treePlacements = new (string file, float x, float scale, bool flip)[]
            {
                ("01_mystic_pine_tall.png", 383.5f, 2.1f, false),
                ("05_crystal_blossom_tree.png", 389.0f, 1.95f, false),
                ("03_ancient_glow_oak.png", 428.5f, 2.0f, false),
                ("07_giant_mushroom_tree.png", 435.5f, 1.85f, false),
                ("04_weeping_willow_night.png", 443.5f, 2.05f, true),
                ("08_birch_silver_night.png", 451.5f, 1.9f, false),
                ("01_mystic_pine_tall.png", 460.0f, 2.15f, false),
                ("06_dead_twisted_tree.png", 470.0f, 1.8f, false),
                ("05_crystal_blossom_tree.png", 479.0f, 2.0f, true),
                ("02_mystic_pine_short.png", 488.5f, 1.85f, false),
                ("04_weeping_willow_night.png", 495.5f, 1.95f, false),

                ("08_birch_silver_night.png", 527.0f, 1.95f, true),
                ("03_ancient_glow_oak.png", 536.0f, 2.05f, false),
                ("07_giant_mushroom_tree.png", 545.5f, 1.9f, true),
                ("05_crystal_blossom_tree.png", 554.5f, 2.0f, false),
                ("01_mystic_pine_tall.png", 564.5f, 2.15f, true),
                ("04_weeping_willow_night.png", 574.0f, 2.0f, false),
                ("06_dead_twisted_tree.png", 581.5f, 1.85f, true),

                ("06_dead_twisted_tree.png", 607.5f, 1.95f, false),
                ("05_crystal_blossom_tree.png", 617.0f, 2.05f, true),
                ("01_mystic_pine_tall.png", 636.0f, 2.15f, false),
                ("06_dead_twisted_tree.png", 643.5f, 1.9f, false),
            };

            for (int i = 0; i < treePlacements.Length; i++)
            {
                var t = treePlacements[i];
                PlaceGroundedSprite(envParent.transform, $"MysticTree_{i + 1}", $"{treesDir}/{t.file}", t.x, GROUND_TOP_Y - 0.12f, t.scale, -2, Color.white, t.flip);
            }

            float[] bushXs = { 386.5f, 396.5f, 432.5f, 447.5f, 466.5f, 483.5f, 492.5f, 531.5f, 541.5f, 559.5f, 570.5f, 595.5f, 611.5f };
            for (int i = 0; i < bushXs.Length; i++)
            {
                string file = (i % 3 == 0) ? "09_hollow_ancient_stump.png" : "10_bushes_and_sapling.png";
                float s = (i % 3 == 0) ? 1.55f : 1.45f;
                PlaceGroundedSprite(envParent.transform, $"MysticFlora_{i + 1}", $"{treesDir}/{file}", bushXs[i], GROUND_TOP_Y - 0.06f, s, -1, Color.white, i % 2 == 1);
            }

            float[] lanternXs = { 381.0f, 401.5f, 504.5f, 520.5f, 585.0f, 598.0f };
            for (int i = 0; i < lanternXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"MysticLantern_{i + 1}", $"{mysticTiles}/32_prop_lantern_post.png", lanternXs[i], GROUND_TOP_Y - 0.05f, 1.75f, 0, Color.white, false);
            }

            float[] mushroomXs = { 385.5f, 439.5f, 456.0f, 474.0f, 490.0f, 534.0f, 550.0f, 566.5f, 578.5f, 619.5f };
            for (int i = 0; i < mushroomXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"MysticMushProp_{i + 1}", $"{mysticTiles}/29_prop_mushrooms.png", mushroomXs[i], GROUND_TOP_Y - 0.05f, 1.25f, 0, Color.white, i % 2 == 1);
            }

            float[] crystalXs = { 380.0f, 449.5f, 501.0f, 557.0f, 596.5f, 634.5f };
            for (int i = 0; i < crystalXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"MysticCrystalSpire_{i + 1}", $"{mysticTiles}/31_prop_crystal_spire.png", crystalXs[i], GROUND_TOP_Y - 0.05f, 1.45f, 0, Color.white, false);
            }

            float[] obeliskXs = { 463.5f, 524.5f, 604.5f, 638.0f };
            for (int i = 0; i < obeliskXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"MysticRuneObelisk_{i + 1}", $"{mysticTiles}/30_prop_rune_obelisk.png", obeliskXs[i], GROUND_TOP_Y - 0.05f, 1.55f, -1, Color.white, false);
            }
        }

        private static void BuildStage2BuildingsAndCheckpoints(Transform root)
        {
            var buildParent = new GameObject("Buildings_Checkpoints");
            buildParent.transform.SetParent(root, false);

            string bDir = $"{MYSTIC_EXP_ROOT}/03_Buildings_Structures";
            string portalVioletDir = $"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_boss_violet";

            PlaceGroundedSprite(buildParent.transform, "mystic_entrance_hut", $"{bDir}/05_house_1_story_hut.png", 393.5f, GROUND_TOP_Y - 0.10f, 1.55f, -1, Color.white, false);
            PlaceGroundedSprite(buildParent.transform, "mystic_outpost_cottage", $"{bDir}/03_house_2_story_cottage.png", 430.5f, GROUND_TOP_Y - 0.12f, 1.55f, -2, Color.white, false);
            PlaceGroundedSprite(buildParent.transform, "mystic_watchtower_1", $"{bDir}/06_watchtower_rune_spire.png", 464.0f, GROUND_TOP_Y - 0.12f, 1.65f, -2, Color.white, false);

            PlaceGroundedSprite(buildParent.transform, "mystic_apartment_wide", $"{bDir}/02_wide_long_apartment_block.png", 500.5f, GROUND_TOP_Y - 0.14f, 1.55f, -2, new Color(0.9f, 0.94f, 1f, 1f), false);
            CreateCheckpointBuilding(buildParent.transform, "rumah checkpoint_stage2_mid", $"{bDir}/04_house_2_story_manor.png", 509.0f, 1.65f, -1, "Pos Manor Mistik & Checkpoint", 8.5f);
            PlaceGroundedSprite(buildParent.transform, "mystic_shop_tavern", $"{bDir}/07_mystic_shop_tavern.png", 516.8f, GROUND_TOP_Y - 0.10f, 1.55f, -1, Color.white, false);
            PlaceGroundedSprite(buildParent.transform, "mystic_apartment_tall", $"{bDir}/01_mystic_apartment_tall.png", 523.5f, GROUND_TOP_Y - 0.14f, 1.55f, -2, new Color(0.9f, 0.94f, 1f, 1f), false);

            CreateCheckpointBuilding(buildParent.transform, "rumah checkpoint_stage2_boss", $"{bDir}/03_house_2_story_cottage.png", 588.0f, 1.65f, -1, "Sanctuary Kuil Petir & Checkpoint", 8.5f);
            PlaceGroundedSprite(buildParent.transform, "mystic_ancient_temple", $"{bDir}/08_ancient_rune_temple.png", 601.5f, GROUND_TOP_Y - 0.12f, 1.85f, -2, Color.white, false);

            var bossPortalFrames = LoadSortedFrames(portalVioletDir);
            if (bossPortalFrames.Length > 0)
            {
                var pGo = PlaceGroundedSprite(buildParent.transform, "Stage2_BossShrinePortal", $"{portalVioletDir}/portal_boss_violet_frame_01.png", 640.5f, GROUND_TOP_Y - 0.05f, 1.9f, -1, Color.white, false);
                if (pGo != null)
                {
                    var anim = pGo.AddComponent<FrameAnimation2D>();
                    anim.AddClip("idle", bossPortalFrames, 9f, true);
                    anim.SetAutoPlay(true);
                    anim.RebuildDictionary();
                }
            }

            // Rescuable Companion #2 in Stage 2 (Aldric the Vanguard Knight) - matched to Hero ~2.31u height
            CreateCompanionObject(root, S2_V4_MARKER, "Aldric", "Ksatria Pelindung", CompanionRole.Vanguard, 2,
                "Hutan Mistik Malam dekat Menara Penjaga (sekitar x=468)", "04_Blue_Knight", "Azure_Original", 468f, 0.65f, 1);
        }

        private static void BuildStage2Monsters(Transform root)
        {
            var monParent = new GameObject("Stage2_Monsters");
            monParent.transform.SetParent(root, false);

            CreatePackMonster(monParent.transform, "s2_shroom_1", MysticArchetype.VenomShroom, 436f, 1.30f, new Vector2(1.1f, 1.0f), -0.27f, false);
            CreatePackMonster(monParent.transform, "s2_spider_1", MysticArchetype.BoneSpider, 446f, 1.25f, new Vector2(1.5f, 1.1f), -0.60f, false);
            CreatePackMonster(monParent.transform, "s2_beh_1", MysticArchetype.VoidBeholder, 456f, 1.30f, new Vector2(1.2f, 1.2f), 0f, true, 0.8f);
            CreatePackMonster(monParent.transform, "s2_brute_indigo", MysticArchetype.VolcanicBruteIndigo, 463f, 1.20f, new Vector2(1.8f, 2.6f), -0.54f, false);
            CreatePackMonster(monParent.transform, "s2_hound_1", MysticArchetype.SkeletonHound, 476f, 1.25f, new Vector2(1.55f, 1.0f), -0.65f, false);
            CreatePackMonster(monParent.transform, "s2_archer_1", MysticArchetype.SkullArcher, 484f, 1.30f, new Vector2(1.1f, 1.45f), -0.425f, false);
            CreatePackMonster(monParent.transform, "s2_skel_ash", MysticArchetype.VolcanicSkelAsh, 492f, 1.05f, new Vector2(1.3f, 2.9f), -0.39f, false);
            CreatePackMonster(monParent.transform, "s2_goblin_1", MysticArchetype.GoblinBerserker, 498f, 1.35f, new Vector2(1.0f, 1.15f), -0.195f, false);

            CreatePackMonster(monParent.transform, "s2_reaper_1", MysticArchetype.BoneReaper, 528f, 1.35f, new Vector2(1.15f, 1.65f), -0.325f, false);
            CreatePackMonster(monParent.transform, "s2_demon_teal", MysticArchetype.VolcanicDemonTeal, 536f, 1.25f, new Vector2(1.7f, 2.7f), -0.49f, false);
            CreatePackMonster(monParent.transform, "s2_beh_2", MysticArchetype.VoidBeholder, 544f, 1.35f, new Vector2(1.2f, 1.2f), 0f, true, 0.9f);
            CreatePackMonster(monParent.transform, "s2_serpent_1", MysticArchetype.BoneSerpent, 552f, 1.35f, new Vector2(1.40f, 1.35f), -0.475f, false);
            CreatePackMonster(monParent.transform, "s2_golem_1", MysticArchetype.FrostGolem, 560f, 1.65f, new Vector2(1.25f, 1.30f), -0.12f, false);
            CreatePackMonster(monParent.transform, "s2_lich_1", MysticArchetype.NecromancerLich, 568f, 1.35f, new Vector2(1.15f, 1.75f), -0.275f, false);
            CreatePackMonster(monParent.transform, "s2_bull_shadow", MysticArchetype.VolcanicBullShadow, 575f, 1.25f, new Vector2(2.2f, 2.3f), -0.69f, false);
            CreatePackMonster(monParent.transform, "s2_minotaur_1", MysticArchetype.SkeletalMinotaur, 581f, 1.55f, new Vector2(1.35f, 1.80f), -0.25f, false);

            CreatePackMonster(monParent.transform, "s2_bone_golem_guard", MysticArchetype.BoneGolem, 608f, 1.65f, new Vector2(1.40f, 1.85f), -0.225f, false);
            CreatePackMonster(monParent.transform, "s2_bull_gold", MysticArchetype.VolcanicBullGold, 616f, 1.30f, new Vector2(2.2f, 2.3f), -0.69f, false);

            CreateThunderDrakeBoss(monParent.transform, "s2_boss_drake", 628f);
        }

        // =====================================================
        // STAGE 3 WORLD (Ngarai Obsidian + Companion #3 Selena + Raja Obsidian Boss)
        // =====================================================
        private static void BuildStage3Ground(Transform root)
        {
            var groundObj = new GameObject("Stage3_GroundFloor");
            groundObj.transform.SetParent(root, false);
            groundObj.transform.position = new Vector3(792f, GROUND_TOP_Y - 3f, 0f);
            var col = groundObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(292f, 6f);
            col.offset = Vector2.zero;

            string voidTiles = $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/tiles_64x64";
            var leftTile = LoadFirstSprite($"{voidTiles}/ground_top_left.png");
            var topTile = LoadFirstSprite($"{voidTiles}/ground_top_mid.png");
            var wallTile = LoadFirstSprite($"{voidTiles}/wall_center.png");

            // Solid earth bridge right under the Stage 2 -> Stage 3 portal seam so zero grey gap ever shows
            if (wallTile != null)
            {
                var bridge = new GameObject(S3_GROUND_FIX_MARKER);
                bridge.transform.SetParent(groundObj.transform, false);
                bridge.transform.position = new Vector3(650.2f, -8.8f, 0f);
                float baseH = Mathf.Max(0.5f, wallTile.bounds.size.y);
                float baseW = Mathf.Max(0.5f, wallTile.bounds.size.x);
                bridge.transform.localScale = new Vector3(3.5f / baseW, 11.0f / baseH, 1f);
                var bSr = bridge.AddComponent<SpriteRenderer>();
                bSr.sprite = wallTile;
                bSr.sortingOrder = 1;
                bSr.color = new Color(0.85f, 0.8f, 0.95f, 1f);
            }

            if (topTile != null)
            {
                // Always place Stage 3 tiles using true world size (2.0 x 2.0 at PPU=32), even if sprite was just reimported
                float tileW = Mathf.Max(1.9f, topTile.bounds.size.x);
                float tileH = Mathf.Max(1.9f, topTile.bounds.size.y);
                float scaleX = 2.0f;
                float stepW = tileW * scaleX - 0.02f; // tiny 0.02u overlap eliminates hairline seams!
                float startX = 649.5f;
                float endX = 937f;
                int count = Mathf.CeilToInt((endX - startX) / stepW);

                float groundVisualTopY = -3.72f;
                float topCenterY = groundVisualTopY - (tileH * 0.5f);
                float deepScaleY = 5.0f;
                float wallH = wallTile != null ? Mathf.Max(1.9f, wallTile.bounds.size.y) : tileH;
                float deepTopY = groundVisualTopY - tileH + 0.08f; // overlaps behind S3_GroundTop with zero gap!
                float deepCenterY = deepTopY - (wallH * deepScaleY * 0.5f);

                for (int i = 0; i < count; i++)
                {
                    float tx = startX + (i + 0.5f) * stepW;
                    var tGo = new GameObject($"S3_GroundTop_{i + 1}");
                    tGo.transform.SetParent(groundObj.transform, false);
                    tGo.transform.position = new Vector3(tx, topCenterY, 0f);
                    tGo.transform.localScale = new Vector3(scaleX, 1.0f, 1f);
                    var sr = tGo.AddComponent<SpriteRenderer>();
                    sr.sprite = (i == 0 && leftTile != null) ? leftTile : topTile;
                    sr.sortingOrder = 2;

                    if (wallTile != null)
                    {
                        var wGo = new GameObject($"S3_GroundDeep_{i + 1}");
                        wGo.transform.SetParent(groundObj.transform, false);
                        wGo.transform.position = new Vector3(tx, deepCenterY, 0f);
                        wGo.transform.localScale = new Vector3(scaleX + 0.02f, deepScaleY, 1f);
                        var wSr = wGo.AddComponent<SpriteRenderer>();
                        wSr.sprite = wallTile;
                        wSr.sortingOrder = 1;
                    }
                }
            }
        }

        private static void BuildStage3Background(Transform root)
        {
            var bgParent = new GameObject("Stage3_Background");
            bgParent.transform.SetParent(root, false);

            // Positioned slightly lower & taller so horizon seamlessly goes below the -3.72 floor line (no horizontal cutoff behind trees/house!)
            TileBackgroundStrip(bgParent.transform, "S3_ObsidianEclipseBG",
                $"{VOLCANIC_PACK_ROOT}/03_Backgrounds/bg_volcanic_canyon_eclipse_1920x1080.png",
                651.0f, 845f, 4.1f, 1.68f, -5, Color.white);

            TileBackgroundStrip(bgParent.transform, "S3_ObsidianSunsetBG",
                $"{VOLCANIC_PACK_ROOT}/03_Backgrounds/bg_volcanic_canyon_sunset_1920x1080.png",
                845f, 945f, 4.1f, 1.68f, -5, Color.white);

            TileBackgroundStrip(bgParent.transform, "S3_FloorMist",
                $"{BG_ROOT}/04_Volcanic_Boss_Arena/04_Volcanic_Boss_Arena_Layer3_Foreground_Floor_Strip.png",
                651.0f, 945f, -2.25f, 2.0f, -3, new Color(0.65f, 0.45f, 0.9f, 0.78f));
        }

        private static void BuildStage3PropsAndCheckpoints(Transform root)
        {
            var envParent = new GameObject("Stage3_Props_Buildings");
            envParent.transform.SetParent(root, false);

            string voidProps = $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/props";
            string frostProps = $"{HEROES_PACK_ROOT}/02_Tilesets/Highland_Twilight_Frost/props";
            string bDir = $"{MYSTIC_EXP_ROOT}/03_Buildings_Structures";
            string portalVioletDir = $"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_boss_violet";

            // Checkpoints / Shops in Stage 3 (planted firmly into stone edge)
            CreateCheckpointBuilding(envParent.transform, "rumah checkpoint_stage3_start", $"{bDir}/07_mystic_shop_tavern.png", 668.0f, 1.65f, -1, "Pos Ngarai Obsidian & Checkpoint", 8.5f);
            CreateCheckpointBuilding(envParent.transform, "rumah checkpoint_stage3_boss", $"{bDir}/04_house_2_story_manor.png", 852.0f, 1.65f, -1, "Kuil Raja Obsidian & Checkpoint", 8.5f);

            // Buildings & Temples
            Color obsidianTint = new Color(0.78f, 0.72f, 0.95f, 1f);
            PlaceGroundedSprite(envParent.transform, "s3_watchtower_1", $"{bDir}/06_watchtower_rune_spire.png", 710.0f, GROUND_TOP_Y - 0.16f, 1.65f, -2, obsidianTint, false);
            PlaceGroundedSprite(envParent.transform, "s3_cottage_ruin", $"{bDir}/05_house_1_story_hut.png", 776.0f, GROUND_TOP_Y - 0.16f, 1.55f, -2, obsidianTint, true);
            PlaceGroundedSprite(envParent.transform, "s3_overlord_temple", $"{bDir}/08_ancient_rune_temple.png", 904.0f, GROUND_TOP_Y - 0.18f, 2.05f, -2, new Color(1f, 0.75f, 0.9f, 1f), false);

            // Pine trees & stone lanterns from Highland Twilight Frost (mepet ke tanah -0.14)
            float[] pineXs = { 659f, 682f, 704f, 725f, 746f, 765f, 793f, 822f, 841f, 864f, 922f };
            for (int i = 0; i < pineXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"S3_FrostPine_{i + 1}", $"{frostProps}/prop_pine_tree.png", pineXs[i], GROUND_TOP_Y - 0.14f, 1.65f + (i % 3) * 0.15f, -2, Color.white, i % 2 == 1);
            }

            float[] lanternXs = { 662f, 675f, 735f, 782f, 846f, 860f, 888f };
            for (int i = 0; i < lanternXs.Length; i++)
            {
                PlaceGroundedSprite(envParent.transform, $"S3_Lantern_{i + 1}", $"{frostProps}/prop_stone_lantern.png", lanternXs[i], GROUND_TOP_Y - 0.12f, 1.0f, 0, Color.white, false);
            }

            PlaceGroundedSprite(envParent.transform, "S3_Signpost_Start", $"{frostProps}/prop_wooden_signpost.png", 679f, GROUND_TOP_Y - 0.12f, 0.95f, 0, Color.white, false);
            PlaceGroundedSprite(envParent.transform, "S3_Chest_Mid", $"{frostProps}/prop_treasure_chest.png", 743f, GROUND_TOP_Y - 0.12f, 0.95f, 0, Color.white, false);
            PlaceGroundedSprite(envParent.transform, "S3_Barrels_Boss", $"{frostProps}/prop_barrel_and_crate.png", 844f, GROUND_TOP_Y - 0.12f, 0.95f, 0, Color.white, false);

            // Void Obsidian Purple Crystals, Pillars, Spikes & Skulls
            string[] vPropFiles = { "prop_obsidian_crystal.png", "prop_stone_pillar.png", "prop_skull_pile.png", "prop_lava_spikes.png", "prop_lava_rubble.png" };
            float[] vPropXs = { 690f, 718f, 750f, 788f, 808f, 828f, 874f, 892f, 912f, 927f };
            for (int i = 0; i < vPropXs.Length; i++)
            {
                string f = vPropFiles[i % vPropFiles.Length];
                float sc = f.Contains("pillar") ? 0.92f : 0.78f;
                int so = f.Contains("pillar") ? -1 : 0;
                PlaceGroundedSprite(envParent.transform, $"S3_VoidProp_{i + 1}", $"{voidProps}/{f}", vPropXs[i], GROUND_TOP_Y - 0.12f, sc, so, Color.white, i % 2 == 1);
            }

            // Shrine Portal at end of Stage 3 (x = 918)
            var bossPortalFrames = LoadSortedFrames(portalVioletDir);
            if (bossPortalFrames.Length > 0)
            {
                var pGo = PlaceGroundedSprite(envParent.transform, "Stage3_ThronePortal", $"{portalVioletDir}/portal_boss_violet_frame_01.png", 918f, GROUND_TOP_Y - 0.05f, 2.2f, -1, new Color(1f, 0.75f, 1f, 1f), false);
                if (pGo != null)
                {
                    var anim = pGo.AddComponent<FrameAnimation2D>();
                    anim.AddClip("idle", bossPortalFrames, 10f, true);
                    anim.SetAutoPlay(true);
                    anim.RebuildDictionary();
                }
            }

            // Rescuable Companion #3 in Stage 3 (Selena the Arcane Mage) - matched to Hero ~2.31u height
            CreateCompanionObject(root, S3_V4_MARKER, "Selena", "Penyihir Arcane", CompanionRole.Mage, 3,
                "Ngarai Obsidian di depan Kuil Tua (sekitar x=738)", "06_Purple_Witch", "Arcane_Original", 738f, 0.64f, 2);
        }

        private static void BuildStage3Monsters(Transform root)
        {
            var monParent = new GameObject("Stage3_Monsters");
            monParent.transform.SetParent(root, false);

            CreatePackMonster(monParent.transform, "s3_bull_shadow", MysticArchetype.VolcanicBullShadow, 686f, 1.30f, new Vector2(2.2f, 2.3f), -0.69f, false);
            CreatePackMonster(monParent.transform, "s3_beh_1", MysticArchetype.VoidBeholder, 702f, 1.35f, new Vector2(1.2f, 1.2f), 0f, true, 0.85f);
            CreatePackMonster(monParent.transform, "s3_skel_ash", MysticArchetype.VolcanicSkelAsh, 716f, 1.15f, new Vector2(1.3f, 2.9f), -0.39f, false);
            CreatePackMonster(monParent.transform, "s3_demon_teal", MysticArchetype.VolcanicDemonTeal, 728f, 1.25f, new Vector2(1.7f, 2.7f), -0.49f, false);

            CreatePackMonster(monParent.transform, "s3_brute_indigo", MysticArchetype.VolcanicBruteIndigo, 758f, 1.25f, new Vector2(1.8f, 2.6f), -0.54f, false);
            CreatePackMonster(monParent.transform, "s3_reaper_1", MysticArchetype.BoneReaper, 772f, 1.40f, new Vector2(1.15f, 1.65f), -0.325f, false);
            CreatePackMonster(monParent.transform, "s3_spider_1", MysticArchetype.BoneSpider, 786f, 1.35f, new Vector2(1.5f, 1.1f), -0.60f, false);
            CreatePackMonster(monParent.transform, "s3_lich_1", MysticArchetype.NecromancerLich, 800f, 1.40f, new Vector2(1.15f, 1.75f), -0.275f, false);
            CreatePackMonster(monParent.transform, "s3_minotaur_1", MysticArchetype.SkeletalMinotaur, 816f, 1.60f, new Vector2(1.35f, 1.80f), -0.25f, false);
            CreatePackMonster(monParent.transform, "s3_bone_golem", MysticArchetype.BoneGolem, 832f, 1.70f, new Vector2(1.40f, 1.85f), -0.225f, false);

            CreatePackMonster(monParent.transform, "s3_demon_inferno", MysticArchetype.VolcanicDemonInferno, 868f, 1.30f, new Vector2(1.7f, 2.7f), -0.49f, false);
            CreatePackMonster(monParent.transform, "s3_bull_gold", MysticArchetype.VolcanicBullGold, 882f, 1.35f, new Vector2(2.2f, 2.3f), -0.69f, false);

            CreateStage3OverlordBoss(monParent.transform, "Stage3_BossOverlord", 898f);
        }

        private static void BuildStage3AmbientBirds(Transform root)
        {
            var birdParent = new GameObject("Stage3_AmbientBirds");
            birdParent.transform.SetParent(root, false);

            CreateBird(birdParent.transform, "bird stage3_quetzal_1", "06_magma_quetzalcoatlus", new Vector3(705f, 6.4f, 0f));
            CreateBird(birdParent.transform, "bird stage3_ptera_1", "07_bone_pterodactyl", new Vector3(785f, 7.1f, 0f));
            CreateBird(birdParent.transform, "bird stage3_skull_1", "09_fossil_dragon_skull", new Vector3(868f, 6.6f, 0f));
        }

        // =====================================================
        // FACTORIES (Monsters, Bosses, Companions, Checkpoints, Gates)
        // =====================================================
        private static void CreateCompanionObject(
            Transform parent,
            string objName,
            string displayName,
            string roleTitle,
            CompanionRole role,
            int rescueStage,
            string locationHint,
            string heroFolder,
            string heroVariant,
            float xPos,
            float scale,
            int followSlot)
        {
            var existing = GameObject.Find(objName);
            if (existing != null) return;

            string shortHero = heroFolder.Length > 3 && heroFolder[2] == '_' ? heroFolder.Substring(3) : heroFolder;
            string prefix = $"{shortHero}_{heroVariant}";
            string framesDir = $"{HEROES_PACK_ROOT}/01_Heroes/{heroFolder}/{heroVariant}/frames";

            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, GROUND_TOP_Y + 1.8f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;
            string firstIdle = Directory.Exists(framesDir)
                ? Directory.GetFiles(framesDir, $"{prefix}_idle_*.png").OrderBy(f => f).FirstOrDefault()
                : null;
            if (!string.IsNullOrEmpty(firstIdle))
            {
                sr.sprite = LoadFirstSprite(firstIdle.Replace("\\", "/"));
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.25f, 2.65f);
            col.offset = new Vector2(0f, -0.52f);

            var anim = go.AddComponent<FrameAnimation2D>();
            AddPrefixedClip(anim, "idle", framesDir, $"{prefix}_idle_", 8f, true);
            AddPrefixedClip(anim, "walk", framesDir, $"{prefix}_walk_", 11f, true);
            AddPrefixedClip(anim, "walk_right", framesDir, $"{prefix}_walk_", 11f, true);
            AddPrefixedClip(anim, "attack", framesDir, $"{prefix}_attack_", 13f, false);
            AddPrefixedClip(anim, "attack1", framesDir, $"{prefix}_attack_", 13f, false);
            AddPrefixedClip(anim, "death", framesDir, $"{prefix}_death_", 9f, false);
            anim.RebuildDictionary();

            var ai = go.AddComponent<CompanionAI>();
            ai.ConfigureHero(objName, displayName, roleTitle, role, rescueStage, locationHint, heroFolder, heroVariant, followSlot);

            GroundSnapUtility.SnapColliderAndTransformToGround(go);
        }

        private static GameObject CreateCheckpointBuilding(
            Transform parent, string name, string spritePath, float xPos, float scale, int sortingOrder, string shopTitle, float radius)
        {
            var existing = GameObject.Find(name);
            if (existing != null) return existing;

            var sprite = LoadFirstSprite(spritePath);
            if (sprite == null) return null;

            float centerY = (GROUND_TOP_Y - 0.14f) - (sprite.bounds.min.y * scale);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, centerY, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(6.5f / scale, 4.5f / scale);

            var trigger = go.AddComponent<ShopTrigger>();
            trigger.SetRadius(radius);
            trigger.SetShopName(shopTitle);

            var signObj = new GameObject("CheckpointSign");
            signObj.transform.SetParent(go.transform, false);
            signObj.transform.localPosition = new Vector3(0f, sprite.bounds.extents.y + (0.45f / scale), 0f);
            signObj.transform.localScale = new Vector3(1f / scale, 1f / scale, 1f);
            var tm = signObj.AddComponent<TextMesh>();
            tm.text = "🚩 CHECKPOINT & TOKO";
            tm.fontSize = 26;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.55f, 0.96f, 1f, 1f);
            var mr = signObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 10;

            return go;
        }

        private static void CreatePackMonster(
            Transform parent, string objName, MysticArchetype archetype, float xPos, float scale, Vector2 colSize, float colOffsetY, bool isFlying, float flyY = 0.8f)
        {
            var packKind = MysticMonsterAI.GetPackKind(archetype);
            string folderName = MysticMonsterAI.GetFolderName(archetype);
            float colBottom = colOffsetY - (colSize.y * 0.5f);
            float spawnY = isFlying ? flyY : (GROUND_TOP_Y - (colBottom * scale));

            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, spawnY, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = isFlying ? 3 : 2;

            string firstIdle = null;
            if (packKind == MonsterPackKind.Bone48)
            {
                string dir = $"{BONE_MONSTERS_ROOT}/{folderName}/frames_48x48_native/idle_right";
                if (Directory.Exists(dir)) firstIdle = Directory.GetFiles(dir, "*.png").OrderBy(f => f).FirstOrDefault();
            }
            else if (packKind == MonsterPackKind.Volcanic128)
            {
                string prefix = MysticMonsterAI.GetVolcanicPrefix(archetype);
                string dir = $"{VOLCANIC_PACK_ROOT}/01_Enemies/{folderName}/frames";
                if (Directory.Exists(dir)) firstIdle = Directory.GetFiles(dir, $"{prefix}_idle_*.png").OrderBy(f => f).FirstOrDefault();
            }
            else
            {
                string dir = $"{PIXEL_MONSTERS_ROOT}/{folderName}/frames_32x32_native/idle";
                if (Directory.Exists(dir)) firstIdle = Directory.GetFiles(dir, "*.png").OrderBy(f => f).FirstOrDefault();
            }

            if (!string.IsNullOrEmpty(firstIdle))
            {
                sr.sprite = LoadFirstSprite(firstIdle.Replace("\\", "/"));
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = isFlying ? 0f : 3.5f;
            rb.linearDamping = isFlying ? 1.2f : 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = new Vector2(0f, colOffsetY);

            var anim = go.AddComponent<FrameAnimation2D>();
            if (packKind == MonsterPackKind.Bone48) LoadBoneMonsterClips(anim, folderName);
            else if (packKind == MonsterPackKind.Volcanic128) LoadVolcanicMonsterClips(anim, folderName, MysticMonsterAI.GetVolcanicPrefix(archetype));
            else LoadPixelMonsterClips(anim, folderName);

            var ai = go.AddComponent<MysticMonsterAI>();
            ai.SetArchetype(archetype);

            if (!isFlying)
            {
                GroundSnapUtility.SnapColliderAndTransformToGround(go);
            }
        }

        private static void CreateThunderDrakeBoss(Transform parent, string objName, float xPos)
        {
            float scale = 2.6f;
            Vector2 colSize = new Vector2(1.40f, 1.35f);
            float colOffsetY = -0.095f;

            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, GROUND_TOP_Y + 2f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;
            string firstIdle = Directory.GetFiles($"{PIXEL_MONSTERS_ROOT}/08_thunder_drake/frames_32x32_native/idle", "*.png").OrderBy(f => f).FirstOrDefault();
            if (!string.IsNullOrEmpty(firstIdle))
            {
                sr.sprite = LoadFirstSprite(firstIdle.Replace("\\", "/"));
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.mass = 12f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = new Vector2(0f, colOffsetY);

            var anim = go.AddComponent<FrameAnimation2D>();
            LoadPixelMonsterClips(anim, "08_thunder_drake");

            go.AddComponent<ThunderDrakeBossAI>();
            GroundSnapUtility.SnapColliderAndTransformToGround(go);
        }

        private static void CreateStage3OverlordBoss(Transform parent, string objName, float xPos)
        {
            float scale = 2.15f;
            Vector2 colSize = new Vector2(2.3f, 2.35f);
            float colOffsetY = -0.65f;

            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, GROUND_TOP_Y + 3f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;
            string dir = $"{VOLCANIC_PACK_ROOT}/01_Enemies/01_RedSkullBull/Molten_Gold/frames";
            string firstIdle = Directory.Exists(dir)
                ? Directory.GetFiles(dir, "RedSkullBull_Molten_Gold_idle_*.png").OrderBy(f => f).FirstOrDefault()
                : null;
            if (!string.IsNullOrEmpty(firstIdle))
            {
                sr.sprite = LoadFirstSprite(firstIdle.Replace("\\", "/"));
            }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.mass = 14f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = new Vector2(0f, colOffsetY);

            var anim = go.AddComponent<FrameAnimation2D>();
            LoadVolcanicMonsterClips(anim, "01_RedSkullBull/Molten_Gold", "RedSkullBull_Molten_Gold");

            go.AddComponent<AbyssalOverlordBossAI>();
            GroundSnapUtility.SnapColliderAndTransformToGround(go);
        }

        private static void BuildStage2AmbientBirds(Transform root)
        {
            var birdParent = new GameObject("Ambient_Birds");
            birdParent.transform.SetParent(root, false);

            CreateBird(birdParent.transform, "bird stage2_raven_1", "02_shadow_raven", new Vector3(448f, 6.2f, 0f));
            CreateBird(birdParent.transform, "bird stage2_ptera_1", "08_cursed_soul_ptera", new Vector3(532f, 7.2f, 0f));
            CreateBird(birdParent.transform, "bird stage2_raven_2", "02_shadow_raven", new Vector3(608f, 6.5f, 0f));
        }

        private static void CreateBird(Transform parent, string name, string creatureDir, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.2f, 1.2f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;
            string folder = $"{BIRDS_ROOT}/{creatureDir}/frames_48x48_native";
            string firstFly = Directory.Exists($"{folder}/fly_right")
                ? Directory.GetFiles($"{folder}/fly_right", "*.png").OrderBy(f => f).FirstOrDefault()
                : null;
            if (!string.IsNullOrEmpty(firstFly))
            {
                sr.sprite = LoadFirstSprite(firstFly.Replace("\\", "/"));
            }

            var anim = go.AddComponent<FrameAnimation2D>();
            AddFolderClip(anim, "fly_left", $"{folder}/fly_left", 12f, true);
            AddFolderClip(anim, "fly_right", $"{folder}/fly_right", 12f, true);
            AddFolderClip(anim, "fly", $"{folder}/fly_right", 12f, true);
            AddFolderClip(anim, "glide_left", $"{folder}/glide_left", 8f, true);
            AddFolderClip(anim, "glide_right", $"{folder}/glide_right", 8f, true);
            AddFolderClip(anim, "glide", $"{folder}/glide_right", 8f, true);
            anim.RebuildDictionary();

            go.AddComponent<AmbientBird>();
        }

        // =====================================================
        // GATES (Stage 1->2 & Stage 2->3), CRYSTAL ASSETS, BOUNDS & TEXTURE CALIBRATION
        // =====================================================
        private static bool EnsureGateAndBoundsExist(bool forceRefreshAssets)
        {
            bool gateModified = false;
            var gates = Object.FindObjectsByType<StageGate>(FindObjectsSortMode.None);
            StageGate gate2 = gates.FirstOrDefault(g => g.GateMode == StageGateMode.CrystalsForStage2);
            StageGate gate3 = gates.FirstOrDefault(g => g.GateMode == StageGateMode.Stage2BossForStage3);

            if (gate2 == null)
            {
                var gateObj = new GameObject("Stage2_CrystalGate");
                gateObj.transform.position = new Vector3(WaveManager.STAGE_2_BOUNDARY_X, GROUND_TOP_Y, 0f);
                gate2 = gateObj.AddComponent<StageGate>();
                gate2.SetGateMode(StageGateMode.CrystalsForStage2);

                PlaceMysticProp(gateObj.transform, "GatePillar_L", $"{MYSTIC_EXP_ROOT}/01_Tileset_32x32/tiles_32x32_individual/30_prop_rune_obelisk.png", -1.4f, 1.55f, 3, Color.white);
                PlaceMysticProp(gateObj.transform, "GatePillar_R", $"{MYSTIC_EXP_ROOT}/01_Tileset_32x32/tiles_32x32_individual/30_prop_rune_obelisk.png", 1.4f, 1.55f, 3, Color.white);
                Undo.RegisterCreatedObjectUndo(gateObj, "Create Stage 2 Crystal Gate");
                gateModified = true;
            }

            if (gate3 == null)
            {
                var gateObj3 = new GameObject("Stage3_ThunderGate");
                gateObj3.transform.position = new Vector3(WaveManager.STAGE_3_BOUNDARY_X, GROUND_TOP_Y, 0f);
                gate3 = gateObj3.AddComponent<StageGate>();
                gate3.SetGateMode(StageGateMode.Stage2BossForStage3);

                PlaceMysticProp(gateObj3.transform, "Gate3Pillar_L", $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/props/prop_obsidian_crystal.png", -1.5f, 0.9f, 3, Color.white);
                PlaceMysticProp(gateObj3.transform, "Gate3Pillar_R", $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/props/prop_obsidian_crystal.png", 1.5f, 0.9f, 3, Color.white);
                Undo.RegisterCreatedObjectUndo(gateObj3, "Create Stage 3 Thunder Gate");
                gateModified = true;
            }

            if (gate3 != null)
            {
                string obsCrystalPath = $"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/props/prop_obsidian_crystal.png";
                foreach (string pillarName in new[] { "Gate3Pillar_L", "Gate3Pillar_R" })
                {
                    var pTrans = gate3.transform.Find(pillarName);
                    if (pTrans != null)
                    {
                        var pSr = pTrans.GetComponent<SpriteRenderer>();
                        if (pSr != null && (forceRefreshAssets || pSr.sprite == null))
                        {
                            var crystalSp = LoadFirstSprite(obsCrystalPath);
                            if (crystalSp != null)
                            {
                                pSr.sprite = crystalSp;
                                EditorUtility.SetDirty(pSr);
                                gateModified = true;
                            }
                        }
                    }
                }
            }

            if (forceRefreshAssets || NeedsGatePortalRefresh(gate2) || NeedsGatePortalRefresh(gate3))
            {
                var cyanPortal = LoadSortedFrames($"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_mystic_cyan");
                if (gate2 != null && cyanPortal.Length > 0)
                {
                    gate2.SetPortalFrames(cyanPortal);
                    EditorUtility.SetDirty(gate2);
                    gateModified = true;
                }

                var violetPortal = LoadSortedFrames($"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_boss_violet");
                if (gate3 != null && violetPortal.Length > 0)
                {
                    gate3.SetPortalFrames(violetPortal);
                    EditorUtility.SetDirty(gate3);
                    gateModified = true;
                }

                var wm = Object.FindAnyObjectByType<WaveManager>();
                if (wm != null)
                {
                    var crystalFrames = LoadSortedFrames($"{MYSTIC_EXP_ROOT}/05_Crystal_Drop_Items/01_crystal_cyan_mystic");
                    if (crystalFrames.Length > 0)
                    {
                        wm.SetCrystalFrames(crystalFrames);
                        EditorUtility.SetDirty(wm);
                        gateModified = true;
                    }
                }
            }

            var bounds = GameObject.Find("[WorldBounds]");
            if (bounds == null)
            {
                bounds = new GameObject("[WorldBounds]");
                CreateWall(bounds.transform, "LeftWall", -12f);
                CreateWall(bounds.transform, "RightWall", 935f);
                Undo.RegisterCreatedObjectUndo(bounds, "Create World Bounds");
                gateModified = true;
            }
            else
            {
                var rightWall = bounds.transform.Find("RightWall");
                if (rightWall != null && rightWall.position.x < 920f)
                {
                    rightWall.position = new Vector3(935f, rightWall.position.y, 0f);
                    EditorUtility.SetDirty(rightWall.gameObject);
                    gateModified = true;
                }
            }

            return gateModified;
        }

        private static bool NeedsGatePortalRefresh(StageGate gate)
        {
            if (gate == null) return false;
            var portal = gate.transform.Find("Gate_AnimatedPortal");
            if (portal == null) return true;
            var sr = portal.GetComponent<SpriteRenderer>();
            return sr == null || sr.sprite == null;
        }

        private static void CreateWall(Transform parent, string name, float xPos)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(xPos, 4f, 0f);
            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2f, 24f);
        }

        private static bool CalibrateAllPackTextures()
        {
            bool changed = false;

            string[] pixelFolders = { "01_flame_slime", "02_shadow_bat", "04_venom_shroom", "05_frost_golem", "06_void_beholder", "07_goblin_berserker", "08_thunder_drake" };
            foreach (var f in pixelFolders)
            {
                changed |= CalibrateDirTextures($"{PIXEL_MONSTERS_ROOT}/{f}/frames_32x32_native", 16f, enforceSingleMode: true);
            }

            string[] boneFolders = {
                "01_bone_reaper", "02_skull_archer", "03_bone_golem", "04_skeleton_hound",
                "05_necromancer_lich", "06_bone_spider", "07_skeletal_minotaur", "08_bone_serpent", "09_cursed_bone_knight"
            };
            foreach (var f in boneFolders)
            {
                changed |= CalibrateDirTextures($"{BONE_MONSTERS_ROOT}/{f}/frames_48x48_native", 16f, enforceSingleMode: true);
            }

            changed |= CalibrateDirTextures($"{VOLCANIC_PACK_ROOT}/01_Enemies", 32f, enforceSingleMode: true, nameMustContain: "/frames/");
            changed |= CalibrateDirTextures($"{VOLCANIC_PACK_ROOT}/02_Tilesets/Volcanic_Lava_Original/props", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/props", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{VOLCANIC_PACK_ROOT}/02_Tilesets/Void_Obsidian_Purple/tiles_64x64", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{VOLCANIC_PACK_ROOT}/03_Backgrounds", 100f, enforceSingleMode: true);

            changed |= CalibrateDirTextures($"{HEROES_PACK_ROOT}/01_Heroes", 32f, enforceSingleMode: true, nameMustContain: "/frames/");
            changed |= CalibrateDirTextures($"{HEROES_PACK_ROOT}/02_Tilesets/Highland_Twilight_Frost/props", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{HEROES_PACK_ROOT}/02_Tilesets/Highland_Twilight_Frost/tiles_64x64", 32f, enforceSingleMode: true);

            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/01_Tileset_32x32/tiles_32x32_individual", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/02_Trees_Many_Variants", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/03_Buildings_Structures", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_mystic_cyan", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/04_Portal_Animated/portal_boss_violet", 32f, enforceSingleMode: true);
            changed |= CalibrateDirTextures($"{MYSTIC_EXP_ROOT}/05_Crystal_Drop_Items/01_crystal_cyan_mystic", 16f, enforceSingleMode: true);

            if (changed) AssetDatabase.SaveAssets();
            return changed;
        }

        private static bool CalibrateDirTextures(string dir, float ppu, bool enforceSingleMode = true, string nameMustContain = null)
        {
            if (!Directory.Exists(dir)) return false;
            bool changed = false;
            string[] files = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories);
            foreach (var f in files)
            {
                string assetPath = f.Replace("\\", "/");
                if (!string.IsNullOrEmpty(nameMustContain) && !assetPath.Contains(nameMustContain)) continue;

                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                TextureImporterSettings tis = new TextureImporterSettings();
                importer.ReadTextureSettings(tis);

                bool modeNeedsFix = enforceSingleMode && importer.spriteImportMode != SpriteImportMode.Single;
                bool meshNeedsFix = enforceSingleMode && (tis.spriteMeshType != SpriteMeshType.Tight || tis.spriteAlignment != (int)SpriteAlignment.Center);

                if (importer.textureType != TextureImporterType.Sprite ||
                    modeNeedsFix ||
                    meshNeedsFix ||
                    Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f ||
                    importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    tis.ApplyTextureType(TextureImporterType.Sprite);
                    if (enforceSingleMode)
                    {
                        tis.spriteMode = (int)SpriteImportMode.Single;
                        tis.spriteMeshType = SpriteMeshType.Tight;
                        tis.spriteAlignment = (int)SpriteAlignment.Center;
                    }
                    tis.spritePixelsPerUnit = ppu;
                    tis.filterMode = FilterMode.Point;
                    importer.SetTextureSettings(tis);

                    importer.textureType = TextureImporterType.Sprite;
                    if (enforceSingleMode) importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                    changed = true;
                }
            }
            return changed;
        }

        private static void TileBackgroundStrip(
            Transform parent, string namePrefix, string assetPath, float minX, float maxX, float yPos, float scale, int sortingOrder, Color tint)
        {
            var sprite = LoadFirstSprite(assetPath);
            if (sprite == null) return;

            float span = maxX - minX;
            float baseWidth = sprite.bounds.size.x * scale;
            int count = Mathf.Max(1, Mathf.CeilToInt(span / baseWidth));
            float tileWidth = span / count;
            float adjustedScaleX = (tileWidth / sprite.bounds.size.x) + 0.005f;

            for (int i = 0; i < count; i++)
            {
                var panel = new GameObject($"{namePrefix}_{i + 1}");
                panel.transform.SetParent(parent, false);
                panel.transform.position = new Vector3(minX + (i + 0.5f) * tileWidth, yPos, 0f);
                panel.transform.localScale = new Vector3(adjustedScaleX, scale, 1f);

                var sr = panel.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                sr.color = tint;
                sr.flipX = (i % 2 == 1);
            }
        }

        private static void LoadPixelMonsterClips(FrameAnimation2D anim, string monsterFolder)
        {
            string root = $"{PIXEL_MONSTERS_ROOT}/{monsterFolder}/frames_32x32_native";
            AddFolderClip(anim, "idle", $"{root}/idle", 10f, true);
            AddFolderClip(anim, "walk", $"{root}/walk_right", 12f, true);
            AddFolderClip(anim, "walk_left", $"{root}/walk_left", 12f, true);
            AddFolderClip(anim, "walk_right", $"{root}/walk_right", 12f, true);
            AddFolderClip(anim, "fly", $"{root}/walk_right", 12f, true);
            AddFolderClip(anim, "attack", $"{root}/attack", 12f, false);
            AddFolderClip(anim, "attack1", $"{root}/attack", 12f, false);
            AddFolderClip(anim, "skill", $"{root}/skill", 12f, false);
            AddFolderClip(anim, "hurt", $"{root}/hurt", 10f, false);
            AddFolderClip(anim, "die", $"{root}/death", 10f, false);
            anim.RebuildDictionary();
        }

        private static void LoadBoneMonsterClips(FrameAnimation2D anim, string monsterFolder)
        {
            string root = $"{BONE_MONSTERS_ROOT}/{monsterFolder}/frames_48x48_native";
            AddFolderClip(anim, "idle", $"{root}/idle_right", 10f, true);
            AddFolderClip(anim, "walk", $"{root}/walk_right", 12f, true);
            AddFolderClip(anim, "walk_left", $"{root}/walk_left", 12f, true);
            AddFolderClip(anim, "walk_right", $"{root}/walk_right", 12f, true);
            AddFolderClip(anim, "attack", $"{root}/attack_right", 12f, false);
            AddFolderClip(anim, "attack1", $"{root}/attack_right", 12f, false);
            AddFolderClip(anim, "skill", $"{root}/skill_right", 12f, false);
            AddFolderClip(anim, "die", $"{root}/death_right", 10f, false);
            anim.RebuildDictionary();
        }

        private static void LoadVolcanicMonsterClips(FrameAnimation2D anim, string subPath, string prefix)
        {
            string dir = $"{VOLCANIC_PACK_ROOT}/01_Enemies/{subPath}/frames";
            AddPrefixedClip(anim, "idle", dir, $"{prefix}_idle_", 8f, true);
            AddPrefixedClip(anim, "walk", dir, $"{prefix}_walk_", 10f, true);
            AddPrefixedClip(anim, "walk_right", dir, $"{prefix}_walk_", 10f, true);
            AddPrefixedClip(anim, "attack", dir, $"{prefix}_attack_", 12f, false);
            AddPrefixedClip(anim, "attack1", dir, $"{prefix}_attack_", 12f, false);
            AddPrefixedClip(anim, "skill", dir, $"{prefix}_attack_", 12f, false);
            AddPrefixedClip(anim, "die", dir, $"{prefix}_death_", 9f, false);
            anim.RebuildDictionary();
        }

        private static void AddPrefixedClip(FrameAnimation2D anim, string clipName, string folderPath, string prefix, float fps, bool loop)
        {
            if (!Directory.Exists(folderPath)) return;
            var files = Directory.GetFiles(folderPath, $"{prefix}*.png", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
            List<Sprite> list = new List<Sprite>();
            foreach (var f in files)
            {
                var sp = LoadFirstSprite(f.Replace("\\", "/"));
                if (sp != null) list.Add(sp);
            }
            if (list.Count > 0) anim.AddClip(clipName, list.ToArray(), fps, loop);
        }

        private static void AddFolderClip(FrameAnimation2D anim, string clipName, string folderPath, float fps, bool loop)
        {
            if (!Directory.Exists(folderPath)) return;
            var files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
            List<Sprite> list = new List<Sprite>();
            foreach (var f in files)
            {
                var sp = LoadFirstSprite(f.Replace("\\", "/"));
                if (sp != null) list.Add(sp);
            }
            if (list.Count > 0) anim.AddClip(clipName, list.ToArray(), fps, loop);
        }

        private static Sprite[] LoadSortedFrames(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return new Sprite[0];
            var files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
            List<Sprite> list = new List<Sprite>();
            foreach (var f in files)
            {
                var sp = LoadFirstSprite(f.Replace("\\", "/"));
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static GameObject PlaceGroundedSprite(
            Transform parent, string name, string assetPath, float x, float groundY, float scale, int sortingOrder, Color tint, bool flipX)
        {
            var sprite = LoadFirstSprite(assetPath);
            if (sprite == null) return null;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float centerY = groundY - (sprite.bounds.min.y * scale);
            go.transform.position = new Vector3(x, centerY, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            sr.flipX = flipX;
            return go;
        }

        private static void PlaceMysticProp(
            Transform parent, string name, string assetPath, float localX, float scale, int sortingOrder, Color tint)
        {
            var sprite = LoadFirstSprite(assetPath);
            if (sprite == null) return;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float localY = -sprite.bounds.min.y * scale;
            go.transform.localPosition = new Vector3(localX, localY, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            var direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (direct != null) return direct;
            return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        }
    }
}
#endif
