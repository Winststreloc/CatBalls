#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SatisfyRings.Editor
{
    public static class SatisfyRingsSetup
    {
        private const string ProductName = "CatBalls";
        private const string BundleId = "com.cats.balls";
        private const string Version = "0.1.0";
        private const int BuildNumber = 10; // Must grow with every store upload.

        [MenuItem("CatBalls/Setup Mobile Settings (iOS & Android)")]
        public static void ConfigureMobileSettings()
        {
            ConfigureMobileSettingsSilent();
            EditorUtility.DisplayDialog(
                ProductName,
                $"Настройки iOS и Android сохранены:\n{ProductName}\n{BundleId}\nИконки приложения подключены.",
                "OK"
            );
        }

        [MenuItem("CatBalls/Build Android APK")]
        public static void BuildAndroidApk() => BuildAndroid(appBundle: false);

        [MenuItem("CatBalls/Build Android App Bundle (Google Play)")]
        public static void BuildAndroidAppBundle() => BuildAndroid(appBundle: true);

        private static void BuildAndroid(bool appBundle)
        {
            ConfigureMobileSettingsSilent();
            EditorUserBuildSettings.buildAppBundle = appBundle;
            System.IO.Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = $"Builds/CatBalls-{Version}.{(appBundle ? "aab" : "apk")}",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[CatBalls Build] Result: {report.summary.result}, Errors: {report.summary.totalErrors}, Size: {report.summary.totalSize} bytes");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new BuildFailedException("CatBalls Android build did not succeed.");
        }

        public static void ConfigureMobileSettingsSilent()
        {
            PlayerSettings.companyName = "SatisfyStudio";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = BuildNumber;
            PlayerSettings.iOS.buildNumber = BuildNumber.ToString();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
            var icon = LoadIcon("Assets/Resources/Art/app_icon.png");
            var background = LoadIcon("Assets/AppIcons/adaptive_background.png");
            var foreground = LoadIcon("Assets/AppIcons/adaptive_foreground.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            SetPlatformIcons(NamedBuildTarget.iOS, icon, background, foreground);
            SetPlatformIcons(NamedBuildTarget.Android, icon, background, foreground);
            EnsureCrispUiTextures();
            EnsureMemeAudioSettings();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureMemeAudioSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio/Memes" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter ai) continue;
                bool isBgm = path.Contains("bgm_");
                bool dirty = false;
                if (!ai.forceToMono) { ai.forceToMono = true; dirty = true; }
                var def = ai.defaultSampleSettings;
                var targetLoad = isBgm ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (def.loadType != targetLoad || def.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    def.loadType = targetLoad;
                    def.compressionFormat = AudioCompressionFormat.Vorbis;
                    def.quality = isBgm ? 0.55f : 0.75f;
                    ai.defaultSampleSettings = def;
                    dirty = true;
                }
                if (dirty) ai.SaveAndReimport();
            }
        }

        private static void EnsureCrispUiTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art/UI" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                bool dirty = false;
                if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        private static Texture2D LoadIcon(string path) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new BuildFailedException($"Missing icon: {path}");

        private static void SetPlatformIcons(NamedBuildTarget target, Texture2D icon, Texture2D background, Texture2D foreground)
        {
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var slots = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var slot in slots)
                {
                    if (slot.width != slot.height) continue; // Android TV banners are separate from launcher icons.
                    if (slot.maxLayerCount == 1)
                        slot.SetTexture(icon);
                    else
                    {
                        slot.SetTexture(background, 0);
                        slot.SetTexture(foreground, 1);
                    }
                }
                PlayerSettings.SetPlatformIcons(target, kind, slots);
            }
        }

        [MenuItem("CatBalls/Open Main Scene")]
        public static void OpenMainScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        }

        [MenuItem("CatBalls/Reset Progress & Coins")]
        public static void ResetProgress()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            EditorUtility.DisplayDialog(ProductName, "Прогресс, рекорд и лапки сброшены!", "OK");
        }
    }
}
#endif
