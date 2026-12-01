#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DaniGame.Animation;
using DaniGame.Enemies;

namespace DaniGame.EditorTools
{
    [InitializeOnLoad]
    public static class DragonBossAssetFixer
    {
        private const string CALIBRATION_KEY = "DaniGame_DragonCalibrated_v2";

        static DragonBossAssetFixer()
        {
            EditorApplication.delayCall += CheckAndRunCalibration;
        }

        [MenuItem("Tools/Fix Dragon Boss Scaling and Animations")]
        public static void RunCalibrationManually()
        {
            ApplyCalibration(true);
        }

        private static void CheckAndRunCalibration()
        {
            if (!SessionState.GetBool(CALIBRATION_KEY, false))
            {
                SessionState.SetBool(CALIBRATION_KEY, true);
                ApplyCalibration(false);
            }
        }

        public static void ApplyCalibration(bool forceLog)
        {
            string root = "Assets/Sprites/Paket_Tileset_4_Forest_dan_Boss_Naga_2D/Forest_Tileset_dan_Dragon_Boss_2D_Pack/03_Dragon_Boss_Sprites_Sliced";
            if (!Directory.Exists(root)) return;

            bool anyModified = false;

            // 1. Calibrate each animation folder: Single sprite, calibrated PPU for uniform body scale, bottom feet pivot
            anyModified |= CalibrateFolder($"{root}/01_Idle", 16f, new Vector2(0.5f, 0.0f));
            anyModified |= CalibrateFolder($"{root}/02_Enraged", 23f, new Vector2(0.5f, 0.01f));
            anyModified |= CalibrateFolder($"{root}/03_Walking", 26f, new Vector2(0.5f, 0.0f));
            anyModified |= CalibrateFolder($"{root}/04_Stomp_Attack", 26f, new Vector2(0.5f, 0.082f));
            anyModified |= CalibrateFolder($"{root}/05_Fire_Breath", 16f, new Vector2(0.35f, 0.0f));
            anyModified |= CalibrateFolder($"{root}/06_Hurt", 24f, new Vector2(0.5f, 0.0f));
            anyModified |= CalibrateFolder($"{root}/07_Death", 26f, new Vector2(0.5f, 0.0f));

            if (anyModified)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            // 2. Fix the Boss GameObject in the active scene
            FixBossInScene(root);

            if (forceLog)
            {
                Debug.Log("[DragonFixer] Dragon Boss sprites and animations successfully calibrated! All frames now have uniform body height and grounded feet.");
            }
        }

        private static bool CalibrateFolder(string folderPath, float ppu, Vector2 pivot)
        {
            if (!Directory.Exists(folderPath)) return false;
            string[] files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly);
            bool modified = false;

            foreach (var f in files)
            {
                string assetPath = f.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool needUpdate = false;
                if (importer.textureType != TextureImporterType.Sprite) needUpdate = true;
                if (importer.spriteImportMode != SpriteImportMode.Single) needUpdate = true;
                if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f) needUpdate = true;
                if (Vector2.Distance(importer.spritePivot, pivot) > 0.005f) needUpdate = true;

                if (needUpdate)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;

                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot;
                    settings.spritePixelsPerUnit = ppu;
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    importer.SetTextureSettings(settings);

                    importer.SaveAndReimport();
                    modified = true;
                }
            }

            return modified;
        }

        private static void FixBossInScene(string root)
        {
            var boss = GameObject.Find("boss");
            if (boss == null) return;

            // Align Transform: with feet at pivot (Y=0), placing Y at -3.80 puts dragon feet exactly on grass
            boss.transform.position = new Vector3(364.17f, -3.80f, 0f);
            boss.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            // Align BoxCollider2D: height 9.5, offset Y = 4.75 puts collider bottom at -3.80
            var col = boss.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.size = new Vector2(7.5f, 9.5f);
                col.offset = new Vector2(0f, 4.75f);
            }

            // Rebuild FrameAnimation2D clips with single whole-frame sprites (no tiny fragments)
            var anim = boss.GetComponent<FrameAnimation2D>();
            if (anim != null)
            {
                AddDragonClips(anim, root);
                EditorUtility.SetDirty(anim);
            }

            var sr = boss.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                var idleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{root}/01_Idle/idle_01.png");
                if (idleSprite != null) sr.sprite = idleSprite;
                EditorUtility.SetDirty(sr);
            }

            EditorUtility.SetDirty(boss);
            var scene = boss.scene;
            if (scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        public static void AddDragonClips(FrameAnimation2D anim, string root)
        {
            AddDragonFolder(anim, "idle", $"{root}/01_Idle", 6f, true);
            AddDragonFolder(anim, "walk", $"{root}/03_Walking", 8f, true);
            AddDragonFolder(anim, "stomp", $"{root}/04_Stomp_Attack", 7f, false);
            AddDragonFolder(anim, "fire_breath", $"{root}/05_Fire_Breath", 9f, false);
            AddDragonFolder(anim, "hurt", $"{root}/06_Hurt", 8f, false);
            AddDragonFolder(anim, "die", $"{root}/07_Death", 8f, false);
            anim.RebuildDictionary();
        }

        private static void AddDragonFolder(FrameAnimation2D anim, string clipName, string folderPath, float fps, bool loop)
        {
            if (!Directory.Exists(folderPath)) return;
            var files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
            List<Sprite> list = new List<Sprite>();
            foreach (var f in files)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(f.Replace("\\", "/"));
                if (sprite != null) list.Add(sprite);
            }
            if (list.Count > 0)
            {
                anim.AddClip(clipName, list.ToArray(), fps, loop);
            }
        }
    }
}
#endif
