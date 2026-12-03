using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyProject.Editor
{
    /// <summary>
    /// Pre-flight validator and builder for Android & Google Play Store deployment.
    /// Verifies runtime Resources, texture readability for breed coat swapping, scene serialization,
    /// Android PlayerSettings readiness, and GPGS v2 SDK detection.
    /// </summary>
    public static class AndroidBuildValidator
    {
        [MenuItem("Tools/MyProject/Validate Android Build Readiness")]
        public static void ValidateAndroidReadiness()
        {
            int passed = 0;
            int failed = 0;
            int advisories = 0;

            void Pass(string msg)
            {
                passed++;
                Debug.Log($"[AndroidReady] PASS: {msg}");
            }

            void Fail(string msg)
            {
                failed++;
                Debug.LogError($"[AndroidReady] FAIL: {msg}");
            }

            void Advisory(string msg)
            {
                advisories++;
                Debug.LogWarning($"[AndroidReady] ACTION NEEDED (PlayerSettings/SDK): {msg}");
            }

            // 1. Validate required Resources assets for non-Editor Android runtime
            string[] requiredResourcesSprites =
            {
                "BouncePad",
                "FishTreat_Gold",
                "EnemyCrow_Up", "EnemyCrow_Down",
                "GroundSquare", "GroundSquare_V1", "GroundSquare_V2", "GroundSquare_V3",
                "GroundSquare_Fragile", "GroundSquare_Fragile_Break",
                "GroundHorizontal", "GroundHorizontal_V1", "GroundHorizontal_V2", "GroundHorizontal_V3",
                "GroundHorizontal_Fragile", "GroundHorizontal_Fragile_Break",
                "GroundVertical", "GroundVertical_V1", "GroundVertical_V2", "GroundVertical_V3",
                "GroundVertical_Fragile", "GroundVertical_Fragile_Break",
                "WallTile_Left", "WallTile_Right", "pixel_wall_tile",
                "Skin_Bengal", "Skin_LuckyCat", "Skin_MaineCoon", "Skin_Persian",
                "HatChef", "HatPirate", "HatViking", "HatWizard"
            };

            int missingResCount = 0;
            for (int i = 0; i < requiredResourcesSprites.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>(requiredResourcesSprites[i]);
                if (sp == null)
                {
                    missingResCount++;
                    Fail($"Missing Resources sprite: Assets/_MyProject/Resources/{requiredResourcesSprites[i]}.png");
                }
            }
            if (missingResCount == 0)
            {
                Pass($"All {requiredResourcesSprites.Length} runtime Resources sprites load cleanly without Editor AssetDatabase");
            }

            Font pixelFont = Resources.Load<Font>("PixelifySans");
            if (pixelFont != null)
            {
                Pass("PixelifySans font loads from Resources cleanly");
            }
            else
            {
                Fail("PixelifySans.ttf failed to load from Resources");
            }

            Font koreanFont = Resources.Load<Font>("NeoDunggeunmo");
            if (koreanFont != null)
            {
                Pass("NeoDunggeunmo Korean pixel font loads from Resources cleanly");
            }
            else
            {
                Fail("NeoDunggeunmo.ttf failed to load from Resources");
            }

            Font cjkFont = Resources.Load<Font>("Cubic11");
            if (cjkFont != null)
            {
                Pass("Cubic11 Japanese/Traditional Chinese pixel font loads from Resources cleanly");
            }
            else
            {
                Fail("Cubic11.ttf failed to load from Resources");
            }

            // 2. Validate Audio assets exist
            string[] requiredAudio =
            {
                "sfx_jump.wav", "sfx_wallkick.wav", "sfx_coin.wav", "sfx_magnet.wav",
                "sfx_crumble.wav", "sfx_hit.wav", "sfx_streak.wav", "sfx_click.wav", "sfx_spring.wav",
                "sfx_cat_death.wav", "sfx_fall_death.wav", "sfx_gameover.wav", "sfx_claw_swipe.wav",
                "sfx_enemy_defeat.wav", "sfx_land.wav", "sfx_crack.wav", "sfx_shield_up.wav",
                "sfx_shield_break.wav", "sfx_powerup_end.wav", "sfx_golden_fish.wav", "sfx_revive.wav",
                "sfx_tick.wav", "sfx_purchase.wav", "sfx_equip.wav", "sfx_error.wav", "sfx_new_record.wav", "sfx_fever_start.wav",
                "bgm_alley.wav", "bgm_rooftops.wav", "bgm_stratosphere.wav", "bgm_space.wav"
            };
            int missingAudio = 0;
            for (int i = 0; i < requiredAudio.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_MyProject/Audio/{requiredAudio[i]}");
                if (clip == null)
                {
                    missingAudio++;
                    Fail($"Missing AudioClip asset: Assets/_MyProject/Audio/{requiredAudio[i]}");
                }
            }
            if (missingAudio == 0)
            {
                Pass($"All {requiredAudio.Length} SFX & Biome BGM AudioClips exist and import cleanly");
            }

            // 3. Validate Texture Read/Write enabled on cat frames & breed portraits (required for Android breed swapping)
            string[] catPngGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_MyProject/Sprites" });
            int unreadableCatTex = 0;
            int checkedCatTex = 0;
            for (int i = 0; i < catPngGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(catPngGuids[i]);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                if (!path.Contains("pixel_cat") && !path.Contains("Skin_")) continue;

                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                checkedCatTex++;
                if (imp != null && !imp.isReadable)
                {
                    unreadableCatTex++;
                    Fail($"Cat sprite texture missing Read/Write Enabled (isReadable=true): {path}");
                }
            }
            if (checkedCatTex > 0 && unreadableCatTex == 0)
            {
                Pass($"All {checkedCatTex} Cat animation frames & Breed portraits have isReadable=true for Android runtime coat remapping");
            }

            // 4. Inspect GameplayScene.unity references without dirtying scenes
            string gameplayScenePath = "Assets/_MyProject/Scenes/GameplayScene.unity";
            if (File.Exists(gameplayScenePath))
            {
                string activeScenePath = EditorSceneManager.GetActiveScene().path;
                bool openedTemp = false;
                if (activeScenePath != gameplayScenePath && !EditorSceneManager.GetActiveScene().isDirty)
                {
                    EditorSceneManager.OpenScene(gameplayScenePath, OpenSceneMode.Single);
                    openedTemp = true;
                }

                if (EditorSceneManager.GetActiveScene().path == gameplayScenePath)
                {
                    PlayerController pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
                    PlatformManager pm = UnityEngine.Object.FindFirstObjectByType<PlatformManager>();
                    WallManager wm = UnityEngine.Object.FindFirstObjectByType<WallManager>();
                    AudioManager am = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
                    BiomeManager bm = UnityEngine.Object.FindFirstObjectByType<BiomeManager>();

                    if (pc != null && pm != null && wm != null && am != null && bm != null)
                    {
                        Pass("GameplayScene.unity contains all 5 core runtime managers/player components");
                    }
                    else
                    {
                        Fail("GameplayScene.unity is missing one or more core managers (PlayerController/PlatformManager/WallManager/AudioManager/BiomeManager)");
                    }

                    if (pm != null && pm.enemySprite != null && pm.fishTreatSprite != null && pm.magnetItemSprite != null && pm.shieldItemSprite != null)
                    {
                        Pass("PlatformManager has core collectible & enemy sprites serialized in GameplayScene");
                    }
                    else
                    {
                        Fail("PlatformManager is missing serialized enemy/collectible sprites in GameplayScene");
                    }

                    if (pc != null && pc.skinCalicoSprite != null && pc.skinSiameseSprite != null && pc.skinRussianBlueSprite != null && pc.skinTuxedoSprite != null)
                    {
                        Pass("PlayerController has custom breed sprites serialized for non-Resources skins");
                    }
                    else
                    {
                        Fail("PlayerController is missing serialized Calico/Siamese/RussianBlue/Tuxedo sprites");
                    }
                }

                if (openedTemp && !string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath))
                {
                    EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
                }
            }
            else
            {
                Fail("GameplayScene.unity not found");
            }

            // 5. Inspect Android PlayerSettings & SDK checklist (advisory checks so ProjectSettings is never silently mutated)
            var androidTarget = NamedBuildTarget.Android;
            string androidId = PlayerSettings.GetApplicationIdentifier(androidTarget);
            if (string.IsNullOrEmpty(androidId) || androidId.Contains("DefaultCompany") || androidId.Contains("2D-URP"))
            {
                Advisory($"Android Application Identifier is '{androidId}'. Run Tools -> MyProject -> Apply Mobile Player Settings before exporting APK/AAB.");
            }
            else
            {
                Pass($"Android Application Identifier configured: {androidId}");
            }

            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
            {
                Advisory("Native PlayerSettings Orientation is not Portrait-locked. Run Tools -> MyProject -> Apply Mobile Player Settings.");
            }
            else
            {
                Pass("Native PlayerSettings locked to Portrait without upside-down flip");
            }

            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(androidTarget, AndroidPlatformIconKind.Adaptive);
            bool hasAndroidIcon = adaptiveIcons != null && adaptiveIcons.Length > 0 && adaptiveIcons[0].GetTextures().Length > 0 && adaptiveIcons[0].GetTextures()[0] != null;
            if (!hasAndroidIcon)
            {
                Advisory("Android Adaptive/Launcher icons are unassigned in PlayerSettings. Run Tools -> MyProject -> Apply Mobile Player Settings.");
            }
            else
            {
                Pass("Android App Icon assigned in PlayerSettings");
            }

            if (PlayerSettings.GetScriptingBackend(androidTarget) != ScriptingImplementation.IL2CPP ||
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            {
                Advisory("Android IL2CPP + ARM64 is not yet enabled in PlayerSettings (required by Google Play).");
            }
            else
            {
                Pass("Android IL2CPP + ARM64 enabled for Google Play 64-bit compliance");
            }

            bool gpgsPresent = PlayGamesLeaderboardService.IsGpgsPluginAvailable();
            if (!gpgsPresent)
            {
                Advisory("Google Play Games Services v2 plugin is not imported yet (Step 2). PlayGamesLeaderboardService reflection bridge is ready.");
            }
            else
            {
                Pass("Google Play Games Services v2 SDK assembly detected");
            }

            Debug.Log($"[AndroidReady] Validation Complete: {passed} passed, {failed} failed, {advisories} advisories.");
            if (failed > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/MyProject/Build Android Debug APK")]
        public static void BuildAndroidDebugApk()
        {
            List<string> enabledScenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    enabledScenes.Add(s.path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                enabledScenes.Add("Assets/_MyProject/Scenes/GameplayScene.unity");
            }

            string buildsDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(buildsDir);
            string apkPath = Path.Combine(buildsDir, "CatClimb_Debug.apk");

            EditorUserBuildSettings.buildAppBundle = false;
            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[AndroidBuild] Debug APK succeeded ({summary.totalSize / (1024f * 1024f):F1} MB): {apkPath}");
            }
            else
            {
                Debug.LogError($"[AndroidBuild] Debug APK failed: {summary.result} (errors={summary.totalErrors})");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
