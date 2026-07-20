#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace SigiriyaRun.Editor
{
    public static class AndroidApkBuilder
    {
        private const string MainScenePath = "Assets/Scenes/SigiriyaPrototype.unity";
        private const string AppIconPath = "Assets/Textures/AppIcon_SigiriyaRun.png";
        private const string BuildsFolder = "Builds";
        private const string ApkFileName = "SigiriyaRun.apk";

        [MenuItem("Sigiriya Run/Android/Apply Game App Icon")]
        public static void ApplyAppIconMenu()
        {
            if (ApplyAppIcon())
            {
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog(
                    "App Icon Applied!",
                    "Sigiriya Run app icon (AppIcon_SigiriyaRun.png) has been applied as the Default & Android App Icon!",
                    "Awesome!"
                );
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Icon Missing",
                    $"Could not find '{AppIconPath}'. Make sure the icon PNG exists in Assets/Textures/.",
                    "OK"
                );
            }
        }

        [MenuItem("Sigiriya Run/Android/1. Configure Android Settings")]
        public static void ConfigureAndroidSettingsMenu()
        {
            ConfigureAndroidSettings(showDialog: true);
        }

        [MenuItem("Sigiriya Run/Android/2. Build Android APK (SigiriyaRun.apk)")]
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Android Build Support Missing",
                    "Android Build Support is not installed for this Unity version yet!\n\n" +
                    "How to install (2 minutes):\n" +
                    "1. Open Unity Hub -> Installs\n" +
                    "2. Click the Gear Icon next to Unity 6000.7.1f1 -> Add Modules\n" +
                    "3. Check 'Android Build Support' AND expand it to check:\n" +
                    "   • OpenJDK\n" +
                    "   • Android SDK & NDK Tools\n" +
                    "4. Click Continue / Install and restart Unity.\n\n" +
                    "Then click 'Sigiriya Run -> Android -> 2. Build Android APK' again!",
                    "Got it!"
                );
                return;
            }

            if (!File.Exists(MainScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Main Scene Missing",
                    $"Could not find '{MainScenePath}'.\n\nRun 'Sigiriya Run -> Rebuild Full Realistic Game (World + Character)' first!",
                    "OK"
                );
                return;
            }

            ConfigureAndroidSettings(showDialog: false);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    EditorUtility.DisplayDialog("Switch Failed", "Failed to switch active build target to Android.", "OK");
                    return;
                }
            }

            if (!Directory.Exists(BuildsFolder))
            {
                Directory.CreateDirectory(BuildsFolder);
            }

            string apkPath = Path.Combine(BuildsFolder, ApkFileName);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded && File.Exists(apkPath))
            {
                float mb = new FileInfo(apkPath).Length / (1024f * 1024f);
                EditorUtility.RevealInFinder(Path.GetFullPath(apkPath));
                EditorUtility.DisplayDialog(
                    "APK Built Successfully!",
                    $"SigiriyaRun.apk is ready for your Android phone!\n\n" +
                    $"Location: {Path.GetFullPath(apkPath)}\n" +
                    $"Size: {mb:0.1f} MB\n\n" +
                    "Copy it to your phone (USB / Google Drive / WhatsApp), tap it, allow 'Install unknown apps', and play!",
                    "Awesome!"
                );
            }
            else if (summary.result == BuildResult.Succeeded && !File.Exists(apkPath))
            {
                EditorUtility.DisplayDialog(
                    "Restart Unity Required!",
                    "Unity reported 'Build Finished' WITHOUT creating SigiriyaRun.apk!\n\n" +
                    "This happens when Android Build Support was installed while Unity was already open.\n\n" +
                    "Fix:\n" +
                    "1. CLOSE Unity completely (File -> Exit).\n" +
                    "2. Re-open 'sigiriya run' from Unity Hub.\n" +
                    "3. Click 'Sigiriya Run -> Android -> 2. Build Android APK' again!",
                    "Got it!"
                );
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "APK Build Failed",
                    $"Build ended with result: {summary.result}\nErrors: {summary.totalErrors}\n\nCheck the Unity Console for details.",
                    "OK"
                );
            }
        }

        private static void ConfigureAndroidSettings(bool showDialog)
        {
            // Ensure SigiriyaPrototype.unity is Scene 0 (not blank SampleScene.unity!)
            if (File.Exists(MainScenePath))
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(MainScenePath, true)
                };
            }

            PlayerSettings.companyName = "SigiriyaStudios";
            PlayerSettings.productName = "Sigiriya Run";
            PlayerSettings.bundleVersion = "1.1";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sigiriyastudios.sigiriyarun");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Universal APK: supports BOTH 32-bit (ARMv7) and 64-bit (ARM64) Android phones!
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34; // Android 14 (universal compatibility)
            PlayerSettings.Android.bundleVersionCode = 2;

            // Prioritize OpenGLES3 alongside Vulkan so older & budget Android GPUs work smoothly
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });

            // Build direct installable .apk (not Play Store .aab)
            EditorUserBuildSettings.buildAppBundle = false;

            bool iconApplied = ApplyAppIcon();

            AssetDatabase.SaveAssets();

            if (showDialog)
            {
                string iconLine = iconApplied
                    ? "• App Icon: AppIcon_SigiriyaRun.png Applied!\n"
                    : "• App Icon: Not found in Assets/Textures/\n";
                EditorUtility.DisplayDialog(
                    "Android Settings Configured!",
                    "Sigiriya Run is now configured for Android:\n\n" +
                    "• Main Scene: SigiriyaPrototype.unity (Scene 0)\n" +
                    iconLine +
                    "• Orientation: Portrait\n" +
                    "• Package: com.sigiriyastudios.sigiriyarun\n" +
                    "• Architecture: Universal ARMv7 + ARM64 (32-bit & 64-bit phones!)\n" +
                    "• Android SDK: Min 8.0 (API 26) / Target 14 (API 34)\n" +
                    "• Graphics: OpenGLES3 + Vulkan\n" +
                    "• Output: Installable .APK\n" +
                    "• Runtime: 60 FPS & Screen Stay-Awake enabled!",
                    "Great!"
                );
            }
        }

        private static bool ApplyAppIcon()
        {
            if (!File.Exists(AppIconPath))
                return false;

            TextureImporter importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (icon == null)
                return false;

            // Apply as Default icon
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // Apply across all required Android icon slots (6 expected in Unity 6.7)
            int[] androidSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Any);
            if (androidSizes != null && androidSizes.Length > 0)
            {
                Texture2D[] androidIcons = new Texture2D[androidSizes.Length];
                for (int i = 0; i < androidIcons.Length; i++)
                {
                    androidIcons[i] = icon;
                }
                PlayerSettings.SetIcons(NamedBuildTarget.Android, androidIcons, IconKind.Any);
            }
            return true;
        }
    }
}
#endif
