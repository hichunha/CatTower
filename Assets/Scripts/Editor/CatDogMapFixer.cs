#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// Tools/CatDog TD/3. Fix Map Display  — Import map PNG chuẩn + gán vào scene
    /// Tools/CatDog TD/4. Fix Game Logic   — Debug nhanh xem HUD/Wave/Enemy hoạt động chưa
    /// </summary>
    public static class CatDogMapFixer
    {
        private const string MapAssetPath = "Assets/Art/Map/Emerald_Fortress_Map.png";

        // ═══════════════════════════════════════════════════════════════
        //  3. Fix Map Display
        // ═══════════════════════════════════════════════════════════════
        [MenuItem("Tools/CatDog TD/3. Fix Map Display")]
        public static void FixMapDisplay()
        {
            if (!System.IO.File.Exists(MapAssetPath))
            {
                EditorUtility.DisplayDialog("Thieu file Map",
                    "Khong tim thay:\n" + MapAssetPath + "\n\n" +
                    "Copy Emerald_Fortress_Map.png vao Assets/Art/Map/ roi thu lai.",
                    "OK");
                return;
            }

            // ── Re-import với đúng settings ───────────────────────────
            AssetDatabase.ImportAsset(MapAssetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(MapAssetPath) as TextureImporter;

            if (importer == null)
            {
                EditorUtility.DisplayDialog("Loi Import",
                    "Unity khong nhan ra file PNG.\nThu copy lai file PNG vao dung thu muc.",
                    "OK");
                return;
            }

            importer.textureType        = TextureImporterType.Sprite;
            importer.spriteImportMode   = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.maxTextureSize     = 4096;
            importer.mipmapEnabled      = false;
            importer.filterMode         = FilterMode.Bilinear;   // Bilinear = sắc nét hơn Trilinear
            importer.textureCompression = TextureImporterCompression.Uncompressed; // Không nén → không mờ
            importer.sRGBTexture        = true;

            // Platform override Android: uncompressed
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden   = true;
            androidSettings.maxTextureSize = 4096;
            androidSettings.format       = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(androidSettings);

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log("[MapFixer] Map re-imported: PPU=100, Uncompressed, Bilinear, 4096px");

            // ── Load sprite ───────────────────────────────────────────
            var mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapAssetPath);
            if (mapSprite == null)
            {
                Debug.LogError("[MapFixer] Load Sprite that bai sau khi reimport!");
                return;
            }

            // ── Gán vào scene ─────────────────────────────────────────
            var mapRoot = GameObject.Find("Map_DropYourSvgHere");
            if (mapRoot == null)
            {
                EditorUtility.DisplayDialog("Khong tim thay Map Object",
                    "Object 'Map_DropYourSvgHere' khong ton tai.\n\n" +
                    "Chay: Tools > CatDog TD > 2. Create Complete Playable Scene truoc.",
                    "OK");
                return;
            }

            var sr = mapRoot.GetComponent<SpriteRenderer>();
            if (sr == null) sr = mapRoot.AddComponent<SpriteRenderer>();

            sr.sprite       = mapSprite;
            sr.sortingOrder = -10;
            sr.drawMode     = SpriteDrawMode.Simple;
            mapRoot.transform.position   = Vector3.zero;
            mapRoot.transform.localScale = Vector3.one;

            // ── Camera ────────────────────────────────────────────────
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographicSize       = 4.705f;
                cam.transform.position     = new Vector3(0f, 0f, -10f);
                cam.backgroundColor        = new Color(0.18f, 0.34f, 0.22f);
            }

            EditorUtility.SetDirty(mapRoot);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            string info =
                "Map da duoc gan vao scene!\n\n" +
                "De map hien dung:\n" +
                "1. Game view -> doi tu 'DATN 390x844' sang '1920x1080'\n" +
                "   (Click dropdown -> + Add custom resolution)\n" +
                "2. Ctrl+S luu scene\n" +
                "3. Nhan Play\n\n" +
                "Map kich thuoc the gioi: 16.72 x 9.41 units";

            EditorUtility.DisplayDialog("Fix Map Hoan Thanh!", info, "OK");
        }

        // ═══════════════════════════════════════════════════════════════
        //  4. Fix Game Logic — Kiểm tra & sửa nhanh các vấn đề runtime
        // ═══════════════════════════════════════════════════════════════
        [MenuItem("Tools/CatDog TD/4. Check Game Logic")]
        public static void CheckGameLogic()
        {
            var issues = new System.Text.StringBuilder();
            int ok = 0, fail = 0;

            void Check(bool condition, string pass, string failMsg)
            {
                if (condition) { issues.AppendLine("OK  " + pass); ok++; }
                else           { issues.AppendLine("FAIL " + failMsg); fail++; }
            }

            // GameManager
            var gm = Object.FindObjectOfType<GameManager>();
            Check(gm != null, "GameManager found", "GameManager NOT found in scene!");

            // WaveSpawner
            var ws = Object.FindObjectOfType<WaveSpawner>();
            Check(ws != null, "WaveSpawner found", "WaveSpawner NOT found in scene!");
            if (ws != null)
            {
                var wsSO = new SerializedObject(ws);
                var wsCfg = wsSO.FindProperty("waveConfig");
                if (wsCfg != null && wsCfg.objectReferenceValue == null)
                {
                    string sceneName = SceneManager.GetActiveScene().name;
                    var autoWave = sceneName == "Level1"
                        ? AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level1_Waves.asset")
                        : sceneName == "Level2"
                            ? AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level2_Waves.asset")
                            : null;

                    if (autoWave != null)
                    {
                        wsCfg.objectReferenceValue = autoWave;
                        wsSO.ApplyModifiedPropertiesWithoutUndo();
                        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                        Debug.Log("[MapFixer] Đã tự động gán WaveData: " + autoWave.name);
                    }
                }
                Check(wsCfg != null && wsCfg.objectReferenceValue != null,
                    "WaveSpawner.waveConfig assigned",
                    "WaveSpawner.waveConfig is NULL! Hay chay '1. Auto-Build Assets & Prefabs' truoc.");

                var wsEnemy = wsSO.FindProperty("enemyPrefab");
                Check(wsEnemy != null && wsEnemy.objectReferenceValue != null,
                    "WaveSpawner.enemyPrefab assigned",
                    "WaveSpawner.enemyPrefab is NULL! Re-run Scene Builder.");
            }

            // PathManager
            var pm = Object.FindObjectOfType<PathManager>();
            Check(pm != null, "PathManager found", "PathManager NOT found!");

            // HUDController
            var hud = Object.FindObjectOfType<HUDController>();
            Check(hud != null, "HUDController found", "HUDController NOT found!");
            if (hud != null)
            {
                var hudSO = new SerializedObject(hud);
                Check(hudSO.FindProperty("goldText")?.objectReferenceValue != null,
                    "HUD goldText wired", "HUD goldText is NULL!");
                Check(hudSO.FindProperty("livesText")?.objectReferenceValue != null,
                    "HUD livesText wired", "HUD livesText is NULL!");
                Check(hudSO.FindProperty("waveText")?.objectReferenceValue != null,
                    "HUD waveText wired", "HUD waveText is NULL!");
                Check(hudSO.FindProperty("nextWaveButton")?.objectReferenceValue != null,
                    "HUD nextWaveButton wired", "HUD nextWaveButton is NULL!");
            }

            // TowerSelectionManager
            var tsm = Object.FindObjectOfType<TowerSelectionManager>();
            Check(tsm != null, "TowerSelectionManager found", "TowerSelectionManager NOT found!");

            // Map
            var mapSR = GameObject.Find("Map_DropYourSvgHere")?.GetComponent<SpriteRenderer>();
            Check(mapSR != null && mapSR.sprite != null,
                "Map sprite assigned",
                "Map sprite is NULL! Run Fix Map Display (menu item 3).");

            // TowerSpots
            var spots = Object.FindObjectsOfType<TowerSpot>();
            Check(spots.Length > 0,
                "TowerSpots found: " + spots.Length,
                "No TowerSpot found in scene!");

            string summary =
                "=== Ket qua kiem tra ===\n" +
                "OK: " + ok + "  |  FAIL: " + fail + "\n\n" +
                issues.ToString();

            Debug.Log(summary);
            EditorUtility.DisplayDialog("Game Logic Check", summary, "OK");
        }
    }
}
#endif
