using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SnakeApple.Editor
{
    /// <summary>
    /// One-click Android build: test APK, release APK, or the signed AAB for Google Play. Use the menu "Snake Apple V2 > Build" or run it from the command line:
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod SnakeApple.Editor.AndroidBuilder.BuildApkCommandLine
    /// The APK is written to Builds/Android/ at the project root (git-ignored).
    /// </summary>
    public static class AndroidBuilder
    {
        // Change these two before publishing. The package name must be unique and can never change after release.
        private const string ProductName = "Snake Apple";
        private const string PackageName = "com.lumora.snakeapple";

        private const string OutputFolder = "Builds/Android";

        // App icon sources (Content/Sprites/UI/Branding). The legacy icon is the full-bleed logo; the adaptive icon is
        // a blurred copy as background plus the logo scaled into the 66% safe zone as foreground.
        private const string IconFolder = "Assets/Game/Content/Sprites/UI/Branding/";
        private const string IconLegacy = IconFolder + "app_icon_legacy.png";
        private const string IconAdaptiveBackground = IconFolder + "app_icon_bg.png";
        private const string IconAdaptiveForeground = IconFolder + "app_icon_fg.png";

        // Fastest build for testing: debug IL2CPP, no code stripping, development build. Larger and slower to run
        // than a release build, but it compiles much faster and later builds only recompile what changed.
        [MenuItem("Snake Apple V2/Build/Android APK (fast test)", false, 100)]
        public static void BuildFastTestApk()
        {
            Build(development: true, autoRun: false, fast: true);
        }

        [MenuItem("Snake Apple V2/Build/Fast test and run on connected phone", false, 101)]
        public static void BuildFastAndRun()
        {
            Build(development: true, autoRun: true, fast: true);
        }

        [MenuItem("Snake Apple V2/Build/Android APK (release)", false, 110)]
        public static void BuildApk()
        {
            Build(development: false, autoRun: false, fast: false);
        }

        // The file to upload to Google Play: an Android App Bundle signed with the upload keystore. After a successful
        // build the version code is raised by one, because Google Play never accepts the same code twice.
        [MenuItem("Snake Apple V2/Build/Android AAB (Google Play upload)", false, 111)]
        public static void BuildAab()
        {
            Build(development: false, autoRun: false, fast: false, appBundle: true);
        }

        [MenuItem("Snake Apple V2/Build/Open build folder", false, 120)]
        public static void OpenBuildFolder()
        {
            var folder = Path.GetFullPath(OutputFolder);
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        // Command line entry point (no dialogs, exits with a non-zero code on failure).
        public static void BuildApkCommandLine()
        {
            var ok = Build(development: false, autoRun: false, fast: false, interactive: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // Command line Google Play build. Keystore passwords come from the environment variables
        // SNAKE_KEYSTORE_PASS and SNAKE_KEY_ALIAS_PASS (Unity does not save them between sessions).
        public static void BuildAabCommandLine()
        {
            var ok = Build(development: false, autoRun: false, fast: false, interactive: false, appBundle: true);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Build(bool development, bool autoRun, bool fast, bool interactive = true, bool appBundle = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Fail("Stop Play mode before building.", interactive);
                return false;
            }

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                Fail("No scenes in Build Settings. Run 'Snake Apple V2 > Rebuild All UI Scenes' first.", interactive);
                return false;
            }

            ApplyPlayerSettings(fast);

            // Release builds must be signed with the upload keystore: Google Play rejects Unity's debug key.
            string signingError = null;
            var signed = !development && PrepareReleaseSigning(out signingError);
            if (appBundle && !signed)
            {
                Fail(signingError, interactive);
                return false;
            }

            if (!development && !signed)
            {
                Debug.LogWarning("[Build] Release APK signed with the DEBUG key (fine for testing, not for the store): " +
                                 signingError);
            }

            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmm");
            var suffix = fast ? "fast" : development ? "dev" : appBundle ? "play" : "release";
            var versionCode = PlayerSettings.Android.bundleVersionCode;
            var extension = appBundle ? "aab" : "apk";
            var path = Path.Combine(OutputFolder,
                $"SnakeApple_v{PlayerSettings.bundleVersion}-{versionCode}_{suffix}_{stamp}.{extension}");
            Directory.CreateDirectory(OutputFolder);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            EditorUserBuildSettings.buildAppBundle = appBundle;
            var options = BuildOptions.None;
            if (development) options |= BuildOptions.Development;
            if (autoRun) options |= BuildOptions.AutoRunPlayer;

            Debug.Log($"[Build] Android {suffix} -> {path}");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            });

            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                var mb = summary.totalSize / (1024f * 1024f);
                Debug.Log($"[Build] SUCCESS {mb:0.0} MB in {summary.totalTime:mm\\:ss}\n{Path.GetFullPath(path)}");
                if (appBundle)
                {
                    // This code now belongs to the file just built: the next upload needs a higher one.
                    PlayerSettings.Android.bundleVersionCode = versionCode + 1;
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Build] This file uses version code {versionCode}; the next build will use {versionCode + 1}.");
                }

                if (interactive)
                {
                    EditorUtility.RevealInFinder(Path.GetFullPath(path));
                }

                return true;
            }

            Fail($"Build {summary.result}: {summary.totalErrors} error(s). See the Console for details.", interactive);
            return false;
        }

        private static void ApplyPlayerSettings(bool fast)
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Fast: C++ debug configuration and no managed stripping skip the slowest steps of an IL2CPP build.
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,
                fast ? Il2CppCompilerConfiguration.Debug : Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,
                fast ? ManagedStrippingLevel.Disabled : ManagedStrippingLevel.Low);
            ApplyAppIcon();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // Without a custom keystore Unity signs with its debug key, which is fine for test installs.
            // Raise PlayerSettings > Android > Version Code by hand when you need to install over a newer build.
        }

        // Uses the keystore chosen in Project Settings > Player > Android > Publishing Settings. Unity keeps the
        // path and alias there but forgets the passwords when the editor restarts, so empty passwords are taken from
        // SNAKE_KEYSTORE_PASS / SNAKE_KEY_ALIAS_PASS. Never commit the keystore or its passwords.
        private static bool PrepareReleaseSigning(out string error)
        {
            error = null;
            var keystore = PlayerSettings.Android.keystoreName;
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(keystore))
            {
                error = "No upload keystore. Create one in Project Settings > Player > Android > Publishing Settings " +
                        "(Keystore Manager), then build again. Back the keystore file and its passwords up: without " +
                        "them the game can never be updated on Google Play.";
                return false;
            }

            if (!File.Exists(keystore))
            {
                error = $"Keystore file not found: {keystore}";
                return false;
            }

            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            {
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("SNAKE_KEYSTORE_PASS") ?? string.Empty;
            }

            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("SNAKE_KEY_ALIAS_PASS") ?? string.Empty;
            }

            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                error = "Keystore alias or passwords missing. Enter them in Project Settings > Player > Android > " +
                        "Publishing Settings (Unity forgets the passwords after a restart).";
                return false;
            }

            return true;
        }

        // Fills every Android icon slot (adaptive, round, legacy) from the three source images. Missing sources are
        // skipped with a warning so a build never fails just because of the icon.
        private static void ApplyAppIcon()
        {
            var legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(IconLegacy);
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAdaptiveBackground);
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAdaptiveForeground);
            if (legacy == null || background == null || foreground == null)
            {
                Debug.LogWarning("[Build] App icon sources not found in " + IconFolder + "; keeping the current icon.");
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);
            SetIcons(AndroidPlatformIconKind.Adaptive, background, foreground);
            SetIcons(AndroidPlatformIconKind.Round, legacy, null);
            SetIcons(AndroidPlatformIconKind.Legacy, legacy, null);
        }

        private static void SetIcons(PlatformIconKind kind, Texture2D first, Texture2D second)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons)
            {
                // Adaptive icons have two layers (0 = background, 1 = foreground); the others have a single layer.
                // (the slot's required layer count is fixed by Unity, so ask the slot instead of what it holds now).
                icon.SetTextures(icon.maxLayerCount > 1 ? new[] { first, second } : new[] { first });
            }

            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        private static void Fail(string message, bool interactive)
        {
            Debug.LogError("[Build] " + message);
            if (interactive) EditorUtility.DisplayDialog("Build failed", message, "OK");
        }
    }
}
