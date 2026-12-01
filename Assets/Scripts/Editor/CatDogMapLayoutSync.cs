#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatDogTD.EditorTools
{
    [Serializable]
    public class SavedLaneData
    {
        public string laneName;
        public bool isFlyingLane;
        public Color gizmoColor = Color.yellow;
        public List<Vector3> waypoints = new List<Vector3>();
    }

    [Serializable]
    public class SavedMapLayout
    {
        public string sceneName;
        public List<Vector3> towerSpotPositions = new List<Vector3>();
        public List<SavedLaneData> lanes = new List<SavedLaneData>();
    }

    /// <summary>
    /// Automatically saves TowerSpots & Paths to Assets/Data/MapLayouts/<SceneName>_Layout.json
    /// whenever you press Ctrl+S in Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class CatDogMapLayoutSync
    {
        private const string LayoutDir = "Assets/Data/MapLayouts";

        static CatDogMapLayoutSync()
        {
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneSaved += OnSceneSaved;
        }

        private static void OnSceneSaved(Scene scene)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.name)) return;
            // Chỉ tự động sync nếu scene có TowerSpots và Paths
            if (GameObject.Find("TowerSpots") == null || GameObject.Find("Paths") == null) return;

            SaveLayoutFromScene(scene, logToConsole: true);
        }

        [MenuItem("Tools/CatDog TD/6. Sync Current Map Layout (Spots & Paths)")]
        public static void SyncCurrentSceneMenu()
        {
            var scene = SceneManager.GetActiveScene();
            if (SaveLayoutFromScene(scene, logToConsole: true))
            {
                EditorUtility.DisplayDialog(
                    "✅ Đã đồng bộ Layout!",
                    $"Đã lưu toàn bộ vị trí TowerSpot và Đường đi (Paths) của '{scene.name}' vào:\n{GetLayoutPath(scene.name)}\n\nTừ giờ khi chạy lại Scene Builder, layout của bạn sẽ được giữ nguyên!",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Không tìm thấy dữ liệu Map",
                    "Scene hiện tại chưa có object 'TowerSpots' hoặc 'Paths'.",
                    "OK");
            }
        }

        public static string GetLayoutPath(string sceneName) => $"{LayoutDir}/{sceneName}_Layout.json";

        public static bool SaveLayoutFromScene(Scene scene, bool logToConsole)
        {
            var spotsRoot = GameObject.Find("TowerSpots");
            var pathsRoot = GameObject.Find("Paths");
            if (spotsRoot == null || pathsRoot == null) return false;

            var layout = new SavedMapLayout { sceneName = scene.name };

            for (int i = 0; i < spotsRoot.transform.childCount; i++)
            {
                layout.towerSpotPositions.Add(spotsRoot.transform.GetChild(i).position);
            }

            var pathMgr = UnityEngine.Object.FindFirstObjectByType<PathManager>();
            Color[] fallbackColors = { Color.yellow, Color.green, Color.red, Color.cyan, Color.magenta };

            for (int i = 0; i < pathsRoot.transform.childCount; i++)
            {
                Transform laneTf = pathsRoot.transform.GetChild(i);
                bool isFlying = laneTf.name.IndexOf("fly", StringComparison.OrdinalIgnoreCase) >= 0
                             || laneTf.name.IndexOf("bay", StringComparison.OrdinalIgnoreCase) >= 0;
                Color gizmoColor = fallbackColors[i % fallbackColors.Length];

                if (pathMgr != null)
                {
                    // Giữ tên & màu từ PathManager nếu có
                    var so = new SerializedObject(pathMgr);
                    var lanesProp = so.FindProperty("lanes");
                    if (lanesProp != null && i < lanesProp.arraySize)
                    {
                        var elem = lanesProp.GetArrayElementAtIndex(i);
                        var flyProp = elem.FindPropertyRelative("isFlyingLane");
                        var colProp = elem.FindPropertyRelative("gizmoColor");
                        if (flyProp != null) isFlying = flyProp.boolValue;
                        if (colProp != null) gizmoColor = colProp.colorValue;
                    }
                }

                var laneData = new SavedLaneData
                {
                    laneName = laneTf.name,
                    isFlyingLane = isFlying,
                    gizmoColor = gizmoColor
                };

                for (int w = 0; w < laneTf.childCount; w++)
                {
                    laneData.waypoints.Add(laneTf.GetChild(w).position);
                }
                layout.lanes.Add(laneData);
            }

            if (!Directory.Exists(LayoutDir))
                Directory.CreateDirectory(LayoutDir);

            string path = GetLayoutPath(scene.name);
            File.WriteAllText(path, JsonUtility.ToJson(layout, true));
            AssetDatabase.ImportAsset(path);

            if (logToConsole)
            {
                Debug.Log($"[MapLayoutSync] ✅ Tự động lưu {layout.towerSpotPositions.Count} TowerSpots & {layout.lanes.Count} Lanes vào {path}");
            }
            return true;
        }

        public static bool TryLoadLayout(string sceneName, out SavedMapLayout layout)
        {
            layout = null;
            string path = GetLayoutPath(sceneName);
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path);
                layout = JsonUtility.FromJson<SavedMapLayout>(json);
                return layout != null && layout.towerSpotPositions != null && layout.lanes != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MapLayoutSync] Không đọc được {path}: {e.Message}");
                return false;
            }
        }
    }
}
#endif
