#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// 1-click Android APK exporter for mobile testing.
    /// Menu: Tools -> CatDog TD -> 7. Build Android APK (Mobile Test)
    /// </summary>
    public static class CatDogAndroidBuilder
    {
        private static List<string> GetMobileTestScenes()
        {
            var scenes = new List<string>();
            AddSceneIfPresent(scenes, "Lobby");
            AddSceneIfPresent(scenes, "WorldMap");
            for (int i = 1; i <= 7; i++) AddSceneIfPresent(scenes, $"Level{i}");
            for (int i = 1; i <= 40; i++) AddSceneIfPresent(scenes, $"CampaignLevel{i:00}");
            return scenes;
        }

        private static void AddSceneIfPresent(List<string> scenes, string sceneName)
        {
            string path = $"Assets/Scenes/{sceneName}.unity";
            if (File.Exists(path)) scenes.Add(path);
        }

        /// <summary>Batch-mode entry point used to make a repeatable mobile test APK.</summary>
        public static void BuildAndroidApkBatch()
        {
            var scenes = GetMobileTestScenes();
            if (scenes.Count == 0)
                throw new BuildFailedException("No test scenes found under Assets/Scenes.");

            PlayerSettings.companyName = "CatDogTD";
            PlayerSettings.productName = "CatDog Tower Defense";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.catdogtd.towerdefense");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorBuildSettings.scenes = scenes.ConvertAll(s => new EditorBuildSettingsScene(s, true)).ToArray();

            string outputPath = Path.GetFullPath("Builds/CatDogTD_Test.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed: {report.summary.result}. See the Unity build log.");

            Debug.Log($"Android test APK created: {outputPath} ({report.summary.totalSize} bytes)");
        }

        [MenuItem("Tools/CatDog TD/7. Build Android APK (Mobile Test)")]
        public static void BuildAndroidApk()
        {
            // 1. Kiểm tra Android Build Support đã cài chưa
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Chưa cài Android Build Support",
                    "Unity Editor hiện tại chưa có module Android.\n\n" +
                    "Cách cài:\n" +
                    "1. Mở Unity Hub -> Installs\n" +
                    "2. Bấm bánh răng ở bản Unity 6.6 -> Add Modules\n" +
                    "3. Tick chọn 'Android Build Support' (kèm OpenJDK & Android SDK/NDK)\n" +
                    "4. Cài xong mở lại Unity rồi chạy lại menu này!",
                    "OK");
                return;
            }

            // 2. Include lobby, world map, all legacy levels, and the full campaign.
            var scenes = GetMobileTestScenes();

            if (scenes.Count == 0)
            {
                EditorUtility.DisplayDialog("Thiếu Scene", "Không tìm thấy scene nào trong Assets/Scenes!", "OK");
                return;
            }

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (string s in scenes)
            {
                buildScenes.Add(new EditorBuildSettingsScene(s, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            // 3. Cấu hình chuẩn Mobile Landscape
            PlayerSettings.companyName = "CatDogTD";
            PlayerSettings.productName = "CatDog Tower Defense";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.catdogtd.towerdefense");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // ARM64 + IL2CPP chuẩn điện thoại Android hiện đại (hoặc Mono nếu muốn build nhanh test)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // 4. Chọn nơi lưu file APK
            string defaultDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            if (!Directory.Exists(defaultDir)) Directory.CreateDirectory(defaultDir);

            string apkPath = EditorUtility.SaveFilePanel(
                "Lưu file APK để cài lên điện thoại",
                defaultDir,
                "CatDogTD_Test.apk",
                "apk");

            if (string.IsNullOrEmpty(apkPath)) return;

            // Chuyển sang Android target nếu đang ở PC
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            // 5. Build APK
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(apkPath);
                EditorUtility.DisplayDialog(
                    "✅ Xuất APK thành công!",
                    $"File APK đã tạo tại:\n{apkPath}\n\n" +
                    "Cách cài lên điện thoại Android:\n" +
                    "• Cách 1: Gửi file .apk qua Zalo/Drive/cáp USB vào điện thoại, bấm vào file để cài.\n" +
                    "• Cách 2: Cắm cáp USB bật 'USB Debugging', vào File -> Build And Run để cài thẳng.",
                    "Tuyệt vời!");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "❌ Build APK thất bại",
                    $"Lỗi: {report.summary.result}\nXem chi tiết lỗi màu đỏ ở cửa sổ Console.",
                    "OK");
            }
        }
    }
}
#endif
