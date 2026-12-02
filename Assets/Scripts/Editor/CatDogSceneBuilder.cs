#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// One-click scene builder: map thực, 18 TowerSpots đúng SVG-coords,
    /// 4 lanes (3 đường bộ + 1 đường bay), UI hoàn chỉnh KHÔNG dùng TMP.
    /// Unity World: worldX = (svgX - 836)/100, worldY = (470.5 - svgY)/100
    /// </summary>
    public static class CatDogSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Level1.unity";
        private const string MapPngPath = "Assets/Art/Map/Emerald_Fortress_Map.png";
        private const string Scene2Path = "Assets/Scenes/Level2.unity";
        private const string Map2PngPath = "Assets/Art/Map/Map2_Citadel_Wide.png";

        // ──────────────────────────────────────────────
        //  Level 2 Wide Map (2800x1575 @ 100 PPU = 28.0 x 15.75 world units)
        //  u: 0..1 (trái->phải), v: 0..1 (trên->dưới)
        // ──────────────────────────────────────────────
        private static Vector3 Uv2World(float u, float v)
        {
            return new Vector3((u - 0.5f) * 28.0f, (0.5f - v) * 15.75f, 0f);
        }

        private static readonly Vector3[] Level2SpotPositions = new Vector3[]
        {
            Uv2World(0.295f, 0.245f), // 1  - bệ đá trên-trái
            Uv2World(0.445f, 0.275f), // 2  - bệ đá trên-giữa trái
            Uv2World(0.555f, 0.235f), // 3  - bệ đá trên-giữa phải
            Uv2World(0.705f, 0.245f), // 4  - bệ đá trên-phải
            Uv2World(0.215f, 0.375f), // 5  - bệ đá khúc cua trái
            Uv2World(0.460f, 0.375f), // 6  - bệ đá giữa-trên
            Uv2World(0.505f, 0.455f), // 7  - bệ đá giữa
            Uv2World(0.825f, 0.355f), // 8  - bệ đá mép phải trên
            Uv2World(0.785f, 0.435f), // 9  - bệ đá khúc cua phải
            Uv2World(0.175f, 0.485f), // 10 - bệ đá mép trái giữa
            Uv2World(0.455f, 0.545f), // 11 - bệ đá cầu trái-giữa
            Uv2World(0.435f, 0.615f), // 12 - bệ đá trước ngã ba trái
            Uv2World(0.585f, 0.585f), // 13 - bệ đá giữa-phải
            Uv2World(0.720f, 0.625f), // 14 - bệ đá khúc cua phải dưới
            Uv2World(0.275f, 0.635f), // 15 - bệ đá gần cầu dưới trái
            Uv2World(0.365f, 0.745f), // 16 - bệ đá sát thành trái
            Uv2World(0.630f, 0.745f), // 17 - bệ đá sát thành phải
        };

        private static readonly Vector3[] Level2NorthLane = new Vector3[]
        {
            Uv2World(0.505f, 0.160f),
            Uv2World(0.495f, 0.260f),
            Uv2World(0.535f, 0.360f),
            Uv2World(0.565f, 0.440f),
            Uv2World(0.525f, 0.530f),
            Uv2World(0.485f, 0.600f),
            Uv2World(0.500f, 0.680f),
        };

        private static readonly Vector3[] Level2WestLane = new Vector3[]
        {
            Uv2World(0.160f, 0.210f),
            Uv2World(0.280f, 0.290f),
            Uv2World(0.310f, 0.380f),
            Uv2World(0.210f, 0.440f),
            Uv2World(0.140f, 0.560f),
            Uv2World(0.190f, 0.680f),
            Uv2World(0.330f, 0.670f),
            Uv2World(0.430f, 0.640f),
            Uv2World(0.500f, 0.680f),
        };

        private static readonly Vector3[] Level2EastLane = new Vector3[]
        {
            Uv2World(0.855f, 0.220f),
            Uv2World(0.760f, 0.290f),
            Uv2World(0.710f, 0.380f),
            Uv2World(0.780f, 0.490f),
            Uv2World(0.850f, 0.620f),
            Uv2World(0.770f, 0.720f),
            Uv2World(0.640f, 0.660f),
            Uv2World(0.560f, 0.640f),
            Uv2World(0.500f, 0.680f),
        };

        private static readonly Vector3[] Level2FlyingLane = new Vector3[]
        {
            Uv2World(0.855f, 0.220f),
            Uv2World(0.520f, 0.450f),
            Uv2World(0.500f, 0.680f),
        };

        // ──────────────────────────────────────────────
        //  18 Tower Spots (SVG cx,cy → Unity world)
        // ──────────────────────────────────────────────
        private static readonly Vector3[] SpotPositions = new Vector3[]
        {
            new Vector3(-2.56f,  3.56f, 0f),   //  1  cx=580, cy=115
            new Vector3(-0.76f,  3.59f, 0f),   //  2  cx=760, cy=112
            new Vector3(-4.16f,  2.61f, 0f),   //  3  cx=420, cy=210
            new Vector3( 0.14f,  2.41f, 0f),   //  4  cx=850, cy=230
            new Vector3( 2.64f,  2.49f, 0f),   //  5  cx=1100,cy=222
            new Vector3( 4.24f,  2.34f, 0f),   //  6  cx=1260,cy=237
            new Vector3(-3.66f,  1.05f, 0f),   //  7  cx=470, cy=366
            new Vector3(-2.26f,  0.81f, 0f),   //  8  cx=610, cy=390
            new Vector3( 2.04f,  0.89f, 0f),   //  9  cx=1040,cy=382
            new Vector3( 1.14f, -0.30f, 0f),   // 10  cx=950, cy=500
            new Vector3(-3.71f, -0.55f, 0f),   // 11  cx=465, cy=525
            new Vector3( 2.84f, -0.78f, 0f),   // 12  cx=1120,cy=548
            new Vector3( 4.24f, -0.88f, 0f),   // 13  cx=1260,cy=558
            new Vector3( 2.09f, -2.05f, 0f),   // 14  cx=1045,cy=675
            new Vector3( 4.24f, -2.40f, 0f),   // 15  cx=1260,cy=710
            new Vector3(-3.86f, -2.20f, 0f),   // 16  cx=450, cy=690
            new Vector3(-2.96f, -1.80f, 0f),   // 17  cx=540, cy=650
            new Vector3(-0.86f, -2.80f, 0f),   // 18  cx=750, cy=750
        };

        // ──────────────────────────────────────────────
        //  Lane waypoints (SVG → Unity, same formula)
        // ──────────────────────────────────────────────
        // Base/End gate ≈ Unity (5.81, -0.37)
        private static readonly Vector3 BaseGate = new Vector3(5.81f, -0.37f, 0f);

        private static readonly Vector3[] TopLane = new Vector3[]
        {
            new Vector3(-6.59f,  3.60f, 0f),   // M177,111
            new Vector3(-5.44f,  3.29f, 0f),   // 292,142
            new Vector3(-3.61f,  2.97f, 0f),   // 475,174
            new Vector3(-1.46f,  2.51f, 0f),   // 690,220
            new Vector3( 0.86f,  1.98f, 0f),   // 922,273
            new Vector3( 3.48f,  1.52f, 0f),   // 1184,319
            new Vector3( 5.25f,  0.83f, 0f),   // 1361,388
            new Vector3( 5.81f, -0.37f, 0f),   // 1417,489 ← gate
        };

        private static readonly Vector3[] MiddleLane = new Vector3[]
        {
            new Vector3(-7.57f,  0.98f, 0f),   // M79,373
            new Vector3(-6.24f,  0.56f, 0f),   // 212,415
            new Vector3(-3.79f,  0.30f, 0f),   // 457,441
            new Vector3(-1.23f,  0.36f, 0f),   // 713,435
            new Vector3( 1.66f,  0.47f, 0f),   // 1002,424
            new Vector3( 4.18f,  0.40f, 0f),   // 1254,431
            new Vector3( 5.79f, -0.37f, 0f),   // 1415,507 ← gate
        };

        private static readonly Vector3[] BottomLane = new Vector3[]
        {
            new Vector3(-7.08f, -2.77f, 0f),   // M128,747
            new Vector3(-5.33f, -2.96f, 0f),   // 303,766
            new Vector3(-3.10f, -2.83f, 0f),   // 526,753
            new Vector3(-1.03f, -2.54f, 0f),   // 733,724
            new Vector3( 1.18f, -2.68f, 0f),   // 954,738
            new Vector3( 3.54f, -2.48f, 0f),   // 1190,718
            new Vector3( 5.36f, -1.53f, 0f),   // 1372,623
            new Vector3( 5.81f, -0.37f, 0f),   // 1419,532 ← gate
        };

        private static readonly Vector3[] FlyingLane = new Vector3[]
        {
            new Vector3(-7.57f,  3.60f, 0f),   // spawn góc trên trái
            new Vector3( 0.00f,  0.20f, 0f),   // giữa bản đồ
            new Vector3( 5.81f, -0.37f, 0f),   // ← gate
        };

        // ──────────────────────────────────────────────
        [MenuItem("Tools/CatDog TD/2. Create Complete Playable Scene")]
        public static void CreatePlayableScene()
        {
            if (!CheckRequiredAssets()) return;

            if (System.IO.File.Exists(ScenePath))
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    "Scene Level1 đã tồn tại",
                    "Bạn muốn giữ nguyên Map, Đường đi (Paths) và Ô đặt tháp (TowerSpots) bạn đã chỉnh sửa không?",
                    "Giữ nguyên Map/Đường/Tháp (Khuyên dùng)",
                    "Hủy",
                    "Xóa hết & Tạo mới từ đầu");

                if (choice == 1) return; // Cancel
                if (choice == 0)
                {
                    UpdateScenePreserveMap();
                    return;
                }
            }

            CreateFreshScene();
        }

        [MenuItem("Tools/CatDog TD/2B. Update Scene (Keep Map, Paths & Spots)")]
        public static void UpdateScenePreserveMap()
        {
            if (!CheckRequiredAssets()) return;

            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool hasMapContent = GameObject.Find("Paths") != null || GameObject.Find("TowerSpots") != null;
            if (!hasMapContent && activeScene.path != ScenePath && System.IO.File.Exists(ScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                }
                else
                {
                    return;
                }
            }

            LoadSceneAssets(out var towerPrefab, out var spotPrefabGo, out var enemyPrefab, out var waveData,
                out var archerData, out var mageData, out var stoneData, out var knightData, out var mapSprite);

            if (towerPrefab == null || spotPrefabGo == null || enemyPrefab == null || waveData == null)
            {
                EditorUtility.DisplayDialog("Thiếu Asset", "Không load được Prefab/Data. Chạy lại 'Tools → 1. Auto-Build' trước!", "OK");
                return;
            }

            // 1. Camera (giữ nguyên nếu đã có)
            var mobCam = UnityEngine.Object.FindFirstObjectByType<MobileCameraController>();
            if (mobCam == null)
            {
                var cam = Camera.main;
                GameObject camGo = cam != null ? cam.gameObject : new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                if (cam == null)
                {
                    cam = camGo.AddComponent<Camera>();
                    cam.orthographic = true;
                    cam.orthographicSize = 4.705f;
                    cam.backgroundColor = new Color(0.18f, 0.34f, 0.22f, 1f);
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    camGo.transform.position = new Vector3(0f, 0f, -10f);
                }
                if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
                mobCam = camGo.AddComponent<MobileCameraController>();
                ConfigureMobileCamera(mobCam);
            }

            // 2. EventSystem (luôn làm mới để đảm bảo nút UI nhận click trên Unity 6)
            var oldES = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (oldES != null) UnityEngine.Object.DestroyImmediate(oldES.gameObject);
            CreateEventSystem();

            // 3. Map (giữ nguyên nếu đã có)
            if (GameObject.Find("Map_DropYourSvgHere") == null)
            {
                CreateMapObject(mapSprite);
            }

            // 4. Paths (giữ nguyên hoàn toàn nếu đã có)
            var pathsGo = GameObject.Find("Paths");
            Transform topRoot = null, midRoot = null, botRoot = null, flyRoot = null;
            if (pathsGo == null)
            {
                pathsGo = new GameObject("Paths");
                topRoot = CreateWaypointLine(pathsGo.transform, "Lane_Top", TopLane);
                midRoot = CreateWaypointLine(pathsGo.transform, "Lane_Middle", MiddleLane);
                botRoot = CreateWaypointLine(pathsGo.transform, "Lane_Bottom", BottomLane);
                flyRoot = CreateWaypointLine(pathsGo.transform, "Lane_Flying", FlyingLane);
            }

            // 5. TowerSpots (giữ nguyên hoàn toàn nếu đã có)
            if (GameObject.Find("TowerSpots") == null)
            {
                CreateDefaultTowerSpots(spotPrefabGo);
            }

            // 6. Rebuild HUD_Canvas để cập nhật UI mới nhất
            var oldCanvas = GameObject.Find("HUD_Canvas");
            if (oldCanvas != null) UnityEngine.Object.DestroyImmediate(oldCanvas);
            var towerUI = BuildCompleteCanvas(archerData, mageData, stoneData, knightData, out _);

            // 7. GameManagers (giữ nguyên PathManager.lanes nếu đã có)
            var mgrGo = GameObject.Find("GameManagers");
            if (mgrGo == null) mgrGo = new GameObject("GameManagers");

            if (mgrGo.GetComponent<GameManager>() == null) mgrGo.AddComponent<GameManager>();

            var pathMgr = mgrGo.GetComponent<PathManager>();
            if (pathMgr == null)
            {
                pathMgr = mgrGo.AddComponent<PathManager>();
                if (topRoot != null)
                {
                    pathMgr.SetLanes(new List<PathManager.Lane>
                    {
                        new PathManager.Lane { laneName = "Đường Trên", isFlyingLane = false, waypointsRoot = topRoot, gizmoColor = Color.yellow },
                        new PathManager.Lane { laneName = "Đường Giữa", isFlyingLane = false, waypointsRoot = midRoot, gizmoColor = Color.green },
                        new PathManager.Lane { laneName = "Đường Dưới", isFlyingLane = false, waypointsRoot = botRoot, gizmoColor = Color.red },
                        new PathManager.Lane { laneName = "Đường Bay",  isFlyingLane = true,  waypointsRoot = flyRoot, gizmoColor = Color.cyan },
                    });
                }
                else
                {
                    // Re-link các lane con có sẵn trong Paths
                    var existingLanes = new List<PathManager.Lane>();
                    Color[] colors = { Color.yellow, Color.green, Color.red, Color.cyan, Color.magenta };
                    for (int i = 0; i < pathsGo.transform.childCount; i++)
                    {
                        Transform child = pathsGo.transform.GetChild(i);
                        bool isFly = child.name.IndexOf("fly", StringComparison.OrdinalIgnoreCase) >= 0
                                  || child.name.IndexOf("bay", StringComparison.OrdinalIgnoreCase) >= 0;
                        existingLanes.Add(new PathManager.Lane
                        {
                            laneName = child.name,
                            isFlyingLane = isFly,
                            waypointsRoot = child,
                            gizmoColor = colors[i % colors.Length]
                        });
                    }
                    pathMgr.SetLanes(existingLanes);
                }
                EditorUtility.SetDirty(pathMgr);
            }

            bool isLevel2 = activeScene.name == "Level2" || activeScene.path.EndsWith("Level2.unity");
            WaveData targetWaveData = activeScene.name == "Level1"
                ? AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level1_Waves.asset")
                : isLevel2
                    ? AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level2_Waves.asset")
                    : TryGetCampaignLevelNumber(activeScene.name, out int campaignLevel)
                        ? AssetDatabase.LoadAssetAtPath<WaveData>(
                            $"Assets/Resources/CampaignWaves/CampaignLevel{campaignLevel:D2}_Waves.asset")
                        : null;
            if (targetWaveData == null)
            {
                EditorUtility.DisplayDialog("Thiếu WaveData", $"Không có dữ liệu wave riêng cho {activeScene.name}.", "OK");
                return;
            }

            var spawner = mgrGo.GetComponent<WaveSpawner>() ?? mgrGo.AddComponent<WaveSpawner>();
            var spawnerSO = new SerializedObject(spawner);
            SetRef(spawnerSO, "waveConfig", targetWaveData);
            SetRef(spawnerSO, "enemyPrefab", enemyPrefab);
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();

            var selMgr = mgrGo.GetComponent<TowerSelectionManager>() ?? mgrGo.AddComponent<TowerSelectionManager>();
            var selSO = new SerializedObject(selMgr);
            SetRef(selSO, "towerPrefab", towerPrefab);
            SetRef(selSO, "cameraController", mobCam);
            SetRef(selSO, "towerUI", towerUI);
            selSO.ApplyModifiedPropertiesWithoutUndo();

            string defaultNextScene = isLevel2 ? "" : "Level2";
            var gmComp = mgrGo.GetComponent<GameManager>();
            if (gmComp != null && !isLevel2)
            {
                var gmSO = new SerializedObject(gmComp);
                var nextProp = gmSO.FindProperty("nextSceneName");
                if (nextProp != null && string.IsNullOrEmpty(nextProp.stringValue))
                    nextProp.stringValue = defaultNextScene;
                gmSO.ApplyModifiedPropertiesWithoutUndo();
            }

            var baseMap = mgrGo.GetComponent<BaseMapLevel>();
            if (baseMap == null)
            {
                baseMap = mgrGo.AddComponent<BaseMapLevel>();
                var lvlSO = new SerializedObject(baseMap);
                var nextProp = lvlSO.FindProperty("nextSceneName");
                if (nextProp != null) nextProp.stringValue = defaultNextScene;
                SetRef(lvlSO, "pathManager", pathMgr);
                var spotsObj = GameObject.Find("TowerSpots");
                if (spotsObj != null) SetRef(lvlSO, "towerSpotsRoot", spotsObj.transform);
                lvlSO.ApplyModifiedPropertiesWithoutUndo();
            }
            var baseMapSO = new SerializedObject(baseMap);
            SetRef(baseMapSO, "waveConfig", targetWaveData);
            baseMapSO.ApplyModifiedPropertiesWithoutUndo();

            BuildWaveSkullsFromPaths(pathsGo);

            SaveActiveScene(activeScene);

            EditorUtility.DisplayDialog(
                "✅ Đã cập nhật Scene (Giữ nguyên Map/Đường/Tháp)!",
                "UI và GameManagers đã được cập nhật.\nToàn bộ Map, Đường đi (Paths) và Ô đặt tháp (TowerSpots) của bạn vẫn được giữ nguyên!",
                "OK");
        }

        private static bool TryGetCampaignLevelNumber(string sceneName, out int level)
        {
            string suffix = sceneName.StartsWith("CampaignLevel", StringComparison.OrdinalIgnoreCase)
                ? sceneName.Substring("CampaignLevel".Length)
                : sceneName.StartsWith("Level", StringComparison.OrdinalIgnoreCase)
                    ? sceneName.Substring("Level".Length)
                    : string.Empty;
            return int.TryParse(suffix, out level) && level >= 3;
        }

        private static bool CheckRequiredAssets()
        {
            if (!System.IO.File.Exists("Assets/Prefabs/Tower.prefab") ||
                !System.IO.File.Exists("Assets/Prefabs/TowerSpot.prefab") ||
                !System.IO.File.Exists("Assets/Prefabs/Enemy.prefab") ||
                !System.IO.File.Exists("Assets/Data/Level1_Waves.asset"))
            {
                EditorUtility.DisplayDialog(
                    "Thiếu Asset",
                    "Hãy chạy 'Tools → CatDog TD → 1. Auto-Build Assets & Prefabs' trước!",
                    "OK");
                return false;
            }
            return true;
        }

        private static void LoadSceneAssets(
            out Tower towerPrefab, out GameObject spotPrefabGo, out Enemy enemyPrefab, out WaveData waveData,
            out TowerData archerData, out TowerData mageData, out TowerData stoneData, out TowerData knightData,
            out Sprite mapSprite)
        {
            towerPrefab  = AssetDatabase.LoadAssetAtPath<Tower>("Assets/Prefabs/Tower.prefab");
            spotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TowerSpot.prefab");
            enemyPrefab  = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Prefabs/Enemy.prefab");
            waveData     = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level1_Waves.asset");

            archerData = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_DogArcher.asset");
            mageData   = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_CatMage.asset");
            stoneData  = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_StoneCat.asset");
            knightData = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_KnightDog.asset");
            mapSprite  = AssetDatabase.LoadAssetAtPath<Sprite>(MapPngPath);
        }

        private static void CreateFreshScene()
        {
            // Tạo scene mới TRƯỚC, load asset SAU
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LoadSceneAssets(out var towerPrefab, out var spotPrefabGo, out var enemyPrefab, out var waveData,
                out var archerData, out var mageData, out var stoneData, out var knightData, out var mapSprite);

            if (towerPrefab == null || spotPrefabGo == null || enemyPrefab == null || waveData == null)
            {
                EditorUtility.DisplayDialog(
                    "Thiếu Asset",
                    "Không load được Prefab/Data. Chạy lại 'Tools → 1. Auto-Build' trước!",
                    "OK");
                return;
            }

            // ── 1. Main Camera (landscape 16:9) ──────────────────────
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic     = true;
            cam.orthographicSize = 4.705f;         // 941/2/100 → khớp chiều cao map
            cam.backgroundColor  = new Color(0.18f, 0.34f, 0.22f, 1f);
            cam.clearFlags       = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            var mobCam = camGo.AddComponent<MobileCameraController>();
            ConfigureMobileCamera(mobCam);

            // ── 2. EventSystem ───────────────────────────────────────
            CreateEventSystem();

            // ── 3. Map ───────────────────────────────────────────────
            CreateMapObject(mapSprite);

            // ── 4 & 5. Paths & TowerSpots (ưu tiên đọc layout đã tự động lưu) ──
            var pathsGo = new GameObject("Paths");
            List<PathManager.Lane> builtLanes;
            if (CatDogMapLayoutSync.TryLoadLayout("Level1", out var savedLayout1) && savedLayout1.lanes.Count > 0)
            {
                builtLanes = BuildLanesFromLayout(pathsGo.transform, savedLayout1);
                CreateTowerSpots(spotPrefabGo, savedLayout1.towerSpotPositions.ToArray());
                Debug.Log("[SceneBuilder] ✅ Đã nạp layout tự động lưu của Level1!");
            }
            else
            {
                var topRoot = CreateWaypointLine(pathsGo.transform, "Lane_Top",    TopLane);
                var midRoot = CreateWaypointLine(pathsGo.transform, "Lane_Middle", MiddleLane);
                var botRoot = CreateWaypointLine(pathsGo.transform, "Lane_Bottom", BottomLane);
                var flyRoot = CreateWaypointLine(pathsGo.transform, "Lane_Flying", FlyingLane);
                builtLanes = new List<PathManager.Lane>
                {
                    new PathManager.Lane { laneName = "Đường Trên", isFlyingLane = false, waypointsRoot = topRoot, gizmoColor = Color.yellow },
                    new PathManager.Lane { laneName = "Đường Giữa", isFlyingLane = false, waypointsRoot = midRoot, gizmoColor = Color.green  },
                    new PathManager.Lane { laneName = "Đường Dưới", isFlyingLane = false, waypointsRoot = botRoot, gizmoColor = Color.red    },
                    new PathManager.Lane { laneName = "Đường Bay",  isFlyingLane = true,  waypointsRoot = flyRoot, gizmoColor = Color.cyan   },
                };
                CreateDefaultTowerSpots(spotPrefabGo);
            }

            // ── 6. UI Canvas ─────────────────────────────────────────
            var towerUI = BuildCompleteCanvas(archerData, mageData, stoneData, knightData, out var hudController);

            // ── 7. GameManagers ──────────────────────────────────────
            var mgrGo = new GameObject("GameManagers");
            mgrGo.AddComponent<GameManager>();

            var pathMgr = mgrGo.AddComponent<PathManager>();
            pathMgr.SetLanes(builtLanes);
            EditorUtility.SetDirty(pathMgr);

            var spawner   = mgrGo.AddComponent<WaveSpawner>();
            var spawnerSO = new SerializedObject(spawner);
            SetRef(spawnerSO, "waveConfig",  waveData);
            SetRef(spawnerSO, "enemyPrefab", enemyPrefab);
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();

            var selMgr   = mgrGo.AddComponent<TowerSelectionManager>();
            var selSO    = new SerializedObject(selMgr);
            SetRef(selSO, "towerPrefab",      towerPrefab);
            SetRef(selSO, "cameraController", mobCam);
            SetRef(selSO, "towerUI",          towerUI);
            selSO.ApplyModifiedPropertiesWithoutUndo();

            var gmComp = mgrGo.GetComponent<GameManager>();
            if (gmComp != null)
            {
                var gmSO = new SerializedObject(gmComp);
                var nextProp = gmSO.FindProperty("nextSceneName");
                if (nextProp != null) nextProp.stringValue = "Level2";
                gmSO.ApplyModifiedPropertiesWithoutUndo();
            }

            var lvl = mgrGo.AddComponent<BaseMapLevel>();
            var lvlSO = new SerializedObject(lvl);
            var lvlNextProp = lvlSO.FindProperty("nextSceneName");
            if (lvlNextProp != null) lvlNextProp.stringValue = "Level2";
            SetRef(lvlSO, "waveConfig", waveData);
            SetRef(lvlSO, "pathManager", pathMgr);
            var spotsObj = GameObject.Find("TowerSpots");
            if (spotsObj != null) SetRef(lvlSO, "towerSpotsRoot", spotsObj.transform);
            lvlSO.ApplyModifiedPropertiesWithoutUndo();

            BuildWaveSkullsFromPaths(pathsGo);

            // ── 8. Save Scene ────────────────────────────────────────
            SaveActiveScene(scene);

            EditorUtility.DisplayDialog(
                "✅ Scene hoàn chỉnh đã tạo!",
                $"Lưu tại: {ScenePath}\n\n" +
                "• Map Emerald Fortress đã được đặt sẵn\n" +
                "• 18 TowerSpots đúng vị trí SVG\n" +
                "• 4 lanes (Top/Mid/Bot/Bay)\n\n" +
                "Nhấn ▶ Play để chơi ngay!\n" +
                "Nếu lỗi Input System: Edit → Project Settings → Player → Active Input Handling → Both",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/8. Create Lobby Scene (Sảnh + Shop)")]
        public static void CreateLobbyScene()
        {
            const string lobbyPath = "Assets/Scenes/Lobby.unity";
            const string lobbyBgPath = "Assets/Art/UI/Lobby_BG.png";

            Sprite bgSprite = null;
            if (System.IO.File.Exists(lobbyBgPath))
            {
                AssetDatabase.ImportAsset(lobbyBgPath, ImportAssetOptions.ForceUpdate);
                var ti = AssetImporter.GetAtPath(lobbyBgPath) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
                bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(lobbyBgPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.12f, 0.22f, 0.12f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            CreateEventSystem();

            var lobbyGo = new GameObject("LobbyCanvas");
            var lobbyCanvas = lobbyGo.AddComponent<Canvas>();
            lobbyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var lobbyScaler = lobbyGo.AddComponent<CanvasScaler>();
            lobbyScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            lobbyScaler.referenceResolution = new Vector2(1920f, 1080f);
            lobbyScaler.matchWidthOrHeight = 0.5f;
            lobbyGo.AddComponent<GraphicRaycaster>();

            var lobbyUI = lobbyGo.AddComponent<LobbyUI>();
            if (bgSprite != null)
            {
                var so = new SerializedObject(lobbyUI);
                SetRef(so, "backgroundSprite", bgSprite);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, lobbyPath);

            // Tạo thêm Scene WorldMap.unity (Bản đồ 40 điểm)
            const string worldMapPath = "Assets/Scenes/WorldMap.unity";
            var wmScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var wmCam = new GameObject("Main Camera");
            wmCam.tag = "MainCamera";
            var c2 = wmCam.AddComponent<Camera>();
            c2.orthographic = true;
            c2.orthographicSize = 5.4f;
            c2.backgroundColor = new Color(0.1f, 0.14f, 0.12f, 1f);
            wmCam.transform.position = new Vector3(0f, 0f, -10f);
            wmCam.AddComponent<AudioListener>();
            CreateEventSystem();
            var wmCanvas = new GameObject("WorldMapCanvas");
            var worldMapUi = wmCanvas.AddComponent<WorldMapUI>();
            var worldMapSo = new SerializedObject(worldMapUi);
            var regionArt = worldMapSo.FindProperty("regionMapSprites");
            string[] regionArtPaths =
            {
                "Assets/Art/Map/Emerald_Fortress_Map.png",
                "Assets/Art/Map/Map3_CursedSwamp.png",
                "Assets/Art/Map/Map5_HauntedGraveyard.png",
                "Assets/Art/Map/Map7_RatDemonCitadel.png"
            };
            regionArt.arraySize = regionArtPaths.Length;
            for (int i = 0; i < regionArtPaths.Length; i++)
                regionArt.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(regionArtPaths[i]);
            worldMapSo.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(wmScene, worldMapPath);

            // Mở lại Lobby làm scene đang xem
            EditorSceneManager.OpenScene(lobbyPath);

            // Đưa Lobby (0) và WorldMap (1) vào Build Settings
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == lobbyPath || s.path == worldMapPath);
            list.Insert(0, new EditorBuildSettingsScene(lobbyPath, true));
            list.Insert(1, new EditorBuildSettingsScene(worldMapPath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Lobby & WorldMap 40 Màn Đã Sẵn Sàng!",
                "Đã tạo Assets/Scenes/Lobby.unity và Assets/Scenes/WorldMap.unity!\n\n" +
                "• Lobby: Nút CHƠI NGAY mở Bản đồ 40 điểm (Tươi sáng -> Ma mị)\n" +
                "• Shop: Mua Động Đất, Thiên Thạch, Tướng Thủ Vệ bằng Xu\n" +
                "• Âm thanh: Nhạc nền + hiệu ứng đầy đủ!",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/9. Create 5 Dark Maps (Level 3-7) OOP")]
        public static void CreateFiveDarkMaps()
        {
            if (!CheckRequiredAssets()) return;

            CampaignWaveBuilder.BuildCampaignWaveData();

            (string sceneName, string artPath, string nextScene, int gold)[] maps =
            {
                ("Level3", "Assets/Art/Map/Map3_CursedSwamp.png",     "Level4", 260),
                ("Level4", "Assets/Art/Map/Map4_MoonlitForest.png",    "Level5", 280),
                ("Level5", "Assets/Art/Map/Map5_HauntedGraveyard.png", "Level6", 300),
                ("Level6", "Assets/Art/Map/Map6_ObsidianLava.png",     "Level7", 320),
                ("Level7", "Assets/Art/Map/Map7_RatDemonCitadel.png",  "",       360),
            };

            foreach (var m in maps)
            {
                int level = int.Parse(m.sceneName.Substring("Level".Length));
                WaveData mapWaveData = AssetDatabase.LoadAssetAtPath<WaveData>(
                    $"Assets/Resources/CampaignWaves/CampaignLevel{level:D2}_Waves.asset");
                if (mapWaveData == null)
                {
                    Debug.LogError($"[SceneBuilder] Thiếu WaveData riêng cho {m.sceneName}; không tạo map dùng data chung.");
                    continue;
                }
                BuildDarkTemplateScene(m.sceneName, m.artPath, mapWaveData, m.nextScene, m.gold);
            }

            EditorUtility.DisplayDialog(
                "Đã Tạo Xong 5 Bản Đồ Ma Mị!",
                "Đã tạo Level3 -> Level7 theo kiến trúc OOP dùng chung và thêm vào Build Settings.\n" +
                "Bây giờ cả 40 điểm trên WorldMap đều ấn vào chơi được ngay!",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/10. Generate 40 Campaign Maps")]
        public static void GenerateFortyCampaignMaps()
        {
            if (!CheckRequiredAssets()) return;

            CampaignWaveBuilder.BuildCampaignWaveData();

            var waveData = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level2_Waves.asset");
            if (waveData == null)
            {
                EditorUtility.DisplayDialog("Thiếu WaveData", "Không tìm thấy Assets/Data/Level2_Waves.asset.", "OK");
                return;
            }

            bool overwrite = false;
            for (int level = 1; level <= CampaignConfig.TotalLevels; level++)
            {
                string outputPath = GetCampaignScenePath(level);
                if (System.IO.File.Exists(outputPath))
                {
                    overwrite = true;
                    break;
                }
            }

            if (overwrite && !EditorUtility.DisplayDialog(
                    "Tạo lại 40 map campaign?",
                    "Một hoặc nhiều CampaignLevel scene đã tồn tại. Tạo lại sẽ ghi đè các map campaign đó.",
                    "Tạo lại", "Hủy"))
                return;

            if (overwrite)
            {
                for (int level = 1; level <= CampaignConfig.TotalLevels; level++)
                    AssetDatabase.DeleteAsset(GetCampaignScenePath(level));
            }

            for (int level = 1; level <= CampaignConfig.TotalLevels; level++)
            {
                string templatePath = $"Assets/Scenes/{GetSourceTemplateScene(level)}.unity";
                string outputPath = GetCampaignScenePath(level);
                if (!System.IO.File.Exists(templatePath))
                {
                    Debug.LogError($"[CampaignBuilder] Thiếu scene mẫu: {templatePath}");
                    continue;
                }

                if (!AssetDatabase.CopyAsset(templatePath, outputPath))
                {
                    Debug.LogError($"[CampaignBuilder] Không thể tạo {outputPath} từ {templatePath}.");
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(outputPath, OpenSceneMode.Single);
                WaveData levelWaveData = AssetDatabase.LoadAssetAtPath<WaveData>(
                    $"Assets/Resources/CampaignWaves/CampaignLevel{level:D2}_Waves.asset");
                if (levelWaveData == null)
                {
                    Debug.LogError($"[CampaignBuilder] Thiếu WaveData riêng cho màn {level}; bỏ qua scene này.");
                    continue;
                }
                ConfigureCampaignScene(level, levelWaveData);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, outputPath))
                    Debug.LogError($"[CampaignBuilder] Không lưu được {outputPath}.");
                else
                    EnsureSceneInBuildSettings(outputPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "Đã tạo 40 campaign map",
                "Đã tạo 40 scene riêng, biến thể đường đi/vị trí trụ theo từng màn, gán wave và thêm scene vào Build Settings.",
                "OK");
        }

        private static string GetCampaignScenePath(int level)
        {
            return $"Assets/Scenes/CampaignLevel{level:D2}.unity";
        }

        private static string GetSourceTemplateScene(int level)
        {
            if (level <= 10) return level % 2 == 0 ? "Level2" : "Level1";
            if (level <= 20) return level <= 15 ? "Level3" : "Level4";
            if (level <= 30) return level <= 25 ? "Level5" : "Level6";
            return level <= 35 ? "Level6" : "Level7";
        }

        private static void ConfigureCampaignScene(int level, WaveData waveData)
        {
            var info = CampaignConfig.GetLevelInfo(level);
            var managers = GameObject.Find("GameManagers");
            if (managers == null)
            {
                Debug.LogError($"[CampaignBuilder] CampaignLevel{level:D2} không có GameManagers.");
                return;
            }

            var gameManager = managers.GetComponent<GameManager>();
            if (gameManager != null)
            {
                var so = new SerializedObject(gameManager);
                SetInt(so, "startingGold", info.bonusStartGold);
                SetInt(so, "startingLives", 20);
                SetString(so, "nextSceneName", level < CampaignConfig.TotalLevels
                    ? $"CampaignLevel{level + 1:D2}" : string.Empty);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var waveSpawner = managers.GetComponent<WaveSpawner>();
            if (waveSpawner != null)
            {
                waveSpawner.SetWaveConfig(waveData);
                EditorUtility.SetDirty(waveSpawner);
            }

            var baseMap = managers.GetComponent<BaseMapLevel>();
            if (baseMap != null)
            {
                var so = new SerializedObject(baseMap);
                SetInt(so, "levelNumber", level);
                SetInt(so, "startingGold", info.bonusStartGold);
                SetInt(so, "startingLives", 20);
                SetString(so, "levelDisplayName", $"Màn {level}");
                SetString(so, "nextSceneName", level < CampaignConfig.TotalLevels
                    ? $"CampaignLevel{level + 1:D2}" : string.Empty);
                if (level == 5)
                {
                    Sprite mapSprite = LoadSpriteAsset("Assets/Art/Map/Map5/Emerald_Fortress_Map_clean.png");
                    var mapObject = GameObject.Find("Map_DropYourSvgHere");
                    var mapRenderer = mapObject != null ? mapObject.GetComponent<SpriteRenderer>() : null;
                    if (mapSprite != null && mapRenderer != null)
                    {
                        mapRenderer.sprite = mapSprite;
                        EditorUtility.SetDirty(mapRenderer);
                    }
                    else
                    {
                        Debug.LogError("[CampaignBuilder] CampaignLevel05 map sprite or background renderer is missing.");
                    }

                    Sprite padSprite = LoadSpriteAsset("Assets/Art/Map/build_pad.png");
                    TextAsset padLayout = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Map/Map5/pad_positions.json");
                    if (padSprite != null) SetRef(so, "buildPadSprite", padSprite);
                    else Debug.LogError("[CampaignBuilder] Assets/Art/Map/build_pad.png sprite is missing.");
                    if (padLayout != null) SetRef(so, "towerSpotLayoutJson", padLayout);
                    else Debug.LogError("[CampaignBuilder] Assets/Art/Map/Map5/pad_positions.json is missing.");
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                baseMap.SetWaveConfig(waveData);
                EditorUtility.SetDirty(baseMap);
            }

            VaryCampaignLayout(level);
        }

        private static void VaryCampaignLayout(int level)
        {
            var pathManager = UnityEngine.Object.FindAnyObjectByType<PathManager>();
            if (pathManager != null)
            {
                var so = new SerializedObject(pathManager);
                var lanes = so.FindProperty("lanes");
                for (int laneIndex = 0; laneIndex < lanes.arraySize; laneIndex++)
                {
                    var lane = lanes.GetArrayElementAtIndex(laneIndex);
                    var rootProp = lane.FindPropertyRelative("waypointsRoot");
                    var root = rootProp != null ? rootProp.objectReferenceValue as Transform : null;
                    if (root == null) continue;

                    for (int point = 1; point < root.childCount - 1; point++)
                    {
                        float phase = level * 1.31f + laneIndex * 2.17f + point * 0.83f;
                        var waypoint = root.GetChild(point);
                        waypoint.localPosition += new Vector3(
                            Mathf.Sin(phase) * 0.32f,
                            Mathf.Cos(phase * 0.91f) * 0.26f,
                            0f);
                        EditorUtility.SetDirty(waypoint);
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pathManager);
            }

            var spots = GameObject.Find("TowerSpots");
            if (spots == null) return;
            for (int i = 0; i < spots.transform.childCount; i++)
            {
                var spot = spots.transform.GetChild(i);
                float phase = level * 0.73f + i * 1.91f;
                spot.position += new Vector3(Mathf.Sin(phase) * 0.16f, Mathf.Cos(phase) * 0.13f, 0f);
                EditorUtility.SetDirty(spot);
            }
        }

        private static void SetInt(SerializedObject so, string propertyName, int value)
        {
            var property = so.FindProperty(propertyName);
            if (property != null) property.intValue = value;
        }

        private static void SetString(SerializedObject so, string propertyName, string value)
        {
            var property = so.FindProperty(propertyName);
            if (property != null) property.stringValue = value;
        }

        private static void BuildDarkTemplateScene(string sceneName, string mapArtPath, WaveData waveData, string nextScene, int startGold)
        {
            if (!System.IO.File.Exists(mapArtPath))
            {
                Debug.LogWarning($"[SceneBuilder] Chưa tìm thấy ảnh map: {mapArtPath}");
                return;
            }

            AssetDatabase.ImportAsset(mapArtPath, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(mapArtPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            Sprite mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(mapArtPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.06f, 0.04f, 0.09f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            var mobCam = camGo.AddComponent<MobileCameraController>();
            ConfigureMobileCamera(mobCam, new Vector2(-8.36f, -4.705f), new Vector2(8.36f, 4.705f), 2.5f, 6.0f);

            CreateEventSystem();

            var mapGo = new GameObject("Map_Background");
            var mapSr = mapGo.AddComponent<SpriteRenderer>();
            mapSr.sprite = mapSprite;
            mapSr.sortingOrder = -10;
            if (mapSprite != null && mapSprite.bounds.size.x > 0.01f)
            {
                float sx = 16.72f / mapSprite.bounds.size.x;
                float sy = 9.41f / mapSprite.bounds.size.y;
                float s = Mathf.Max(sx, sy);
                mapGo.transform.localScale = new Vector3(s, s, 1f);
            }

            // Waypoints (3 đường hội tụ về cổng Vương Quốc Chuột bên phải + 1 đường bay)
            var pathsGo = new GameObject("Paths");
            var pathMgr = pathsGo.AddComponent<PathManager>();
            var l0 = CreateWaypointLine(pathsGo.transform, "Lane_Top",    new[] { Uv2World(0.18f, 0.25f), Uv2World(0.28f, 0.42f), Uv2World(0.26f, 0.64f), Uv2World(0.45f, 0.70f), Uv2World(0.68f, 0.72f), Uv2World(0.75f, 0.46f), Uv2World(0.89f, 0.34f) });
            var l1 = CreateWaypointLine(pathsGo.transform, "Lane_Mid",    new[] { Uv2World(0.50f, 0.16f), Uv2World(0.52f, 0.40f), Uv2World(0.50f, 0.68f), Uv2World(0.68f, 0.72f), Uv2World(0.75f, 0.46f), Uv2World(0.89f, 0.34f) });
            var l2 = CreateWaypointLine(pathsGo.transform, "Lane_Bot",    new[] { Uv2World(0.12f, 0.62f), Uv2World(0.26f, 0.64f), Uv2World(0.48f, 0.70f), Uv2World(0.68f, 0.72f), Uv2World(0.75f, 0.46f), Uv2World(0.89f, 0.34f) });
            var l3 = CreateWaypointLine(pathsGo.transform, "Lane_Flying", new[] { Uv2World(0.10f, 0.30f), Uv2World(0.50f, 0.36f), Uv2World(0.89f, 0.34f) });

            var pathSO = new SerializedObject(pathMgr);
            var lanesProp = pathSO.FindProperty("lanes");
            lanesProp.ClearArray();
            var laneDefs = new (string n, bool fly, Transform r, Color c)[]
            {
                ("Top", false, l0, Color.green), ("Mid", false, l1, Color.yellow),
                ("Bot", false, l2, Color.red),   ("Flying", true, l3, Color.cyan)
            };
            for (int i = 0; i < laneDefs.Length; i++)
            {
                lanesProp.InsertArrayElementAtIndex(i);
                var elem = lanesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("laneName").stringValue = laneDefs[i].n;
                elem.FindPropertyRelative("isFlyingLane").boolValue = laneDefs[i].fly;
                elem.FindPropertyRelative("waypointsRoot").objectReferenceValue = laneDefs[i].r;
                elem.FindPropertyRelative("gizmoColor").colorValue = laneDefs[i].c;
            }
            pathSO.ApplyModifiedPropertiesWithoutUndo();

            var spotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TowerSpot.prefab");
            var spotsRoot = new GameObject("TowerSpots");
            for (int i = 0; i < 15 && i < Level2SpotPositions.Length; i++)
            {
                var spotGo = PrefabUtility.InstantiatePrefab(spotPrefabGo, spotsRoot.transform) as GameObject
                          ?? UnityEngine.Object.Instantiate(spotPrefabGo, spotsRoot.transform);
                spotGo.name = $"TowerSpot_{i + 1:D2}";
                spotGo.transform.position = Level2SpotPositions[i];
            }

            BuildWaveSkullsFromPaths(pathsGo);

            var towerPrefab = AssetDatabase.LoadAssetAtPath<Tower>("Assets/Prefabs/Tower.prefab");
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Prefabs/Enemy.prefab");
            var archerData  = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_DogArcher.asset");
            var mageData    = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_CatMage.asset");
            var stoneData   = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_StoneCat.asset");
            var knightData  = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Data/Tower_KnightDog.asset");

            var mgrGo = new GameObject("GameManagers");
            var gm = mgrGo.AddComponent<GameManager>();
            var gmSO = new SerializedObject(gm);
            gmSO.FindProperty("startingGold").intValue = startGold;
            gmSO.FindProperty("startingLives").intValue = 20;
            var nextProp = gmSO.FindProperty("nextSceneName");
            if (nextProp != null) nextProp.stringValue = nextScene;
            gmSO.ApplyModifiedPropertiesWithoutUndo();

            var spawner = mgrGo.AddComponent<WaveSpawner>();
            var spawnerSO = new SerializedObject(spawner);
            SetRef(spawnerSO, "waveConfig", waveData);
            SetRef(spawnerSO, "enemyPrefab", enemyPrefab);
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();

            var selMgr = mgrGo.AddComponent<TowerSelectionManager>();
            var towerUI = BuildCompleteCanvas(archerData, mageData, stoneData, knightData, out _);
            var selSO = new SerializedObject(selMgr);
            SetRef(selSO, "towerPrefab", towerPrefab);
            SetRef(selSO, "cameraController", mobCam);
            SetRef(selSO, "towerUI", towerUI);
            selSO.ApplyModifiedPropertiesWithoutUndo();

            var lvlComp = mgrGo.AddComponent<BaseMapLevel>();
            var lvlSO = new SerializedObject(lvlComp);
            var levelNumberProp = lvlSO.FindProperty("levelNumber");
            if (levelNumberProp != null && sceneName.StartsWith("Level") &&
                int.TryParse(sceneName.Substring("Level".Length), out int levelNumber))
                levelNumberProp.intValue = levelNumber;
            var displayNameProp = lvlSO.FindProperty("levelDisplayName");
            if (displayNameProp != null) displayNameProp.stringValue = sceneName;
            var goldProp = lvlSO.FindProperty("startingGold");
            if (goldProp != null) goldProp.intValue = startGold;
            var livesProp = lvlSO.FindProperty("startingLives");
            if (livesProp != null) livesProp.intValue = 20;
            var nextSceneProp = lvlSO.FindProperty("nextSceneName");
            if (nextSceneProp != null) nextSceneProp.stringValue = nextScene;
            SetRef(lvlSO, "waveConfig", waveData);
            SetRef(lvlSO, "pathManager", pathMgr);
            var spotsRootProp = lvlSO.FindProperty("towerSpotsRoot");
            if (spotsRootProp != null) spotsRootProp.objectReferenceValue = spotsRoot.transform;
            if (sceneName == "Level5")
            {
                Sprite buildPadSprite = LoadSpriteAsset("Assets/Art/Map/build_pad.png");
                if (buildPadSprite != null)
                    SetRef(lvlSO, "buildPadSprite", buildPadSprite);
                else
                    Debug.LogWarning("[SceneBuilder] Không tìm thấy Assets/Art/Map/build_pad.png; Level5 sẽ không có build pad.");
            }
            lvlSO.ApplyModifiedPropertiesWithoutUndo();

            SaveActiveScene(scene, $"Assets/Scenes/{sceneName}.unity");
        }

        [MenuItem("Tools/CatDog TD/5. Create Level 2 Scene (Wide Map)")]
        public static void CreateLevel2Scene()
        {
            if (!CheckRequiredAssets()) return;

            var wave2Data = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level2_Waves.asset");
            if (wave2Data == null)
            {
                EditorUtility.DisplayDialog(
                    "Thiếu Level2_Waves",
                    "Hãy chạy 'Tools → CatDog TD → 1. Auto-Build Assets & Prefabs' trước để tạo Level2_Waves.asset!",
                    "OK");
                return;
            }

            if (System.IO.File.Exists(Scene2Path))
            {
                if (!EditorUtility.DisplayDialog(
                    "Level2.unity đã tồn tại",
                    "Tạo lại Level2.unity từ đầu? (Nếu muốn giữ đường/tháp đã sửa trên Level2, chọn Hủy).",
                    "Tạo lại Level2", "Hủy"))
                {
                    return;
                }
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LoadSceneAssets(out var towerPrefab, out var spotPrefabGo, out var enemyPrefab, out _,
                out var archerData, out var mageData, out var stoneData, out var knightData, out _);

            // Re-import Map 2 PNG với PPU=100, Uncompressed nếu có
            var map2Importer = AssetImporter.GetAtPath(Map2PngPath) as TextureImporter;
            if (map2Importer != null && (map2Importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(map2Importer.spritePixelsPerUnit, 100f)))
            {
                map2Importer.textureType = TextureImporterType.Sprite;
                map2Importer.spriteImportMode = SpriteImportMode.Single;
                map2Importer.spritePixelsPerUnit = 100f;
                map2Importer.maxTextureSize = 4096;
                map2Importer.mipmapEnabled = false;
                map2Importer.filterMode = FilterMode.Bilinear;
                map2Importer.textureCompression = TextureImporterCompression.Uncompressed;
                EditorUtility.SetDirty(map2Importer);
                map2Importer.SaveAndReimport();
            }

            var map2Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Map2PngPath);
            if (towerPrefab == null || spotPrefabGo == null || enemyPrefab == null)
            {
                EditorUtility.DisplayDialog("Thiếu Asset", "Không load được Prefab. Chạy lại 'Tools → 1. Auto-Build' trước!", "OK");
                return;
            }

            // 1. Main Camera (bắt đầu nhìn phần thành dưới & trung tâm, người chơi kéo ra 28x18)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.705f;
            cam.backgroundColor = new Color(0.14f, 0.28f, 0.16f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, -1.5f, -10f);
            camGo.AddComponent<AudioListener>();
            var mobCam = camGo.AddComponent<MobileCameraController>();
            ConfigureMobileCamera(mobCam, new Vector2(-14f, -7.875f), new Vector2(14f, 7.875f), 2.8f, 7.8f);

            // 2. EventSystem
            CreateEventSystem();

            // 3. Map 2 (2800x1800 @ 100 PPU = 28x18 units)
            CreateMapObject(map2Sprite, Map2PngPath);

            // 4 & 5. Paths & Tower Spots (ưu tiên đọc layout đã tự động lưu)
            var pathsGo = new GameObject("Paths");
            List<PathManager.Lane> builtLanes2;
            if (CatDogMapLayoutSync.TryLoadLayout("Level2", out var savedLayout2) && savedLayout2.lanes.Count > 0)
            {
                builtLanes2 = BuildLanesFromLayout(pathsGo.transform, savedLayout2);
                CreateTowerSpots(spotPrefabGo, savedLayout2.towerSpotPositions.ToArray());
                Debug.Log("[SceneBuilder] ✅ Đã nạp layout tự động lưu của Level2!");
            }
            else
            {
                var northRoot = CreateWaypointLine(pathsGo.transform, "Lane_North", Level2NorthLane);
                var westRoot  = CreateWaypointLine(pathsGo.transform, "Lane_West",  Level2WestLane);
                var eastRoot  = CreateWaypointLine(pathsGo.transform, "Lane_East",  Level2EastLane);
                var flyRoot   = CreateWaypointLine(pathsGo.transform, "Lane_Flying", Level2FlyingLane);
                builtLanes2 = new List<PathManager.Lane>
                {
                    new PathManager.Lane { laneName = "Đường Bắc (Trên xuống)", isFlyingLane = false, waypointsRoot = northRoot, gizmoColor = Color.yellow },
                    new PathManager.Lane { laneName = "Đường Tây (Trái xuống)", isFlyingLane = false, waypointsRoot = westRoot,  gizmoColor = Color.green  },
                    new PathManager.Lane { laneName = "Đường Đông (Phải xuống)",isFlyingLane = false, waypointsRoot = eastRoot,  gizmoColor = Color.red    },
                    new PathManager.Lane { laneName = "Đường Bay",              isFlyingLane = true,  waypointsRoot = flyRoot,   gizmoColor = Color.cyan   },
                };
                CreateTowerSpots(spotPrefabGo, Level2SpotPositions);
            }

            // 6. UI Canvas
            var towerUI = BuildCompleteCanvas(archerData, mageData, stoneData, knightData, out _);

            // 7. GameManagers (tăng vàng khởi đầu lên 300g vì map rộng 3 hướng)
            var mgrGo = new GameObject("GameManagers");
            var gm = mgrGo.AddComponent<GameManager>();
            var gmSO = new SerializedObject(gm);
            var goldProp = gmSO.FindProperty("startingGold");
            if (goldProp != null) goldProp.intValue = 300;
            gmSO.ApplyModifiedPropertiesWithoutUndo();

            var pathMgr = mgrGo.AddComponent<PathManager>();
            pathMgr.SetLanes(builtLanes2);
            EditorUtility.SetDirty(pathMgr);

            var spawner = mgrGo.AddComponent<WaveSpawner>();
            var spawnerSO = new SerializedObject(spawner);
            SetRef(spawnerSO, "waveConfig", wave2Data);
            SetRef(spawnerSO, "enemyPrefab", enemyPrefab);
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();

            var selMgr = mgrGo.AddComponent<TowerSelectionManager>();
            var selSO = new SerializedObject(selMgr);
            SetRef(selSO, "towerPrefab", towerPrefab);
            SetRef(selSO, "cameraController", mobCam);
            SetRef(selSO, "towerUI", towerUI);
            selSO.ApplyModifiedPropertiesWithoutUndo();

            var lvl2 = mgrGo.AddComponent<BaseMapLevel>();
            var lvl2SO = new SerializedObject(lvl2);
            var lvlNumProp = lvl2SO.FindProperty("levelNumber");
            if (lvlNumProp != null) lvlNumProp.intValue = 2;
            var lvlNameProp = lvl2SO.FindProperty("levelDisplayName");
            if (lvlNameProp != null) lvlNameProp.stringValue = "Màn 2: Thành Trì Rộng";
            var lvlNextProp = lvl2SO.FindProperty("nextSceneName");
            if (lvlNextProp != null) lvlNextProp.stringValue = "";
            var lvlGoldProp = lvl2SO.FindProperty("startingGold");
            if (lvlGoldProp != null) lvlGoldProp.intValue = 300;
            SetRef(lvl2SO, "waveConfig", wave2Data);
            SetRef(lvl2SO, "pathManager", pathMgr);
            var spots2Obj = GameObject.Find("TowerSpots");
            if (spots2Obj != null) SetRef(lvl2SO, "towerSpotsRoot", spots2Obj.transform);
            lvl2SO.ApplyModifiedPropertiesWithoutUndo();

            BuildWaveSkullsFromPaths(pathsGo);

            SaveActiveScene(scene, Scene2Path);

            EditorUtility.DisplayDialog(
                "✅ Đã tạo Map 2 (Bản đồ rộng 28x15.75)!",
                $"Lưu tại: {Scene2Path}\n\n" +
                "• Thành chính nằm ở DƯỚI CÙNG\n" +
                "• Quái tấn công từ 3 hướng: Bắc (trên), Tây (trái), Đông (phải) + Đường bay\n" +
                "• 17 ô đặt trụ khớp bệ đá trên map + 6 đợt quái (Level2_Waves)\n" +
                "• Kéo chuột / vuốt 1 ngón để di chuyển map, cuộn chuột / 2 ngón để zoom!",
                "OK");
        }

        private static void ConfigureMobileCamera(MobileCameraController mobCam)
        {
            ConfigureMobileCamera(mobCam, new Vector2(-8.36f, -4.705f), new Vector2(8.36f, 4.705f), 2.5f, 6.0f);
        }

        private static void ConfigureMobileCamera(MobileCameraController mobCam, Vector2 minBounds, Vector2 maxBounds, float minZoom, float maxZoom)
        {
            var mobCamSO = new SerializedObject(mobCam);
            var minBProp = mobCamSO.FindProperty("minBounds");
            if (minBProp != null) minBProp.vector2Value = minBounds;
            var maxBProp = mobCamSO.FindProperty("maxBounds");
            if (maxBProp != null) maxBProp.vector2Value = maxBounds;
            SetFloat(mobCamSO, "minOrthoSize", minZoom);
            SetFloat(mobCamSO, "maxOrthoSize", maxZoom);
            mobCamSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            Type newInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (newInputModule != null)
            {
                var moduleComp = esGo.AddComponent(newInputModule);
                newInputModule.GetMethod("AssignDefaultActions")?.Invoke(moduleComp, null);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }

        private static void CreateMapObject(Sprite mapSprite, string pathLabel = MapPngPath)
        {
            var mapRoot = new GameObject("Map_DropYourSvgHere");
            mapRoot.transform.position = Vector3.zero;

            if (mapSprite != null)
            {
                var mapSr = mapRoot.AddComponent<SpriteRenderer>();
                mapSr.sprite = mapSprite;
                mapSr.sortingOrder = -10;
                mapRoot.transform.localScale = Vector3.one;
                Debug.Log("[SceneBuilder] ✅ Map đã load: " + pathLabel);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] ⚠️ Không tìm thấy map PNG tại: " + pathLabel +
                    "\nChạy 'Tools → 1. Auto-Build' hoặc copy file map vào Assets/Art/Map/");
            }
        }

        private static void CreateDefaultTowerSpots(GameObject spotPrefabGo)
        {
            CreateTowerSpots(spotPrefabGo, SpotPositions);
        }

        private static void CreateTowerSpots(GameObject spotPrefabGo, Vector3[] positions)
        {
            var spotsRoot = new GameObject("TowerSpots");
            for (int i = 0; i < positions.Length; i++)
            {
                var spotGo = PrefabUtility.InstantiatePrefab(spotPrefabGo, spotsRoot.transform) as GameObject;
                if (spotGo == null)
                    spotGo = UnityEngine.Object.Instantiate(spotPrefabGo, spotsRoot.transform);
                spotGo.name = $"TowerSpot_{i + 1:D2}";
                spotGo.transform.position = positions[i];
            }
        }

        private static void SaveActiveScene(UnityEngine.SceneManagement.Scene scene, string defaultPath = ScenePath)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                System.IO.Directory.CreateDirectory("Assets/Scenes");

            string targetPath = string.IsNullOrEmpty(scene.path) ? defaultPath : scene.path;
            EditorSceneManager.SaveScene(scene, targetPath);
            EnsureSceneInBuildSettings(targetPath);
            AssetDatabase.Refresh();
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
            {
                if (s.path == scenePath)
                {
                    if (!s.enabled)
                    {
                        s.enabled = true;
                        EditorBuildSettings.scenes = list.ToArray();
                    }
                    return;
                }
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void BuildWaveSkullsFromPaths(GameObject pathsGo)
        {
            if (pathsGo == null) return;
            var oldSkulls = GameObject.Find("WaveSkulls");
            if (oldSkulls != null) UnityEngine.Object.DestroyImmediate(oldSkulls);

            var skullsRoot = new GameObject("WaveSkulls");
            for (int i = 0; i < pathsGo.transform.childCount; i++)
            {
                Transform laneTf = pathsGo.transform.GetChild(i);
                bool isFly = laneTf.name.IndexOf("fly", StringComparison.OrdinalIgnoreCase) >= 0
                          || laneTf.name.IndexOf("bay", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isFly || laneTf.childCount == 0) continue;

                Vector3 p0 = laneTf.GetChild(0).position;
                Vector3 pos = p0;
                if (laneTf.childCount > 1)
                {
                    Vector3 dir = (laneTf.GetChild(1).position - p0).normalized;
                    pos = p0 + dir * 0.75f;
                }

                var skullGo = new GameObject($"Skull_{laneTf.name}");
                skullGo.transform.SetParent(skullsRoot.transform);
                skullGo.transform.position = pos;
                skullGo.AddComponent<WaveSkullButton>();
            }
        }

        private static List<PathManager.Lane> BuildLanesFromLayout(Transform pathsRoot, SavedMapLayout layout)
        {
            var result = new List<PathManager.Lane>();
            foreach (var l in layout.lanes)
            {
                var laneRoot = CreateWaypointLine(pathsRoot, l.laneName, l.waypoints.ToArray());
                result.Add(new PathManager.Lane
                {
                    laneName = l.laneName,
                    isFlyingLane = l.isFlyingLane,
                    waypointsRoot = laneRoot,
                    gizmoColor = l.gizmoColor
                });
            }
            return result;
        }

        // ────────────────────────────────────────────────────────────
        //  Waypoint helper
        // ────────────────────────────────────────────────────────────
        private static Transform CreateWaypointLine(Transform parent, string name, Vector3[] points)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            for (int i = 0; i < points.Length; i++)
            {
                var wp = new GameObject($"WP_{i}").transform;
                wp.SetParent(root);
                wp.position = points[i];
            }
            return root;
        }

        // ────────────────────────────────────────────────────────────
        //  Canvas builder (UnityEngine.UI.Text — KHÔNG dùng TMP)
        // ────────────────────────────────────────────────────────────
        private static TowerUI BuildCompleteCanvas(
            TowerData archerData, TowerData mageData, TowerData stoneData, TowerData knightData,
            out HUDController hud)
        {
            var canvasGo = new GameObject("HUD_Canvas");
            var canvas   = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight  = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // SafeArea container né tai thỏ / bo góc trên điện thoại
            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            // ── Top Bar ──────────────────────────────────────────────
            var topBar  = CreatePanel(safeGo.transform, "TopBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -90f), new Vector2(0f, 0f),
                new Color(0.08f, 0.1f, 0.12f, 0.82f));

            var goldTxt  = CreateLabel(topBar.transform, "GoldText",  "🪙 220",    new Vector2(120f,  0f), new Vector2(190f, 60f), 30, new Color(1f, 0.85f, 0f), new Vector2(0f, 0.5f));
            var livesTxt = CreateLabel(topBar.transform, "LivesText", "❤ 20/20",  new Vector2(320f,  0f), new Vector2(190f, 60f), 30, new Color(1f, 0.4f, 0.4f), new Vector2(0f, 0.5f));
            var waveTxt  = CreateLabel(topBar.transform, "WaveText",  "Đợt 0/5", new Vector2(530f,  0f), new Vector2(220f, 60f), 28, Color.white, new Vector2(0f, 0.5f));

            var nextWaveBtn = CreateButton(topBar.transform, "NextWaveBtn", "▶ Gọi Quái",  new Vector2(-365f, 0f), new Vector2(220f, 68f), new Color(0.18f, 0.60f, 0.28f), new Vector2(1f, 0.5f), out _);
            var speedBtn    = CreateButton(topBar.transform, "SpeedBtn",    "1x",           new Vector2(-180f, 0f), new Vector2(108f, 68f), new Color(0.25f, 0.45f, 0.72f), new Vector2(1f, 0.5f), out var speedTxt);
            var pauseBtn    = CreateButton(topBar.transform, "PauseBtn",    "⏸",            new Vector2( -70f, 0f), new Vector2( 84f, 68f), new Color(0.40f, 0.40f, 0.45f), new Vector2(1f, 0.5f), out _);

            // ── Build Panel (bottom) ──────────────────────────────────
            var buildPanel = CreatePanel(safeGo.transform, "BuildPanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-470f, 15f), new Vector2(470f, 180f),
                new Color(0.10f, 0.14f, 0.16f, 0.93f));

            var bArcher = CreateButton(buildPanel.transform, "Btn_Archer", "Mèo Cung\n70g", new Vector2(-340f, 0f), new Vector2(205f, 130f), new Color(0.18f, 0.48f, 0.24f), new Vector2(0.5f, 0.5f), out var tArcher);
            var bMage   = CreateButton(buildPanel.transform, "Btn_Mage",   "Mèo Phép\n90g", new Vector2(-113f, 0f), new Vector2(205f, 130f), new Color(0.35f, 0.26f, 0.65f), new Vector2(0.5f, 0.5f), out var tMage);
            var bStone  = CreateButton(buildPanel.transform, "Btn_Stone",  "Mèo Đá\n95g",   new Vector2( 113f, 0f), new Vector2(205f, 130f), new Color(0.52f, 0.40f, 0.24f), new Vector2(0.5f, 0.5f), out var tStone);
            var bKnight = CreateButton(buildPanel.transform, "Btn_Knight", "Hiệp Sĩ\n80g",  new Vector2( 340f, 0f), new Vector2(205f, 130f), new Color(0.24f, 0.44f, 0.62f), new Vector2(0.5f, 0.5f), out var tKnight);

            // ── Upgrade Panel (bottom) ────────────────────────────────
            var upgPanel = CreatePanel(safeGo.transform, "UpgradePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-490f, 15f), new Vector2(490f, 230f),
                new Color(0.10f, 0.14f, 0.16f, 0.95f));

            var titleTxt = CreateLabel(upgPanel.transform, "TowerTitle", "Trụ",    new Vector2(0f, -26f), new Vector2(720f, 42f), 28, Color.yellow, new Vector2(0.5f, 1f));
            var statsTxt = CreateLabel(upgPanel.transform, "TowerStats", "DMG: 0", new Vector2(0f, -66f), new Vector2(720f, 36f), 22, Color.white,  new Vector2(0.5f, 1f));

            var lv2Group = new GameObject("Lv2Group", typeof(RectTransform));
            lv2Group.transform.SetParent(upgPanel.transform, false);
            var bLv2 = CreateButton(lv2Group.transform, "Btn_Lv2", "▲ Nâng Cấp 2", new Vector2(-110f, -38f), new Vector2(290f, 86f), new Color(0.18f, 0.60f, 0.34f), new Vector2(0.5f, 0.5f), out var tLv2);

            var lv3Group = new GameObject("Lv3Group", typeof(RectTransform));
            lv3Group.transform.SetParent(upgPanel.transform, false);
            var bFire  = CreateButton(lv3Group.transform, "Btn_Fire",  "🔥 Lửa",  new Vector2(-315f, -38f), new Vector2(185f, 90f), new Color(0.78f, 0.24f, 0.14f), new Vector2(0.5f, 0.5f), out var tFire);
            var bIce   = CreateButton(lv3Group.transform, "Btn_Ice",   "❄ Băng",  new Vector2(-115f, -38f), new Vector2(185f, 90f), new Color(0.20f, 0.55f, 0.86f), new Vector2(0.5f, 0.5f), out var tIce);
            var bEarth = CreateButton(lv3Group.transform, "Btn_Earth", "🌿 Đất",  new Vector2(  85f, -38f), new Vector2(185f, 90f), new Color(0.30f, 0.55f, 0.22f), new Vector2(0.5f, 0.5f), out var tEarth);

            var bSell  = CreateButton(upgPanel.transform, "Btn_Sell",  "💰 Bán",  new Vector2( 350f, -38f), new Vector2(185f, 86f), new Color(0.68f, 0.20f, 0.20f), new Vector2(0.5f, 0.5f), out var tSell);

            // ── End Screens ──────────────────────────────────────────
            var victoryPanel = CreateEndOverlay(canvasGo.transform, "VictoryPanel", "🏆 CHIẾN THẮNG!", new Color(0.12f, 0.48f, 0.18f, 0.92f), out var vicRestart);
            var vicNextBtn = CreateButton(victoryPanel.transform, "NextLevelBtn", "Màn Tiếp Theo ▶", new Vector2(180f, -60f), new Vector2(310f, 94f), new Color(0.18f, 0.62f, 0.28f), new Vector2(0.5f, 0.5f), out _);
            vicRestart.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180f, -60f);

            var defeatPanel  = CreateEndOverlay(canvasGo.transform, "DefeatPanel",  "💀 THẤT BẠI!",   new Color(0.55f, 0.14f, 0.14f, 0.92f), out var defRestart);
            var pausePanel   = CreateEndOverlay(canvasGo.transform, "PausePanel",   "⏸ TẠM DỪNG",    new Color(0.14f, 0.17f, 0.22f, 0.92f), out var pauseRestart);
            var pauseResumeBtn = CreateButton(pausePanel.transform, "ResumeBtn", "▶ Tiếp Tục", new Vector2(180f, -60f), new Vector2(290f, 94f), new Color(0.18f, 0.60f, 0.32f), new Vector2(0.5f, 0.5f), out _);
            pauseRestart.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180f, -60f);

            // ── Wire HUDController ────────────────────────────────────
            hud = canvasGo.AddComponent<HUDController>();
            var hudSO = new SerializedObject(hud);
            SetRef(hudSO, "goldText",        goldTxt);
            SetRef(hudSO, "livesText",       livesTxt);
            SetRef(hudSO, "waveText",        waveTxt);
            SetRef(hudSO, "nextWaveButton",  nextWaveBtn);
            SetRef(hudSO, "speedButton",     speedBtn);
            SetRef(hudSO, "speedButtonText", speedTxt);
            SetRef(hudSO, "pauseButton",     pauseBtn);
            SetRef(hudSO, "victoryPanel",    victoryPanel);
            SetRef(hudSO, "nextLevelButton", vicNextBtn);
            SetRef(hudSO, "defeatPanel",     defeatPanel);
            SetRef(hudSO, "pausePanel",      pausePanel);
            SetRef(hudSO, "resumeButton",    pauseResumeBtn);
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(vicRestart.onClick,   hud.OnRestartClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(defRestart.onClick,   hud.OnRestartClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseRestart.onClick, hud.OnRestartClicked);

            // ── Wire TowerUI ──────────────────────────────────────────
            var towerUI = canvasGo.AddComponent<TowerUI>();
            var tuiSO   = new SerializedObject(towerUI);
            SetRef(tuiSO, "dogArcherData",    archerData);
            SetRef(tuiSO, "catMageData",      mageData);
            SetRef(tuiSO, "stoneCatData",     stoneData);
            SetRef(tuiSO, "knightDogData",    knightData);
            SetRef(tuiSO, "buildPanel",         buildPanel);
            SetRef(tuiSO, "upgradePanel",       upgPanel);
            SetRef(tuiSO, "level2UpgradeGroup", lv2Group);
            SetRef(tuiSO, "level3BranchGroup",  lv3Group);
            SetRef(tuiSO, "buildDogArcherButton",  bArcher);
            SetRef(tuiSO, "dogArcherCostText",     tArcher);
            SetRef(tuiSO, "buildCatMageButton",    bMage);
            SetRef(tuiSO, "catMageCostText",       tMage);
            SetRef(tuiSO, "buildStoneCatButton",   bStone);
            SetRef(tuiSO, "stoneCatCostText",      tStone);
            SetRef(tuiSO, "buildKnightDogButton",  bKnight);
            SetRef(tuiSO, "knightDogCostText",     tKnight);
            SetRef(tuiSO, "towerTitleText",        titleTxt);
            SetRef(tuiSO, "towerStatsText",        statsTxt);
            SetRef(tuiSO, "upgradeToLv2Button",    bLv2);
            SetRef(tuiSO, "upgradeToLv2CostText",  tLv2);
            SetRef(tuiSO, "upgradeFireButton",     bFire);
            SetRef(tuiSO, "fireCostText",          tFire);
            SetRef(tuiSO, "upgradeIceButton",      bIce);
            SetRef(tuiSO, "iceCostText",           tIce);
            SetRef(tuiSO, "upgradeEarthButton",    bEarth);
            SetRef(tuiSO, "earthCostText",         tEarth);
            SetRef(tuiSO, "sellButton",            bSell);
            SetRef(tuiSO, "sellValueText",         tSell);
            tuiSO.ApplyModifiedPropertiesWithoutUndo();

            return towerUI;
        }

        // ────────────────────────────────────────────────────────────
        //  UI helpers — dùng UnityEngine.UI.Text (KHÔNG TMP)
        // ────────────────────────────────────────────────────────────
        private static GameObject CreatePanel(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text CreateLabel(Transform parent, string name, string text,
            Vector2 pos, Vector2 size, int fontSize, Color color, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin      = anchor;
            rt.anchorMax      = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta      = size;
            var t = go.AddComponent<Text>();
            t.text      = text;
            t.fontSize  = fontSize;
            t.color     = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (t.font == null)
                t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string text,
            Vector2 pos, Vector2 size, Color bgColor, Vector2 anchor, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin      = anchor;
            rt.anchorMax      = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta      = size;
            go.GetComponent<Image>().color = bgColor;
            var btn = go.GetComponent<Button>();

            label = CreateLabel(go.transform, "Label", text, Vector2.zero, size * 0.9f, 22, Color.white, new Vector2(0.5f, 0.5f));
            return btn;
        }

        private static GameObject CreateEndOverlay(Transform parent, string name, string title, Color bgColor, out Button restartBtn)
        {
            var panel = CreatePanel(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, bgColor);
            CreateLabel(panel.transform, "Title", title, new Vector2(0f, 80f), new Vector2(900f, 130f), 56, Color.white, new Vector2(0.5f, 0.5f));
            restartBtn = CreateButton(panel.transform, "RestartBtn", "🔄 Chơi Lại", new Vector2(0f, -60f), new Vector2(290f, 94f), new Color(0.20f, 0.25f, 0.32f), new Vector2(0.5f, 0.5f), out _);
            panel.SetActive(false);
            return panel;
        }

        // ────────────────────────────────────────────────────────────
        //  SerializedProperty helpers
        // ────────────────────────────────────────────────────────────
        private static void SetRef(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
                prop.objectReferenceValue = value;
            else
                Debug.LogWarning($"[SceneBuilder] Property không tìm thấy: '{propName}' trên {so.targetObject?.GetType().Name}");
        }

        private static Sprite LoadSpriteAsset(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                return sprite;
            }
            return null;
        }

        private static void SetFloat(SerializedObject so, string propName, float value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
                prop.floatValue = value;
        }
    }
}
#endif
