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
    /// Full-game Android APK exporter.
    /// Menu: Tools -> CatDog TD -> Xuất file APK
    /// </summary>
    public static class CatDogAndroidBuilder
    {
        private const int FullGameSceneCount = 49;

        private static bool TryGetFullGameScenes(out List<string> scenes, out string error)
        {
            scenes = new List<string>();
            var missingScenes = new List<string>();
            var sceneNames = new List<string> { "Lobby", "WorldMap" };
            for (int i = 1; i <= 7; i++) sceneNames.Add($"Level{i}");
            for (int i = 1; i <= 40; i++) sceneNames.Add($"CampaignLevel{i:00}");

            foreach (string sceneName in sceneNames)
            {
                string path = $"Assets/Scenes/{sceneName}.unity";
                string absolutePath = Path.Combine(Application.dataPath, "Scenes", $"{sceneName}.unity");
                if (File.Exists(absolutePath))
                    scenes.Add(path);
                else
                    missingScenes.Add(path);
            }

            if (missingScenes.Count > 0 || scenes.Count != FullGameSceneCount)
            {
                error = "Xuất APK đầy đủ cần đủ 49 scene. Không tìm thấy:\n" +
                    (missingScenes.Count > 0 ? string.Join("\n", missingScenes) : "Số scene không đúng.");
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool TryCheckAndroidSupport(out string error)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                error = "Unity chưa cài Android Build Support. Mở Unity Hub > Installs > Add modules, " +
                    "rồi cài Android Build Support cùng Android SDK & NDK Tools và OpenJDK.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool TrySwitchToAndroid(out string error)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                error = "Không chuyển được Unity sang Android Build Target. Kiểm tra Android Build Support.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static void ConfigureAndroidBuild(List<string> scenes)
        {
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
        }

        private static BuildReport BuildFullGameApk(string apkPath, List<string> scenes)
        {
            ConfigureAndroidBuild(scenes);
            string outputDirectory = Path.GetDirectoryName(apkPath);
            if (!string.IsNullOrEmpty(outputDirectory))
                Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            return BuildPipeline.BuildPlayer(options);
        }

        private static bool TryValidateApk(BuildReport report, string apkPath, out string error)
        {
            if (report.summary.result != BuildResult.Succeeded)
            {
                error = $"Unity build result: {report.summary.result}; errors: {report.summary.totalErrors}.";
                return false;
            }

            if (!File.Exists(apkPath) || new FileInfo(apkPath).Length == 0)
            {
                error = "Unity reported success, but the APK is missing or empty.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        /// <summary>Batch-mode entry point for repeatable full-game APK builds.</summary>
        public static void BuildAndroidApkBatch()
        {
            if (!TryGetFullGameScenes(out List<string> scenes, out string error))
                throw new BuildFailedException(error);
            if (!TryCheckAndroidSupport(out error) || !TrySwitchToAndroid(out error))
                throw new BuildFailedException(error);

            string projectDirectory = Directory.GetParent(Application.dataPath).FullName;
            string outputPath = Path.Combine(projectDirectory, "Builds", "CatDogTD.apk");
            BuildReport report = BuildFullGameApk(outputPath, scenes);
            if (!TryValidateApk(report, outputPath, out error))
                throw new BuildFailedException(error);

            Debug.Log($"Full-game APK created: {outputPath} ({report.summary.totalSize} bytes, {scenes.Count} scenes).");
        }

        [MenuItem("Tools/CatDog TD/Xuất file APK")]
        public static void BuildAndroidApk()
        {
            if (!TryCheckAndroidSupport(out string error))
            {
                Debug.LogError(error);
                EditorUtility.DisplayDialog("Thiếu Android Build Support", error, "OK");
                return;
            }

            if (!TryGetFullGameScenes(out List<string> scenes, out error))
            {
                Debug.LogError(error);
                EditorUtility.DisplayDialog("Thiếu scene", error, "OK");
                return;
            }

            string defaultDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            Directory.CreateDirectory(defaultDir);
            string apkPath = EditorUtility.SaveFilePanel(
                "Lưu APK đầy đủ",
                defaultDir,
                "CatDogTD.apk",
                "apk");
            if (string.IsNullOrEmpty(apkPath))
                return;

            if (!TrySwitchToAndroid(out error))
            {
                Debug.LogError(error);
                EditorUtility.DisplayDialog("Không chuyển được sang Android", error, "OK");
                return;
            }

            BuildReport report = BuildFullGameApk(apkPath, scenes);
            if (TryValidateApk(report, apkPath, out error))
            {
                EditorUtility.RevealInFinder(apkPath);
                EditorUtility.DisplayDialog(
                    "Xuất APK thành công",
                    $"Đã tạo APK đầy đủ ({scenes.Count} scene):\n{apkPath}\n\n" +
                    "Cách cài lên điện thoại Android:\n" +
                    "Chép file APK vào điện thoại rồi mở để cài.",
                    "OK");
            }
            else
            {
                Debug.LogError(error);
                EditorUtility.DisplayDialog(
                    "Xuất APK thất bại",
                    $"{error}\nXem thêm chi tiết trong Unity Console.",
                    "OK");
            }
        }
    }
}
#endif
