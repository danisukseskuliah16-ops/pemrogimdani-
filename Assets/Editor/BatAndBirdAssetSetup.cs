#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DaniGame.Animation;
using DaniGame.Core;
using DaniGame.Enemies;
using DaniGame.Ambient;

namespace DaniGame.EditorTools
{
    [InitializeOnLoad]
    public static class BatAndBirdAssetSetup
    {
        private const string CALIBRATION_KEY = "DaniGame_BatBirdCalibrated_v3";

        static BatAndBirdAssetSetup()
        {
            EditorApplication.delayCall += CheckAndRunCalibration;
        }

        [MenuItem("Tools/Setup Bat Monster and Birds")]
        public static void RunCalibrationManually()
        {
            ApplyCalibration(true);
        }

        private static void CheckAndRunCalibration()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!SessionState.GetBool(CALIBRATION_KEY, false))
            {
                SessionState.SetBool(CALIBRATION_KEY, true);
                ApplyCalibration(false);
            }
        }

        public static void ApplyCalibration(bool forceLog)
        {
            bool anyModified = false;

            // 1. Setup Bat Monster (enemy2.1)
            var batObj = GameObject.Find("enemy2.1");
            if (batObj == null) batObj = GameObject.Find("enemy_bat");

            if (batObj != null)
            {
                // Remove leftover Kobold AI if present
                var oldKobold = batObj.GetComponent<KoboldWarriorAI>();
                if (oldKobold != null)
                {
                    Undo.DestroyObjectImmediate(oldKobold);
                    anyModified = true;
                }

                // Add or get ShadowBatAI
                var batAI = batObj.GetComponent<ShadowBatAI>();
                if (batAI == null)
                {
                    batAI = Undo.AddComponent<ShadowBatAI>(batObj);
                    anyModified = true;
                }

                // Setup Rigidbody2D for flying bat
                var rb = batObj.GetComponent<Rigidbody2D>();
                if (rb == null) rb = Undo.AddComponent<Rigidbody2D>(batObj);
                if (rb != null)
                {
                    rb.gravityScale = 0f;
                    rb.linearDamping = 1.2f;
                    rb.freezeRotation = true;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }

                // Setup BoxCollider2D sized for 32x32 native bat
                var col = batObj.GetComponent<BoxCollider2D>();
                if (col == null) col = Undo.AddComponent<BoxCollider2D>(batObj);
                if (col != null)
                {
                    col.size = new Vector2(1.6f, 1.2f);
                    col.offset = Vector2.zero;
                    col.isTrigger = false;
                }

                // Setup Bat Animations
                var anim = batObj.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = Undo.AddComponent<FrameAnimation2D>(batObj);
                if (anim != null)
                {
                    string root = "Assets/Sprites/pixel_art_monsters_2d_pack/pixel_art_monsters_2d_pack/monsters/02_shadow_bat/frames_32x32_native";
                    AddFolder(anim, "idle", $"{root}/idle", 10f, true);
                    AddFolder(anim, "walk", $"{root}/walk_right", 12f, true);
                    AddFolder(anim, "fly", $"{root}/walk_right", 12f, true);
                    AddFolder(anim, "walk_left", $"{root}/walk_left", 12f, true);
                    AddFolder(anim, "walk_right", $"{root}/walk_right", 12f, true);
                    AddFolder(anim, "attack", $"{root}/attack", 12f, false);
                    AddFolder(anim, "attack1", $"{root}/attack", 12f, false);
                    AddFolder(anim, "skill", $"{root}/skill", 12f, false);
                    AddFolder(anim, "hurt", $"{root}/hurt", 10f, false);
                    AddFolder(anim, "die", $"{root}/death", 10f, false);
                    anim.RebuildDictionary();
                    EditorUtility.SetDirty(anim);
                    anyModified = true;

                    var batSr = batObj.GetComponent<SpriteRenderer>();
                    var firstBatSprite = anim.GetClipFirstSprite("idle") ?? anim.GetClipFirstSprite("fly");
                    if (batSr != null && firstBatSprite != null && batSr.sprite != firstBatSprite)
                    {
                        batSr.sprite = firstBatSprite;
                        EditorUtility.SetDirty(batSr);
                    }
                }

                // Elevate initial position if it's too close to ground
                if (batObj.transform.position.y < -1.0f)
                {
                    Vector3 pos = batObj.transform.position;
                    pos.y = 0.5f; // Flight altitude in Stage 2
                    batObj.transform.position = pos;
                }

                EditorUtility.SetDirty(batObj);
                if (forceLog) Debug.Log("<color=green>[BatAndBirdAssetSetup]</color> Successfully configured ShadowBatAI on " + batObj.name);
            }

            // 2. Setup Flame Slime Monster (enemy 1.1)
            var slimeObj = GameObject.Find("enemy 1.1");
            if (slimeObj == null) slimeObj = GameObject.Find("enemy_slime");

            if (slimeObj != null)
            {
                var oldSkel = slimeObj.GetComponent<SkeletonMeleeAI>();
                if (oldSkel != null)
                {
                    Undo.DestroyObjectImmediate(oldSkel);
                    anyModified = true;
                }

                var slimeAI = slimeObj.GetComponent<FlameSlimeAI>();
                if (slimeAI == null)
                {
                    slimeAI = Undo.AddComponent<FlameSlimeAI>(slimeObj);
                    anyModified = true;
                }

                var rb = slimeObj.GetComponent<Rigidbody2D>();
                if (rb == null) rb = Undo.AddComponent<Rigidbody2D>(slimeObj);
                if (rb != null)
                {
                    rb.gravityScale = 3.5f;
                    rb.freezeRotation = true;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }

                var col = slimeObj.GetComponent<BoxCollider2D>();
                if (col == null) col = Undo.AddComponent<BoxCollider2D>(slimeObj);
                if (col != null)
                {
                    col.size = new Vector2(1.1f, 0.9f);
                    col.offset = new Vector2(0f, -0.32f);
                    col.isTrigger = false;
                }

                var anim = slimeObj.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = Undo.AddComponent<FrameAnimation2D>(slimeObj);
                if (anim != null)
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
                    EditorUtility.SetDirty(anim);
                    anyModified = true;

                    var slimeSr = slimeObj.GetComponent<SpriteRenderer>();
                    var firstSlimeSprite = anim.GetClipFirstSprite("idle") ?? anim.GetClipFirstSprite("walk_right");
                    if (slimeSr != null && firstSlimeSprite != null && slimeSr.sprite != firstSlimeSprite)
                    {
                        slimeSr.sprite = firstSlimeSprite;
                        EditorUtility.SetDirty(slimeSr);
                    }
                }

                Vector3 pos = slimeObj.transform.position;
                pos.y = -3.3f;
                slimeObj.transform.position = pos;
                slimeObj.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                GroundSnapUtility.SnapColliderAndTransformToGround(slimeObj);

                EditorUtility.SetDirty(slimeObj);
                if (forceLog) Debug.Log("<color=green>[BatAndBirdAssetSetup]</color> Successfully configured FlameSlimeAI on " + slimeObj.name);
            }

            // 3. Setup Ambient Birds in Sky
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
                    EditorUtility.SetDirty(sr);
                    anyModified = true;
                }

                var anim = birdObj.GetComponent<FrameAnimation2D>();
                if (anim == null) anim = Undo.AddComponent<FrameAnimation2D>(birdObj);
                if (anim != null)
                {
                    string root = $"Assets/Sprites/flying_birds_and_dinos_2d_pack/flying_birds_and_dinos_2d_pack/creatures/{creatureDirs[i]}/frames_48x48_native";
                    AddFolder(anim, "fly_left", $"{root}/fly_left", 12f, true);
                    AddFolder(anim, "fly_right", $"{root}/fly_right", 12f, true);
                    AddFolder(anim, "fly", $"{root}/fly_right", 12f, true);
                    AddFolder(anim, "glide_left", $"{root}/glide_left", 8f, true);
                    AddFolder(anim, "glide_right", $"{root}/glide_right", 8f, true);
                    AddFolder(anim, "glide", $"{root}/glide_right", 8f, true);
                    anim.RebuildDictionary();
                    EditorUtility.SetDirty(anim);
                    anyModified = true;

                    if (sr != null)
                    {
                        var firstBirdSprite = anim.GetClipFirstSprite("fly_right") ?? anim.GetClipFirstSprite("fly");
                        if (firstBirdSprite != null && sr.sprite == null)
                        {
                            sr.sprite = firstBirdSprite;
                            EditorUtility.SetDirty(sr);
                        }
                    }
                }

                var ambient = birdObj.GetComponent<AmbientBird>();
                if (ambient == null)
                {
                    ambient = Undo.AddComponent<AmbientBird>(birdObj);
                    anyModified = true;
                }

                EditorUtility.SetDirty(birdObj);
                if (forceLog) Debug.Log("<color=cyan>[BatAndBirdAssetSetup]</color> Successfully configured AmbientBird on " + birdNames[i]);
            }

            if (anyModified)
            {
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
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
    }
}
#endif
