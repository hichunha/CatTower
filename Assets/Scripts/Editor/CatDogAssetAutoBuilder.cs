#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// One-click Unity 6 builder for all 46 sprite sheets, animations, AnimatorControllers,
    /// Prefabs, TowerData, EnemyData, and Level1_Waves ScriptableObjects.
    /// </summary>
    public static class CatDogAssetAutoBuilder
    {
        private const string SheetsDir = "Assets/Art/Sheets";
        private const string SpritesDir = "Assets/Art/Sprites";
        private const string MapDir = "Assets/Art/Map";
        private const string AnimDir = "Assets/Animations/Generated";
        private const string ControllerDir = "Assets/Animations/Controllers";
        private const string PrefabDir = "Assets/Prefabs";
        private const float TowerRangeScale = 0.85f;
        private const string DataDir = "Assets/Data";
        private const string KnightMouseDir = "Assets/Art/SVGs/KnightMouse_Villain";
        private const string MageMouseDir = "Assets/Art/SVGs/MageMouse_Villain";
        private const string FlyingMouseDir = "Assets/Art/SVGs/FlyingMouse_Villain";
        private const string ArcherMouseDir = "Assets/Art/SVGs/ArcherMouse_Villain_Final";
        private const string DogRiderMouseDir = "Assets/Art/SVGs/DogRiderMouse_Villain";
        private const string CatDefenseDir = "Assets/Art/SVGs/CatDefense/TowerLevel1/catDefense1";
        private const string CatDefenseLevel1SheetPath = CatDefenseDir + "/1796188351323_2076538084929511995_1306841157685305288_832f8acfeb83f7ea8f3287220f66a61b.jpg";
        private const string CatDefense2Dir = "Assets/Art/SVGs/CatDefense/bo_binh_cap_2/catDefense2";
        private const string CatDefenseTowerSpritePath = "Assets/Art/Sprites/cat_defense_tower_lv1.png";
        private const string CatDefense2TowerSpritePath = "Assets/Art/Sprites/cat_defense_tower_lv2.png";
        private const float CatDefenseTowerPixelsPerUnit = 768f;
        private const int CatDefenseTowerFrameCount = 6;
        private const string CatArcherLevel1ArtDir = "Assets/Art/SVGs/CatArcher/archer_lv1";
        private const string CatArcherLevel1ResourceDir = "Assets/Resources/CatArcher/Lv1";

        private const int ColumnsPerSheet = 8;
        private const float DefaultPPU = 420f;
        private static Sprite catDefenseIdleSprite;
        private static Sprite catDefenseTowerSprite;
        private static Sprite catDefense2TowerSprite;

        [MenuItem("Tools/CatDog TD/1. Auto-Build Assets & Prefabs")]
        public static void BuildAllAssetsAndPrefabs()
        {
            EnsureFolders();
            EnsureCatArcherLevel1Resources();
            ConfigureDogRiderMouseSpriteImporters();
            ConfigureArcherMouseSpriteImporters();

            // 1. Slice sprite sheets (8x1) and configure projectile sprites
            var sheetSprites = SliceAllSheets();
            ConfigureSingleSprites();

            // 2. Create AnimationClips from sliced sheets
            var clips = BuildAllClips(sheetSprites);
            List<Sprite> knightMouseMovement = BuildKnightMouseWalkerClips(clips);
            List<Sprite> dogRiderMouseWalkFrames = BuildDogRiderMouseClips(clips);
            var mageMouseClips = BuildMageMouseClips(out List<Sprite> mageMouseIdleFrames);
            foreach (var clip in mageMouseClips)
                clips[clip.Key] = clip.Value;
            var flyingMouseClips = BuildFlyingMouseClips(out List<Sprite> flyingMouseFlyFrames);
            foreach (var clip in flyingMouseClips)
                clips[clip.Key] = clip.Value;
            var archerMouseClips = BuildArcherMouseClips(out List<Sprite> archerMouseWalkFrames);
            foreach (var clip in archerMouseClips)
                clips[clip.Key] = clip.Value;
            var catDefenseClips = BuildCatDefenseClips(
                out catDefenseIdleSprite, out catDefenseTowerSprite, out catDefense2TowerSprite);
            foreach (var clip in catDefenseClips)
                clips[clip.Key] = clip.Value;

            // 3. Create Base AnimatorControllers + Overrides
            var towerBaseCtrl = BuildTowerBaseController();
            var knightBaseCtrl = BuildKnightBaseController();
            var enemyBaseCtrl = BuildEnemyBaseController();

            var overrides = BuildAllOverrideControllers(towerBaseCtrl, knightBaseCtrl, enemyBaseCtrl, clips);
            var dogRiderMouseOverride = BuildDogRiderMouseOverride(enemyBaseCtrl, clips);

            // 4. Build Projectiles, KnightDefender, Tower, TowerSpot, Enemy Prefabs
            var arrowProj = BuildProjectilePrefab("Proj_Arrow", $"{SpritesDir}/arrow.png", 11f, 0f);
            var mageOrbProj = BuildProjectilePrefab("Proj_MageOrb", $"{SpritesDir}/mage_orb.png", 9f, 0f);
            var stoneProj = BuildProjectilePrefab("Proj_Stone", $"{SpritesDir}/stone.png", 7.5f, 1.8f);
            var ratArrowProj = BuildProjectilePrefab("Proj_RatArrow", $"{SpritesDir}/arrow.png", 9f, 0f);
            var ratOrbProj = BuildProjectilePrefab("Proj_RatOrb", $"{SpritesDir}/mage_orb.png", 7.5f, 0f);
            var ratBirdBolt = BuildBirdEnergyBoltPrefab();
            var ratArcherArrow = BuildArcherMouseArrowPrefab(archerMouseClips["archer_mouse_arrow_vfx"]);
            var mageMouseProjectileController = BuildMageMouseProjectileController(mageMouseClips["mage_mouse_magic_bolt_vfx"]);
            var mageMouseBolt = BuildMageMouseBoltPrefab(
                mageMouseClips["mage_mouse_magic_bolt_vfx"], mageMouseProjectileController);

            var knightDefenderPrefab = BuildKnightDefenderPrefab(knightBaseCtrl, catDefenseIdleSprite);
            var towerPrefab = BuildTowerPrefab(towerBaseCtrl, knightDefenderPrefab);
            var spotPrefab = BuildTowerSpotPrefab();
            var enemyPrefab = BuildEnemyPrefab(enemyBaseCtrl, knightMouseMovement[0]);

            // 5. Build ScriptableObjects (4 Towers, 4 Enemies, 10-Wave Level)
            var archerData = CreateDogArcherData(sheetSprites, overrides, arrowProj);
            var mageData = CreateCatMageData(sheetSprites, overrides, mageOrbProj);
            var stoneData = CreateStoneCatData(sheetSprites, overrides, stoneProj);
            var knightData = CreateKnightDogData(sheetSprites, overrides);

            var ratWalker = CreateEnemyData("Enemy_RatWalker", "Hiệp Sĩ Chuột", false, 110f, 1.7f, 1f, 15, 1, AttackMotionType.Slash, 0.45f, 1.2f, null, knightMouseMovement[0], overrides["rat_walker"], randomizeMeleeAttackAnimation: false, defaultFacingLeft: false, visualScale: 0.28f);
            var ratFlyer = CreateEnemyData("Enemy_RatFlyer", "Chuột Cánh Dơi", true, 85f, 2.3f, 0f, 18, 1, AttackMotionType.Shoot, 3.0f, 1.0f, ratBirdBolt, flyingMouseFlyFrames[0], overrides["rat_flyer"], defaultFacingLeft: false, visualScale: 0.33f);
            ratFlyer.despawnOnReachBase = false;
            ratFlyer.showProjectileWhenAttackingBlocker = true;
            ratFlyer.projectileSpawnOffset = new Vector2(1.2f, 0.75f);
            EditorUtility.SetDirty(ratFlyer);
            var ratArcherController = BuildArcherMouseController(archerMouseClips);
            var ratArcher = CreateEnemyData("Enemy_RatArcher", "Chuột Xạ Thủ", false, 80f, 1.6f, 0f, 20, 1, AttackMotionType.Shoot, 3.2f, 1.5f, ratArcherArrow, archerMouseWalkFrames[0], ratArcherController, defaultFacingLeft: false, visualScale: 0.28f);
            ratArcher.showProjectileWhenAttackingBlocker = true;
            ratArcher.projectileSpawnOffset = new Vector2(0.85f, 0.95f);
            EditorUtility.SetDirty(ratArcher);
            var ratMage = CreateEnemyData("Enemy_RatMage", "Chuột Pháp Sư", false, 130f, 1.4f, 2f, 28, 2, AttackMotionType.Throw, 3.0f, 1.8f, mageMouseBolt, mageMouseIdleFrames[0], overrides["rat_mage"], defaultFacingLeft: false, visualScale: 0.35f);
            ratMage.showProjectileWhenAttackingBlocker = true;
            EditorUtility.SetDirty(ratMage);
            var dogRiderMouse = CreateDogRiderMouseData(dogRiderMouseWalkFrames[0], dogRiderMouseOverride);

            CreateLevel1WaveData(ratWalker, ratFlyer, ratArcher, ratMage);
            CreateLevel2WaveData(ratWalker, ratFlyer, ratArcher, ratMage);
            AddDogRiderMouseToWaves(dogRiderMouse);
            DeleteObsoleteRatMageClips();
            DeleteObsoleteRatFlyerClips();
            DeleteObsoleteRatArcherClips();

            // Save reference registry asset or refresh
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "CatDog TD - Hoàn Tất Bước 1!",
                $"Đã tự động cắt {sheetSprites.Count} Sprite Sheets (8 frames/sheet), tạo {clips.Count} AnimationClips, toàn bộ Prefab và ScriptableObjects trong Assets/Data & Assets/Prefabs.\n\nTiếp theo bấm: Tools -> CatDog TD -> 2. Create Complete Playable Scene",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/Update Cat Defender Level 1 Only")]
        public static void UpdateCatDefenderLevel1Only()
        {
            AssetDatabase.Refresh();

            List<Sprite> frames = SliceCatDefenseLevel1Sheet();
            List<Sprite> walkFrames = frames.GetRange(0, 6);
            List<Sprite> attackFrames = frames.GetRange(6, 6);
            List<Sprite> deathFrames = frames.GetRange(12, 6);
            var clips = new Dictionary<string, AnimationClip>
            {
                ["cat_defense_idle"] = CreateSpriteClip(
                    "cat_defense_idle", new List<Sprite> { walkFrames[0] }, 4f, true),
                ["cat_defense_walk"] = CreateSpriteClip("cat_defense_walk", walkFrames, 10f, true),
                ["cat_defense_attack"] = CreateSpriteClip("cat_defense_attack", attackFrames, 12f, false),
                ["cat_defense_death"] = CreateSpriteClip("cat_defense_death", deathFrames, 10f, false)
            };

            const string knightBasePath = ControllerDir + "/Knight_Base.controller";
            const string knightOverridePath = ControllerDir + "/knight_lv1_Override.overrideController";
            AnimatorController knightBase = AssetDatabase.LoadAssetAtPath<AnimatorController>(knightBasePath);
            AnimatorOverrideController knightOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(knightOverridePath);
            if (knightBase == null || knightOverride == null)
                throw new InvalidOperationException("Knight base/level 1 animator controller is missing. Run the full builder once to create them.");

            knightOverride.runtimeAnimatorController = knightBase;
            SetOverrideClip(knightOverride, "Idle", clips, "cat_defense_idle");
            SetOverrideClip(knightOverride, "Walk", clips, "cat_defense_walk");
            SetOverrideClip(knightOverride, "Attack", clips, "cat_defense_attack");
            SetOverrideClip(knightOverride, "Hit", clips, "cat_defense_idle");
            SetOverrideClip(knightOverride, "Die", clips, "cat_defense_death");
            EditorUtility.SetDirty(knightOverride);

            string towerDataPath = $"{DataDir}/Tower_KnightDog.asset";
            TowerData towerData = AssetDatabase.LoadAssetAtPath<TowerData>(towerDataPath);
            if (towerData == null || towerData.level1 == null)
                throw new InvalidOperationException($"Could not load level 1 tower data at {towerDataPath}.");
            towerData.level1.idleSprite = walkFrames[0];
            towerData.level1.animatorOverride = knightOverride;
            EditorUtility.SetDirty(towerData);

            UpdateKnightDefenderPrefabSprite(walkFrames[0]);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Cat Defender Level 1 updated",
                "Updated only the Cat Defender level 1 sprites, animations, controller references, and default prefab sprite.",
                "OK");
        }

        private static void UpdateKnightDefenderPrefabSprite(Sprite idleSprite)
        {
            string prefabPath = $"{PrefabDir}/KnightDefender.prefab";
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabContents == null)
                throw new InvalidOperationException($"Could not load KnightDefender prefab at {prefabPath}.");

            try
            {
                SpriteRenderer renderer = prefabContents.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer == null)
                    throw new InvalidOperationException("KnightDefender prefab has no SpriteRenderer.");
                renderer.sprite = idleSprite;
                PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }

        private static void EnsureCatArcherLevel1Resources()
        {
            var files = new List<(string source, string destination)>
            {
                ($"{CatArcherLevel1ArtDir}/tower/tower_lv1_empty.png", "tower_lv1_empty.png"),
                ($"{CatArcherLevel1ArtDir}/props/rocks_moss.png", "rocks_moss.png"),
                ($"{CatArcherLevel1ArtDir}/fx/muzzle_burst.png", "muzzle_burst.png"),
                ($"{CatArcherLevel1ArtDir}/fx/dust_puff_small.png", "dust_puff_small.png"),
                ($"{CatArcherLevel1ArtDir}/fx/dust_cloud_big.png", "dust_cloud_big.png"),
                ($"{CatArcherLevel1ArtDir}/fx/sparkles.png", "sparkles.png"),
                ($"{CatArcherLevel1ArtDir}/cat_aligned/draw.png", "draw.png"),
                ($"{CatArcherLevel1ArtDir}/cat_aligned/aim.png", "aim.png"),
                ($"{CatArcherLevel1ArtDir}/cat_aligned/shoot.png", "shoot.png"),
                ($"{CatArcherLevel1ArtDir}/cat_aligned/recover.png", "recover.png")
            };

            for (int i = 1; i <= 6; i++)
            {
                string frame = $"{i:D2}.png";
                files.Add(($"{CatArcherLevel1ArtDir}/cat_aligned/idle_a_{frame}", $"idle_a_{frame}"));
            }
            for (int i = 1; i <= 3; i++)
            {
                string frame = $"{i:D2}.png";
                files.Add(($"{CatArcherLevel1ArtDir}/cat_aligned/ready_{frame}", $"ready_{frame}"));
            }

            Directory.CreateDirectory(CatArcherLevel1ResourceDir);
            foreach (var file in files)
            {
                if (!File.Exists(file.source))
                    throw new FileNotFoundException($"Missing Cat Archer level 1 source art: {file.source}");

                string destination = $"{CatArcherLevel1ResourceDir}/{file.destination}";
                File.Copy(file.source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            }
        }

        [MenuItem("Tools/CatDog TD/Update Rat Mage to MageMouse")]
        public static void UpdateRatMageToMageMouse()
        {
            AssetDatabase.Refresh();

            var clips = BuildMageMouseClips(out List<Sprite> idleFrames);
            string dataPath = $"{DataDir}/Enemy_RatMage.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data == null)
                throw new InvalidOperationException($"Could not load enemy data at {dataPath}.");

            string overridePath = $"{ControllerDir}/rat_mage_Override.overrideController";
            var animatorOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (animatorOverride == null)
                throw new InvalidOperationException($"Could not load animator override at {overridePath}.");

            AnimationClip boltClip = clips["mage_mouse_magic_bolt_vfx"];
            var projectileController = BuildMageMouseProjectileController(boltClip);
            Projectile mageMouseBolt = BuildMageMouseBoltPrefab(boltClip, projectileController);

            SetOverrideClip(animatorOverride, "Idle", clips, "mage_mouse_idle");
            SetOverrideClip(animatorOverride, "Walk", clips, "mage_mouse_walk");
            SetOverrideClip(animatorOverride, "Attack", clips, "mage_mouse_cast_spell");
            SetOverrideClip(animatorOverride, "Hit", clips, "mage_mouse_idle");
            SetOverrideClip(animatorOverride, "Die", clips, "mage_mouse_death_ghost");
            EditorUtility.SetDirty(animatorOverride);

            data.defaultSprite = idleFrames[0];
            data.animatorController = animatorOverride;
            data.enemyProjectilePrefab = mageMouseBolt;
            data.showProjectileWhenAttackingBlocker = true;
            data.defaultFacingLeft = false;
            data.visualScale = 0.28f;
            EditorUtility.SetDirty(data);

            AssetDatabase.SaveAssets();
            DeleteObsoleteRatMageClips();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "MageMouse đã cập nhật",
                "Rat Mage đã dùng hoạt ảnh Walk, Cast Spell, Magic Bolt VFX và Death Ghost từ Assets/Art/SVGs/MageMouse_Villain.",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/Update Rat Walker to KnightMouse")]
        public static void UpdateRatWalkerToKnightMouse()
        {
            AssetDatabase.Refresh();

            var clips = new Dictionary<string, AnimationClip>();
            List<Sprite> movementFrames = BuildKnightMouseWalkerClips(clips);
            string dataPath = $"{DataDir}/Enemy_RatWalker.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data == null)
                throw new InvalidOperationException($"Could not load enemy data at {dataPath}.");

            string overridePath = $"{ControllerDir}/rat_walker_Override.overrideController";
            var animatorOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (animatorOverride == null)
                throw new InvalidOperationException($"Could not load animator override at {overridePath}.");

            if (!(animatorOverride.runtimeAnimatorController is AnimatorController enemyBaseController))
                throw new InvalidOperationException($"Could not load the base enemy animator controller for {overridePath}.");
            EnsureThrustState(enemyBaseController, enemyBaseController.layers[0].stateMachine);
            SetOverrideClip(animatorOverride, "Idle", clips, "rat_walker_idle");
            SetOverrideClip(animatorOverride, "Walk", clips, "rat_walker_walk_sheet");
            SetOverrideClip(animatorOverride, "Attack", clips, "rat_walker_attack_sheet");
            SetOverrideClip(animatorOverride, "Thrust", clips, "rat_walker_thrust_sheet");
            SetOverrideClip(animatorOverride, "Hit", clips, "rat_walker_hit_sheet");
            SetOverrideClip(animatorOverride, "Die", clips, "rat_walker_death_sheet");
            EditorUtility.SetDirty(animatorOverride);

            data.enemyName = "Hiệp Sĩ Chuột";
            data.defaultSprite = movementFrames[0];
            data.animatorController = animatorOverride;
            data.randomizeMeleeAttackAnimation = false;
            data.visualScale = 0.28f;
            data.defaultFacingLeft = false;
            EditorUtility.SetDirty(data);
            UpdateEnemyPrefabSprite(movementFrames[0]);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "KnightMouse đã cập nhật",
                "Rat Walker đã dùng bộ KnightMouse mới với hoạt ảnh đi bộ, một đòn tấn công hợp nhất và hoạt ảnh chết.",
                "OK");
        }

        [MenuItem("Tools/CatDog TD/Add DogMouse to Waves")]
        public static void UpdateDogRiderMouseEnemy()
        {
            AssetDatabase.Refresh();

            ConfigureDogRiderMouseSpriteImporters();

            var clips = new Dictionary<string, AnimationClip>();
            List<Sprite> walkFrames = BuildDogRiderMouseClips(clips);
            var enemyBaseCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{ControllerDir}/Enemy_Base.controller");
            if (enemyBaseCtrl == null)
                throw new InvalidOperationException($"Could not load enemy base controller at {ControllerDir}/Enemy_Base.controller.");

            var enemyOverride = BuildDogRiderMouseOverride(enemyBaseCtrl, clips);
            var dogRiderMouse = CreateDogRiderMouseData(walkFrames[0], enemyOverride);
            AddDogRiderMouseToWaves(dogRiderMouse);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "DogMouse đã được thêm",
                "DogMouse đã có animation đi bộ, chiến đấu, chết và được thêm vào các wave mặt đất của Level1, Level2.",
                "OK");
        }

        private static void ConfigureDogRiderMouseSpriteImporters()
        {
            var folders = new[]
            {
                $"{DogRiderMouseDir}/di_bo",
                $"{DogRiderMouseDir}/chien_dau",
                $"{DogRiderMouseDir}/chet"
            };
            foreach (string folder in folders)
            {
                foreach (string path in Directory.GetFiles(folder, "*.png").OrderBy(path => path, StringComparer.Ordinal))
                {
                    string assetPath = path.Replace('\\', '/');
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null)
                        throw new InvalidOperationException($"Could not load sprite importer at {assetPath}.");

                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    if (importer.textureType == TextureImporterType.Sprite &&
                        importer.spriteImportMode == SpriteImportMode.Single &&
                        importer.alphaIsTransparency &&
                        settings.spriteAlignment == (int)SpriteAlignment.BottomCenter)
                        continue;

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }
        }

        private static void UpdateEnemyPrefabSprite(Sprite sprite)
        {
            string prefabPath = $"{PrefabDir}/Enemy.prefab";
            var prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var spriteRenderer = prefabContents.GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                    throw new InvalidOperationException($"Enemy prefab has no SpriteRenderer: {prefabPath}.");

                spriteRenderer.sprite = sprite;
                PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }

        private static void EnsureFolders()
        {
            string[] dirs = {
                "Assets/Art",
                "Assets/Art/Sheets",
                "Assets/Art/Sprites",
                "Assets/Art/Map",
                "Assets/Art/SVGs",
                "Assets/Animations", AnimDir, ControllerDir, PrefabDir, DataDir, "Assets/Scenes"
            };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    Directory.CreateDirectory(d);
                }
            }
            AssetDatabase.Refresh();
        }

        private static Dictionary<string, List<Sprite>> SliceAllSheets()
        {
            var result = new Dictionary<string, List<Sprite>>();
            if (!Directory.Exists(SheetsDir))
            {
                Debug.LogError($"Không tìm thấy thư mục {SheetsDir}");
                return result;
            }

            string[] files = Directory.GetFiles(SheetsDir, "*.png", SearchOption.TopDirectoryOnly);
            var factory = new SpriteDataProviderFactories();
            factory.Init();

            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = DefaultPPU;
                importer.maxTextureSize = 4096;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
                int cellW = srcW / ColumnsPerSheet;
                int cellH = srcH;

                var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
                dataProvider.InitSpriteEditorDataProvider();

                string baseName = Path.GetFileNameWithoutExtension(assetPath);
                var rects = new List<SpriteRect>(ColumnsPerSheet);
                var pairs = new List<SpriteNameFileIdPair>(ColumnsPerSheet);

                for (int i = 0; i < ColumnsPerSheet; i++)
                {
                    var guid = GUID.Generate();
                    string spriteName = $"{baseName}_{i}";
                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        rect = new Rect(i * cellW, 0, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 0.15f),
                        spriteID = guid
                    });
                    pairs.Add(new SpriteNameFileIdPair(spriteName, guid));
                }

                dataProvider.SetSpriteRects(rects.ToArray());
                var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (nameProvider != null)
                {
                    nameProvider.SetNameFileIdPairs(pairs);
                }

                dataProvider.Apply();
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();

                var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                    .OfType<Sprite>()
                    .OrderBy(s => ExtractSuffixIndex(s.name))
                    .ToList();

                result[baseName] = sprites;
            }

            return result;
        }

        private static int ExtractSuffixIndex(string name)
        {
            int idx = name.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(name.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static void ConfigureSingleSprites()
        {
            if (Directory.Exists(SpritesDir))
            {
                foreach (string file in Directory.GetFiles(SpritesDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 220f;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }

            if (Directory.Exists(MapDir))
            {
                foreach (string file in Directory.GetFiles(MapDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    importer.maxTextureSize = 4096;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }
        }

        private static Dictionary<string, AnimationClip> BuildAllClips(Dictionary<string, List<Sprite>> sheetSprites)
        {
            var clips = new Dictionary<string, AnimationClip>();

            foreach (var kv in sheetSprites)
            {
                string key = kv.Key;
                if (key.StartsWith("rat_mage_", StringComparison.Ordinal) ||
                    key.StartsWith("rat_flyer_", StringComparison.Ordinal) ||
                    key.StartsWith("rat_archer_", StringComparison.Ordinal))
                    continue;

                List<Sprite> frames = kv.Value;
                if (frames == null || frames.Count == 0) continue;

                bool isWalk = key.EndsWith("_walk_sheet");
                float fps = isWalk ? 10f : (key.Contains("_hit_") ? 14f : 12f);

                // Main clip
                clips[key] = CreateSpriteClip(key, frames, fps, isWalk);

                // Generate a single-frame Idle clip from frame 0 for characters/towers that start from attack/walk sheets
                if (key.EndsWith("_attack_sheet") || key.EndsWith("_walk_sheet"))
                {
                    string prefix = key.Replace("_attack_sheet", "").Replace("_walk_sheet", "");
                    string idleKey = $"{prefix}_idle";
                    if (!clips.ContainsKey(idleKey))
                    {
                        clips[idleKey] = CreateSpriteClip(idleKey, new List<Sprite> { frames[0] }, 4f, true);
                    }
                }
            }

            return clips;
        }

        private static List<Sprite> BuildKnightMouseWalkerClips(Dictionary<string, AnimationClip> clips)
        {
            List<Sprite> movementFrames = LoadKnightMouseFrames("01_Movement", "01_", 6);
            List<Sprite> attackFrames = LoadKnightMouseFrames("02_Attack", "02_", 6);
            List<Sprite> deathFrames = LoadKnightMouseFrames("03_Death", "03_", 6);

            clips["rat_walker_idle"] = CreateSpriteClip(
                "rat_walker_idle", new List<Sprite> { movementFrames[0] }, 4f, true);
            clips["rat_walker_walk_sheet"] = CreateSpriteClip(
                "rat_walker_walk_sheet", movementFrames, 10f, true);
            clips["rat_walker_attack_sheet"] = CreateSpriteClip(
                "rat_walker_attack_sheet", attackFrames, 8f, false);
            clips["rat_walker_thrust_sheet"] = clips["rat_walker_attack_sheet"];
            clips["rat_walker_hit_sheet"] = CreateSpriteClip(
                "rat_walker_hit_sheet", new List<Sprite> { movementFrames[0] }, 14f, false);
            clips["rat_walker_death_sheet"] = CreateSpriteClip(
                "rat_walker_death_sheet", deathFrames, 12f, false);

            return movementFrames;
        }

        private static List<Sprite> BuildDogRiderMouseClips(Dictionary<string, AnimationClip> clips)
        {
            List<Sprite> walkFrames = LoadDogRiderMouseFrames("di_bo", "di_bo_", 6);
            List<Sprite> attackFrames = LoadDogRiderMouseFrames("chien_dau", "chien_dau_", 6);
            List<Sprite> deathFrames = LoadDogRiderMouseFrames("chet", "chet_", 6);

            clips["dog_rider_mouse_idle"] = CreateSpriteClip(
                "dog_rider_mouse_idle", new List<Sprite> { walkFrames[0] }, 4f, true);
            clips["dog_rider_mouse_walk"] = CreateSpriteClip(
                "dog_rider_mouse_walk", walkFrames, 12f, true);
            clips["dog_rider_mouse_attack"] = CreateSpriteClip(
                "dog_rider_mouse_attack", attackFrames, 8f, false);
            clips["dog_rider_mouse_hit"] = CreateSpriteClip(
                "dog_rider_mouse_hit", new List<Sprite> { walkFrames[0] }, 14f, false);
            clips["dog_rider_mouse_death"] = CreateSpriteClip(
                "dog_rider_mouse_death", deathFrames, 12f, false);

            return walkFrames;
        }

        private static List<Sprite> LoadDogRiderMouseFrames(string actionFolder, string prefix, int count)
        {
            return LoadDogRiderMouseFramesFrom(DogRiderMouseDir, actionFolder, prefix, count);
        }

        private static List<Sprite> LoadDogRiderMouseFramesFrom(
            string root, string actionFolder, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{root}/{actionFolder}/{prefix}{i:D2}.png";
                Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Sprite>()
                    .OrderByDescending(candidate => candidate.rect.width * candidate.rect.height)
                    .FirstOrDefault();
                if (sprite == null)
                    throw new InvalidOperationException($"Missing DogRiderMouse sprite at {path}.");
                frames.Add(sprite);
            }

            return frames;
        }

        private static AnimatorOverrideController BuildDogRiderMouseOverride(
            AnimatorController enemyBaseCtrl, Dictionary<string, AnimationClip> clips)
        {
            var enemyOverride = CreateOverride("dog_rider_mouse_Override", enemyBaseCtrl);
            SetOverrideClip(enemyOverride, "Idle", clips, "dog_rider_mouse_idle");
            SetOverrideClip(enemyOverride, "Walk", clips, "dog_rider_mouse_walk");
            SetOverrideClip(enemyOverride, "Attack", clips, "dog_rider_mouse_attack");
            SetOverrideClip(enemyOverride, "Hit", clips, "dog_rider_mouse_hit");
            SetOverrideClip(enemyOverride, "Die", clips, "dog_rider_mouse_death");
            EditorUtility.SetDirty(enemyOverride);
            return enemyOverride;
        }

        private static EnemyData CreateDogRiderMouseData(
            Sprite defaultSprite, RuntimeAnimatorController enemyOverride)
        {
            return CreateEnemyData(
                "Enemy_DogRiderMouse", "Chuột Cưỡi Chó", false, 125f, 2f, 1f, 20, 2,
                AttackMotionType.Slash, 0.55f, 1.25f, null, defaultSprite, enemyOverride,
                defaultFacingLeft: false, visualScale: 0.3f);
        }

        // ArcherMouse uses separate six-frame walk, attack, arrow-flight, and death sequences.
        private static Dictionary<string, AnimationClip> BuildArcherMouseClips(out List<Sprite> walkFrames)
        {
            walkFrames = LoadArcherMouseFrames("01_di_bo", "di_bo_", 6);
            List<Sprite> bowFrames = LoadArcherMouseFrames("02_chien_dau", "chien_dau_", 6);
            List<Sprite> arrowFrames = LoadArcherMouseFrames("03_mui_ten", "mui_ten_", 6);
            List<Sprite> deathFrames = LoadArcherMouseFrames("04_chet", "chet_", 6);

            return new Dictionary<string, AnimationClip>
            {
                ["archer_mouse_walk"] = CreateSpriteClip("archer_mouse_walk", walkFrames, 9f, true),
                ["archer_mouse_attack_bow"] = CreateSpriteClip("archer_mouse_attack_bow", bowFrames, 10f, false),
                ["archer_mouse_arrow_vfx"] = CreateSpriteClip("archer_mouse_arrow_vfx", arrowFrames, 18f, true),
                ["archer_mouse_death"] = CreateSpriteClip("archer_mouse_death", deathFrames, 10f, false)
            };
        }

        private static void ConfigureArcherMouseSpriteImporters()
        {
            string[] actionFolders = { "01_di_bo", "02_chien_dau", "03_mui_ten", "04_chet" };
            foreach (string actionFolder in actionFolders)
            {
                string folder = $"{ArcherMouseDir}/{actionFolder}";
                if (!Directory.Exists(folder))
                    throw new DirectoryNotFoundException($"Missing ArcherMouse action folder: {folder}.");
                Vector2 pivot = actionFolder == "03_mui_ten"
                    ? new Vector2(0.5f, 0.5f)
                    : new Vector2(0.5f, 0f);

                foreach (string path in Directory.GetFiles(folder, "*.png").OrderBy(path => path, StringComparer.Ordinal))
                {
                    string assetPath = path.Replace('\\', '/');
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null)
                        throw new InvalidOperationException($"Could not load ArcherMouse sprite importer at {assetPath}.");

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.alphaIsTransparency = true;

                    importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                    var factories = new SpriteDataProviderFactories();
                    factories.Init();
                    var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
                    dataProvider.InitSpriteEditorDataProvider();

                    string spriteName = Path.GetFileNameWithoutExtension(assetPath);
                    SpriteRect[] existingRects = dataProvider.GetSpriteRects();
                    bool correctImport = existingRects.Length == 1 &&
                        existingRects[0].name == spriteName &&
                        existingRects[0].rect == new Rect(0f, 0f, width, height) &&
                        existingRects[0].alignment == SpriteAlignment.Custom &&
                        Vector2.Distance(existingRects[0].pivot, pivot) < 0.001f &&
                        importer.alphaIsTransparency;
                    if (correctImport)
                        continue;

                    var spriteId = GUID.Generate();
                    dataProvider.SetSpriteRects(new[]
                    {
                        new SpriteRect
                        {
                            name = spriteName,
                            rect = new Rect(0f, 0f, width, height),
                            alignment = SpriteAlignment.Custom,
                            pivot = pivot,
                            spriteID = spriteId
                        }
                    });
                    var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                    nameProvider?.SetNameFileIdPairs(new[] { new SpriteNameFileIdPair(spriteName, spriteId) });
                    dataProvider.Apply();
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }
        }

        private static List<Sprite> LoadArcherMouseFrames(string actionFolder, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{ArcherMouseDir}/{actionFolder}/{prefix}{i:D2}.png";
                string expectedName = Path.GetFileNameWithoutExtension(path);
                Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Sprite>()
                    .FirstOrDefault(candidate => candidate.name == expectedName);
                if (sprite == null)
                    throw new InvalidOperationException($"Missing ArcherMouse sprite at {path}.");
                frames.Add(sprite);
            }

            return frames;
        }

        private static AnimatorController BuildArcherMouseController(Dictionary<string, AnimationClip> clips)
        {
            string path = $"{ControllerDir}/rat_archer_Scarred.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var stateMachine = controller.layers[0].stateMachine;
            var walk = stateMachine.AddState("Walk");
            walk.motion = clips["archer_mouse_walk"];
            var attack = stateMachine.AddState("Attack");
            attack.motion = clips["archer_mouse_attack_bow"];
            var die = stateMachine.AddState("Die");
            die.motion = clips["archer_mouse_death"];
            stateMachine.defaultState = walk;

            var toAttack = stateMachine.AddAnyStateTransition(attack);
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toAttack.hasExitTime = false;
            toAttack.duration = 0f;

            var attackToWalk = attack.AddTransition(walk);
            attackToWalk.hasExitTime = true;
            attackToWalk.exitTime = 0.95f;
            attackToWalk.duration = 0f;

            var toDie = stateMachine.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            toDie.hasExitTime = false;
            toDie.duration = 0f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        [MenuItem("Tools/CatDog TD/Update Rat Archer to ArcherMouse Villain")]
        public static void UpdateRatArcherToArcherMouse()
        {
            RunRatArcherUpdate();
        }

        [InitializeOnLoadMethod]
        private static void AutoRunRatArcherUpdateOnce()
        {
            // Cờ sentinel: nếu file này tồn tại, chạy update một lần rồi xóa.
            // Dùng để chạy từ batch mode mà không cần bấm menu.
            string sentinel = "Library/PendingRatArcherUpdate.flag";
            if (System.IO.File.Exists(sentinel))
            {
                System.IO.File.Delete(sentinel);
                EditorApplication.delayCall += () =>
                {
                    try { RunRatArcherUpdate(); }
                    catch (Exception ex) { Debug.LogError($"RatArcher update failed: {ex}"); }
                };
            }
        }

        private static void RunRatArcherUpdate()
        {
            AssetDatabase.Refresh();
            ConfigureArcherMouseSpriteImporters();
            AssetDatabase.Refresh();

            var clips = BuildArcherMouseClips(out List<Sprite> walkFrames);
            string dataPath = $"{DataDir}/Enemy_RatArcher.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data == null)
                throw new InvalidOperationException($"Could not load enemy data at {dataPath}.");

            var animatorController = BuildArcherMouseController(clips);

            data.enemyName = "Chuột Xạ Thủ";
            data.defaultSprite = walkFrames[0];
            data.animatorController = animatorController;
            data.visualScale = 0.28f;
            data.defaultFacingLeft = false;
            data.attackMotion = AttackMotionType.Shoot;
            data.enemyProjectilePrefab = BuildArcherMouseArrowPrefab(clips["archer_mouse_arrow_vfx"]);
            data.showProjectileWhenAttackingBlocker = true;
            data.projectileSpawnOffset = new Vector2(0.85f, 0.95f);
            EditorUtility.SetDirty(data);

            AssetDatabase.SaveAssets();
            DeleteObsoleteRatArcherClips();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "ArcherMouse Villain đã cập nhật",
                "Rat Archer đã được thay bằng bộ ArcherMouse Villain: đi bộ, bắn cung, mũi tên và chết; mỗi trạng thái dùng đủ 6 frame.",
                "OK");
        }

        private static Projectile BuildArcherMouseArrowPrefab(AnimationClip arrowClip)
        {
            string path = $"{PrefabDir}/Proj_ArcherMouseArrow.prefab";
            var go = new GameObject("Proj_ArcherMouseArrow");
            go.transform.localScale = Vector3.one * 0.5f;

            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = GetClipFirstSprite(arrowClip);
            spriteRenderer.sortingOrder = 30;

            var projectile = go.AddComponent<Projectile>();
            var serializedProjectile = new SerializedObject(projectile);
            serializedProjectile.FindProperty("speed").floatValue = 9f;
            serializedProjectile.FindProperty("arcHeight").floatValue = 0f;
            Sprite[] arrowFrames = GetClipSprites(arrowClip);
            SerializedProperty flightFrames = serializedProjectile.FindProperty("defaultFlightFrames");
            flightFrames.arraySize = arrowFrames.Length;
            for (int i = 0; i < arrowFrames.Length; i++)
                flightFrames.GetArrayElementAtIndex(i).objectReferenceValue = arrowFrames[i];
            serializedProjectile.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            if (prefab == null)
                throw new InvalidOperationException($"Could not create ArcherMouse arrow prefab at {path}.");
            return prefab.GetComponent<Projectile>();
        }

        private static void DeleteObsoleteRatArcherClips()
        {
            string[] clipNames =
            {
                "rat_archer_attack_sheet",
                "rat_archer_death_sheet",
                "rat_archer_hit_sheet",
                "rat_archer_idle",
                "rat_archer_walk_sheet"
            };
            foreach (string clipName in clipNames)
            {
                string path = $"{AnimDir}/{clipName}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static Dictionary<string, AnimationClip> BuildFlyingMouseClips(out List<Sprite> flyFrames)
        {
            flyFrames = LoadFlyingMouseFrames("fly", "fly_", 6);
            List<Sprite> attackFrames = LoadFlyingMouseFrames("prepare_attack", "prepare_attack_", 6);
            List<Sprite> orbFrames = LoadFlyingMouseFrames("energy_orb", "energy_orb_", 5);
            List<Sprite> deathFrames = LoadFlyingMouseFrames("death", "death_", 6);

            return new Dictionary<string, AnimationClip>
            {
                ["flying_mouse_fly"] = CreateSpriteClip("flying_mouse_fly", flyFrames, 12f, true),
                ["flying_mouse_attack"] = CreateSpriteClip("flying_mouse_attack", attackFrames, 6f, false),
                ["flying_mouse_orb_vfx"] = CreateSpriteClip("flying_mouse_orb_vfx", orbFrames, 8f, true),
                ["flying_mouse_death"] = CreateSpriteClip("flying_mouse_death", deathFrames, 7f, false)
            };
        }

        private static List<Sprite> LoadFlyingMouseFrames(string actionFolder, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{FlyingMouseDir}/{actionFolder}/{prefix}{i:D2}.png";
                Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Sprite>()
                    .OrderByDescending(candidate => candidate.rect.width * candidate.rect.height)
                    .FirstOrDefault();
                if (sprite == null)
                    throw new InvalidOperationException($"Missing FlyingMouse sprite at {path}.");
                frames.Add(sprite);
            }

            return frames;
        }

        private static Projectile BuildBirdEnergyBoltPrefab()
        {
            string path = $"{PrefabDir}/Proj_BirdEnergyBolt.prefab";
            var go = new GameObject("Proj_BirdEnergyBolt");
            go.transform.localScale = Vector3.one * 0.48f;

            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = LoadFlyingMouseFrames("energy_orb", "energy_orb_", 5)[0];
            if (spriteRenderer.sprite == null)
                throw new InvalidOperationException("Could not load the energy projectile sprite.");
            spriteRenderer.color = Color.white;
            spriteRenderer.sortingOrder = 30;

            var projectile = go.AddComponent<Projectile>();
            var serializedProjectile = new SerializedObject(projectile);
            serializedProjectile.FindProperty("speed").floatValue = 5.5f;
            serializedProjectile.FindProperty("arcHeight").floatValue = 0f;
            serializedProjectile.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            if (prefab == null)
                throw new InvalidOperationException($"Could not create BirdEnergyBolt projectile prefab at {path}.");
            return prefab.GetComponent<Projectile>();
        }

        [MenuItem("Tools/CatDog TD/Update Rat Flyer to FlyingMouse")]
        public static void UpdateRatFlyerToFlyingMouse()
        {
            AssetDatabase.Refresh();

            var clips = BuildFlyingMouseClips(out List<Sprite> flyFrames);
            string dataPath = $"{DataDir}/Enemy_RatFlyer.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data == null)
                throw new InvalidOperationException($"Could not load enemy data at {dataPath}.");

            string overridePath = $"{ControllerDir}/rat_flyer_Override.overrideController";
            var animatorOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (animatorOverride == null)
                throw new InvalidOperationException($"Could not load animator override at {overridePath}.");

            SetOverrideClip(animatorOverride, "Idle", clips, "flying_mouse_fly");
            SetOverrideClip(animatorOverride, "Walk", clips, "flying_mouse_fly");
            SetOverrideClip(animatorOverride, "Attack", clips, "flying_mouse_attack");
            SetOverrideClip(animatorOverride, "Hit", clips, "flying_mouse_fly");
            SetOverrideClip(animatorOverride, "Die", clips, "flying_mouse_death");
            EditorUtility.SetDirty(animatorOverride);

            data.enemyName = "Chuột Cánh Dơi";
            data.despawnOnReachBase = false;
            data.attackMotion = AttackMotionType.Shoot;
            data.attackRange = 3f;
            data.defaultSprite = flyFrames[0];
            data.animatorController = animatorOverride;
            data.visualScale = 0.33f;
            data.defaultFacingLeft = false;
            data.enemyProjectilePrefab = BuildBirdEnergyBoltPrefab();
            data.showProjectileWhenAttackingBlocker = true;
            data.projectileSpawnOffset = new Vector2(1.2f, 0.75f);
            EditorUtility.SetDirty(data);

            AssetDatabase.SaveAssets();
            DeleteObsoleteRatFlyerClips();
            DeleteObsoleteMouseBirdClips();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "FlyingMouse đã cập nhật",
                "Rat Flyer đã dùng hoạt ảnh Fly, Prepare Attack và Death của FlyingMouse, kèm đạn năng lượng.",
                "OK");
        }

        private static void DeleteObsoleteMouseBirdClips()
        {
            string[] clipNames =
            {
                "mouse_bird_fly",
                "mouse_bird_attack_beam",
                "mouse_bird_beam_vfx",
                "mouse_bird_death"
            };
            foreach (string clipName in clipNames)
            {
                string path = $"{AnimDir}/{clipName}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static void DeleteObsoleteRatFlyerClips()
        {
            string[] clipNames =
            {
                "rat_flyer_attack_sheet",
                "rat_flyer_death_sheet",
                "rat_flyer_hit_sheet",
                "rat_flyer_idle",
                "rat_flyer_walk_sheet"
            };
            foreach (string clipName in clipNames)
            {
                string path = $"{AnimDir}/{clipName}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static Dictionary<string, AnimationClip> BuildMageMouseClips(out List<Sprite> idleFrames)
        {
            List<Sprite> walkFrames = LoadMageMouseFrames("01_Walk", "01_walk_", 6);
            idleFrames = walkFrames;
            List<Sprite> castFrames = LoadMageMouseFrames("02_Cast_Spell", "02_cast_spell_", 6);
            List<Sprite> boltFrames = LoadMageMouseFrames("03_Magic_Bolt_VFX", "03_magic_bolt_vfx_", 6);
            List<Sprite> deathFrames = LoadMageMouseFrames("04_Death_Ghost", "04_death_ghost_", 6);

            return new Dictionary<string, AnimationClip>
            {
                ["mage_mouse_idle"] = CreateSpriteClip("mage_mouse_idle", new List<Sprite> { idleFrames[0] }, 4f, true),
                ["mage_mouse_walk"] = CreateSpriteClip("mage_mouse_walk", walkFrames, 10f, true),
                ["mage_mouse_cast_spell"] = CreateSpriteClip("mage_mouse_cast_spell", castFrames, 8f, false),
                ["mage_mouse_magic_bolt_vfx"] = CreateSpriteClip("mage_mouse_magic_bolt_vfx", boltFrames, 12f, true),
                ["mage_mouse_death_ghost"] = CreateSpriteClip("mage_mouse_death_ghost", deathFrames, 10f, false)
            };
        }

        private static Dictionary<string, AnimationClip> BuildCatDefenseClips(
            out Sprite idleSprite, out Sprite towerSprite, out Sprite tower2Sprite)
        {
            // Cấp 1: sprite sheet mới gồm 3 hàng x 6 cột (walk, attack, death).
            List<Sprite> level1Frames = SliceCatDefenseLevel1Sheet();
            List<Sprite> walkFrames = level1Frames.GetRange(0, 6);
            List<Sprite> attackFrames = level1Frames.GetRange(6, 6);
            List<Sprite> deathFrames = level1Frames.GetRange(12, 6);

            idleSprite = walkFrames[0];

            // Tháp cấp 1: ảnh là sprite sheet 1 hàng gồm 6 frame animation.
            List<Sprite> towerFrames = SliceTowerSheet(CatDefenseTowerSpritePath, CatDefenseTowerFrameCount, CatDefenseTowerPixelsPerUnit);
            towerSprite = towerFrames[0];

            // Cấp 2 (catDefense2)
            List<Sprite> walkFrames2 = LoadCatDefenseFrames(CatDefense2Dir, "walk", "walk_", 8);
            List<Sprite> attackFrames2 = LoadCatDefenseFrames(CatDefense2Dir, "attack", "attack_", 8);
            List<Sprite> deathFrames2 = LoadCatDefenseFrames(CatDefense2Dir, "death", "death_", 6);

            List<Sprite> towerFrames2 = SliceTowerSheet(CatDefense2TowerSpritePath, CatDefenseTowerFrameCount, CatDefenseTowerPixelsPerUnit);
            tower2Sprite = towerFrames2[0];

            return new Dictionary<string, AnimationClip>
            {
                ["cat_defense_idle"] = CreateSpriteClip("cat_defense_idle", new List<Sprite> { idleSprite }, 4f, true),
                ["cat_defense_walk"] = CreateSpriteClip("cat_defense_walk", walkFrames, 10f, true),
                ["cat_defense_attack"] = CreateSpriteClip("cat_defense_attack", attackFrames, 12f, false),
                ["cat_defense_death"] = CreateSpriteClip("cat_defense_death", deathFrames, 10f, false),

                ["cat_defense2_idle"] = CreateSpriteClip("cat_defense2_idle", new List<Sprite> { walkFrames2[0] }, 4f, true),
                ["cat_defense2_walk"] = CreateSpriteClip("cat_defense2_walk", walkFrames2, 10f, true),
                ["cat_defense2_attack"] = CreateSpriteClip("cat_defense2_attack", attackFrames2, 12f, false),
                ["cat_defense2_death"] = CreateSpriteClip("cat_defense2_death", deathFrames2, 10f, false),

                ["tower_lv1"] = CreateSpriteClip("tower_lv1", towerFrames, 8f, true),
                ["tower_lv2"] = CreateSpriteClip("tower_lv2", towerFrames2, 8f, true)
            };
        }

        // Cắt sprite sheet 1 hàng (frameCount cột) thành các Sprite con, sắp theo trục X.
        private static List<Sprite> SliceTowerSheet(string path, int frameCount, float pixelsPerUnit)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException($"Missing tower sprite sheet at {path}.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            float cellWidth = width / (float)frameCount;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            string baseName = Path.GetFileNameWithoutExtension(path);
            var rects = new List<SpriteRect>(frameCount);
            var nameFileIdPairs = new List<SpriteNameFileIdPair>(frameCount);
            for (int i = 0; i < frameCount; i++)
            {
                string spriteName = $"{baseName}_{i}";
                var spriteId = GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = spriteName,
                    rect = new Rect(i * cellWidth, 0f, cellWidth, height),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.12f),
                    spriteID = spriteId
                });
                nameFileIdPairs.Add(new SpriteNameFileIdPair(spriteName, spriteId));
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(nameFileIdPairs);
            dataProvider.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.rect.x)
                .ToList();
            if (sprites.Count != frameCount)
                throw new InvalidOperationException($"Tower sheet {path} should have {frameCount} sprites, found {sprites.Count}.");
            return sprites;
        }

        private static List<Sprite> LoadCatDefenseFrames(string directory, string action, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{directory}/{action}/{prefix}{i:D2}.png";
                Sprite sprite = LoadSingleSprite(path);
                if (sprite == null)
                    throw new InvalidOperationException($"Missing CatDefense {action} frame at {path}.");
                frames.Add(sprite);
            }
            return frames;
        }

        private static List<Sprite> SliceCatDefenseLevel1Sheet()
        {
            TextureImporter importer = AssetImporter.GetAtPath(CatDefenseLevel1SheetPath) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException($"Missing CatDefense level 1 sprite sheet at {CatDefenseLevel1SheetPath}.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            const int columns = 6;
            const int rows = 3;
            float cellWidth = width / (float)columns;
            float cellHeight = height / (float)rows;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            string baseName = Path.GetFileNameWithoutExtension(CatDefenseLevel1SheetPath);
            var rects = new List<SpriteRect>(columns * rows);
            var nameFileIdPairs = new List<SpriteNameFileIdPair>(columns * rows);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    // Sprite rect coordinates start at the bottom-left; the source sheet is top-first.
                    int sourceRow = rows - 1 - row;
                    string spriteName = $"cat_defense1_{row}_{column}";
                    var spriteId = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        rect = new Rect(column * cellWidth, sourceRow * cellHeight, cellWidth, cellHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 0.12f),
                        spriteID = spriteId
                    });
                    nameFileIdPairs.Add(new SpriteNameFileIdPair(spriteName, spriteId));
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(nameFileIdPairs);
            dataProvider.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(CatDefenseLevel1SheetPath)
                .OfType<Sprite>()
                .OrderByDescending(sprite => sprite.rect.y)
                .ThenBy(sprite => sprite.rect.x)
                .ToList();
            if (sprites.Count != columns * rows)
                throw new InvalidOperationException($"CatDefense level 1 sheet should have {columns * rows} sprites, found {sprites.Count}.");
            return sprites;
        }

        private static List<Sprite> LoadMageMouseFrames(string actionFolder, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{MageMouseDir}/{actionFolder}/{prefix}{i:D2}.png";
                Sprite sprite = LoadFirstSprite(path);
                if (sprite == null)
                {
                    // Chỉ reimport khi texture chưa có sprite con (vd: walk mới import).
                    EnsureSingleSpriteImport(path);
                    sprite = LoadFirstSprite(path);
                }
                if (sprite == null)
                    throw new InvalidOperationException($"Missing MageMouse sprite at {path}.");
                frames.Add(sprite);
            }

            return frames;
        }

        private static Sprite LoadFirstSprite(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderByDescending(candidate => candidate.rect.width * candidate.rect.height)
                .FirstOrDefault();
        }

        private static Sprite LoadSingleSprite(string path, float pixelsPerUnit = 100f)
        {
            Sprite sprite = LoadFirstSprite(path);
            if (sprite == null)
            {
                EnsureSingleSpriteImport(path, pixelsPerUnit);
                sprite = LoadFirstSprite(path);
            }
            else
            {
                EnsureSingleSpriteImport(path, pixelsPerUnit);
                sprite = LoadFirstSprite(path);
            }
            return sprite;
        }

        // Ép texture import thành Sprite (Single) với PPU chỉ định để LoadAllAssetsAtPath trả về 1 sprite.
        private static void EnsureSingleSpriteImport(string path, float pixelsPerUnit = 100f)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool needsReimport = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit);
            if (!needsReimport)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildMageMouseProjectileController(AnimationClip boltClip)
        {
            string path = $"{ControllerDir}/mage_mouse_projectile.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            var stateMachine = controller.layers[0].stateMachine;
            AnimatorState state = stateMachine.states
                .Select(child => child.state)
                .FirstOrDefault(existing => existing != null);
            if (state == null)
                state = stateMachine.AddState("MagicBolt");

            state.name = "MagicBolt";
            state.motion = boltClip;
            foreach (var child in stateMachine.states)
            {
                if (child.state != state)
                    stateMachine.RemoveState(child.state);
            }

            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Projectile BuildMageMouseBoltPrefab(AnimationClip boltClip, RuntimeAnimatorController controller)
        {
            string path = $"{PrefabDir}/Proj_MageMouseBolt.prefab";
            var go = new GameObject("Proj_MageMouseBolt");
            go.transform.localScale = Vector3.one * 0.35f;

            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = GetClipFirstSprite(boltClip);
            spriteRenderer.sortingOrder = 30;

            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var projectile = go.AddComponent<Projectile>();
            var serializedProjectile = new SerializedObject(projectile);
            serializedProjectile.FindProperty("speed").floatValue = 7.5f;
            serializedProjectile.FindProperty("arcHeight").floatValue = 0f;
            serializedProjectile.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            if (prefab == null)
                throw new InvalidOperationException($"Could not create MageMouse projectile prefab at {path}.");
            return prefab.GetComponent<Projectile>();
        }

        private static Sprite GetClipFirstSprite(AnimationClip clip)
        {
            Sprite[] sprites = GetClipSprites(clip);
            if (sprites.Length == 0)
                throw new InvalidOperationException($"Animation clip has no first sprite frame: {clip.name}.");
            return sprites[0];
        }

        private static Sprite[] GetClipSprites(AnimationClip clip)
        {
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .FirstOrDefault(candidate => candidate.type == typeof(SpriteRenderer) &&
                    candidate.propertyName == "m_Sprite");
            if (binding.type == null)
                throw new InvalidOperationException($"Animation clip has no SpriteRenderer frames: {clip.name}.");

            ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (frames == null || frames.Length == 0)
                return Array.Empty<Sprite>();
            return frames.Select(frame => frame.value as Sprite).Where(sprite => sprite != null).ToArray();
        }

        private static void DeleteObsoleteRatMageClips()
        {
            string[] clipNames =
            {
                "rat_mage_attack_sheet",
                "rat_mage_death_sheet",
                "rat_mage_hit_sheet",
                "rat_mage_idle",
                "rat_mage_walk_sheet"
            };
            foreach (string clipName in clipNames)
            {
                string path = $"{AnimDir}/{clipName}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static List<Sprite> LoadKnightMouseFrames(string actionFolder, string prefix, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 1; i <= count; i++)
            {
                string path = $"{KnightMouseDir}/{actionFolder}/{prefix}{i:D2}.png";
                Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Sprite>()
                    .OrderByDescending(candidate => candidate.rect.width * candidate.rect.height)
                    .FirstOrDefault();
                if (sprite == null)
                    throw new InvalidOperationException($"Missing KnightMouse sprite at {path}.");
                frames.Add(sprite);
            }

            return frames;
        }

        private static AnimationClip CreateSpriteClip(string clipName, List<Sprite> frames, float fps, bool loop)
        {
            string path = $"{AnimDir}/{clipName}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.frameRate = fps;
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            var keyframes = new ObjectReferenceKeyframe[frames.Count];
            float dt = 1f / fps;
            for (int i = 0; i < frames.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe { time = i * dt, value = frames[i] };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip AddPlaceholderState(AnimatorStateMachine sm, string stateName, AnimatorController parentCtrl)
        {
            var clip = new AnimationClip { name = stateName };
            AssetDatabase.AddObjectToAsset(clip, parentCtrl);
            var state = sm.AddState(stateName);
            state.motion = clip;
            return clip;
        }

        private static void EnsureThrustState(AnimatorController ctrl, AnimatorStateMachine sm)
        {
            AnimatorState idle = sm.states.First(s => s.state.name == "Idle").state;
            AnimatorState thrust = sm.states.FirstOrDefault(s => s.state.name == "Thrust").state;
            if (thrust == null)
            {
                AddPlaceholderState(sm, "Thrust", ctrl);
                thrust = sm.states.First(s => s.state.name == "Thrust").state;
            }

            if (!thrust.transitions.Any(t => t.destinationState == idle))
            {
                var toIdle = thrust.AddTransition(idle);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.95f;
                toIdle.duration = 0f;
            }

            EditorUtility.SetDirty(ctrl);
        }

        private static AnimatorController BuildTowerBaseController()
        {
            string path = $"{ControllerDir}/Tower_Base.controller";
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackType", AnimatorControllerParameterType.Int);

            var sm = ctrl.layers[0].stateMachine;
            AddPlaceholderState(sm, "Idle", ctrl);
            AddPlaceholderState(sm, "Attack", ctrl);
            var idle = sm.states.First(s => s.state.name == "Idle").state;
            var attack = sm.states.First(s => s.state.name == "Attack").state;
            sm.defaultState = idle;

            var toAttack = idle.AddTransition(attack);
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toAttack.hasExitTime = false;
            toAttack.duration = 0f;

            var toIdle = attack.AddTransition(idle);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 0.95f;
            toIdle.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController BuildKnightBaseController()
        {
            string path = $"{ControllerDir}/Knight_Base.controller";
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            AddPlaceholderState(sm, "Idle", ctrl);
            AddPlaceholderState(sm, "Attack", ctrl);
            AddPlaceholderState(sm, "Hit", ctrl);
            AddPlaceholderState(sm, "Die", ctrl);
            var idle = sm.states.First(s => s.state.name == "Idle").state;
            var attack = sm.states.First(s => s.state.name == "Attack").state;
            var hit = sm.states.First(s => s.state.name == "Hit").state;
            var die = sm.states.First(s => s.state.name == "Die").state;
            sm.defaultState = idle;

            var toAtk = idle.AddTransition(attack);
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toAtk.hasExitTime = false;
            toAtk.duration = 0f;

            var atkBack = attack.AddTransition(idle);
            atkBack.hasExitTime = true;
            atkBack.exitTime = 0.95f;
            atkBack.duration = 0f;

            var toHit = sm.AddAnyStateTransition(hit);
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            toHit.hasExitTime = false;
            toHit.duration = 0f;

            var hitBack = hit.AddTransition(idle);
            hitBack.hasExitTime = true;
            hitBack.exitTime = 0.9f;
            hitBack.duration = 0f;

            var toDie = sm.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            toDie.hasExitTime = false;
            toDie.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController BuildEnemyBaseController()
        {
            string path = $"{ControllerDir}/Enemy_Base.controller";
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackType", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            AddPlaceholderState(sm, "Idle", ctrl);
            AddPlaceholderState(sm, "Walk", ctrl);
            AddPlaceholderState(sm, "Attack", ctrl);
            AddPlaceholderState(sm, "Hit", ctrl);
            AddPlaceholderState(sm, "Die", ctrl);
            var idle = sm.states.First(s => s.state.name == "Idle").state;
            var walk = sm.states.First(s => s.state.name == "Walk").state;
            var attack = sm.states.First(s => s.state.name == "Attack").state;
            var hit = sm.states.First(s => s.state.name == "Hit").state;
            var die = sm.states.First(s => s.state.name == "Die").state;
            sm.defaultState = walk;
            EnsureThrustState(ctrl, sm);

            var idleToWalk = idle.AddTransition(walk);
            idleToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            idleToWalk.hasExitTime = false;
            idleToWalk.duration = 0f;

            var walkToIdle = walk.AddTransition(idle);
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            walkToIdle.hasExitTime = false;
            walkToIdle.duration = 0f;

            var anyToAtk = sm.AddAnyStateTransition(attack);
            anyToAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToAtk.hasExitTime = false;
            anyToAtk.duration = 0f;

            var atkToIdle = attack.AddTransition(idle);
            atkToIdle.hasExitTime = true;
            atkToIdle.exitTime = 0.95f;
            atkToIdle.duration = 0f;

            var anyToHit = sm.AddAnyStateTransition(hit);
            anyToHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            anyToHit.hasExitTime = false;
            anyToHit.duration = 0f;

            var hitToWalk = hit.AddTransition(walk);
            hitToWalk.hasExitTime = true;
            hitToWalk.exitTime = 0.9f;
            hitToWalk.duration = 0f;

            var anyToDie = sm.AddAnyStateTransition(die);
            anyToDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            anyToDie.hasExitTime = false;
            anyToDie.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static Dictionary<string, AnimatorOverrideController> BuildAllOverrideControllers(
            AnimatorController towerBase,
            AnimatorController knightBase,
            AnimatorController enemyBase,
            Dictionary<string, AnimationClip> clips)
        {
            var map = new Dictionary<string, AnimatorOverrideController>();

            // Ranged/Throw towers (Attack + Idle)
            string[] towerKeys = {
                "archer", "archer_dog_lv2", "archer_dog_lv3_fire", "archer_dog_lv3_ice", "archer_dog_lv3_earth",
                "mage", "mage_cat_lv2", "mage_cat_lv3_fire", "mage_cat_lv3_ice", "mage_cat_lv3_earth",
                "stone", "stone_cat_lv2", "stone_cat_lv3_fire", "stone_cat_lv3_ice", "stone_cat_lv3_earth"
            };

            foreach (string k in towerKeys)
            {
                var ovr = CreateOverride($"{k}_Override", towerBase);
                SetOverrideClip(ovr, "Idle", clips, $"{k}_idle");
                SetOverrideClip(ovr, "Attack", clips, $"{k}_attack_sheet");
                EditorUtility.SetDirty(ovr);
                map[k] = ovr;
            }

            // KnightDog uses the CatDefense unit animations; tower artwork stays a static fort.
            // Cấp 1 dùng catDefense1, cấp 2 & 3 dùng catDefense2.
            string[] knightKeys =
            {
                "knight_lv1", "knight_lv2", "knight_lv3_fire", "knight_lv3_ice", "knight_lv3_earth"
            };
            foreach (string key in knightKeys)
            {
                bool level1 = key == "knight_lv1";
                string prefix = level1 ? "cat_defense" : "cat_defense2";
                var ovr = CreateOverride($"{key}_Override", knightBase);
                SetOverrideClip(ovr, "Idle", clips, $"{prefix}_idle");
                SetOverrideClip(ovr, "Walk", clips, $"{prefix}_walk");
                SetOverrideClip(ovr, "Attack", clips, $"{prefix}_attack");
                SetOverrideClip(ovr, "Hit", clips, $"{prefix}_idle");
                SetOverrideClip(ovr, "Die", clips, $"{prefix}_death");
                EditorUtility.SetDirty(ovr);
                map[key] = ovr;
            }

            // Thân tháp KnightDog có animation riêng (dùng Tower_Base, chỉ cần Idle loop).
            string[] towerBuildingKeys =
            {
                "knight_tower_lv1", "knight_tower_lv2",
                "knight_tower_lv3_fire", "knight_tower_lv3_ice", "knight_tower_lv3_earth"
            };
            foreach (string key in towerBuildingKeys)
            {
                bool level1 = key == "knight_tower_lv1";
                string clipName = level1 ? "tower_lv1" : "tower_lv2";
                var ovr = CreateOverride($"{key}_Override", towerBase);
                SetOverrideClip(ovr, "Idle", clips, clipName);
                SetOverrideClip(ovr, "Attack", clips, clipName);
                EditorUtility.SetDirty(ovr);
                map[key] = ovr;
            }
            string[] ratKeys = { "rat_walker", "rat_flyer", "rat_archer", "rat_mage" };
            foreach (string rk in ratKeys)
            {
                var ovr = CreateOverride($"{rk}_Override", enemyBase);
                if (rk == "rat_archer")
                {
                    SetOverrideClip(ovr, "Idle", clips, "archer_mouse_walk");
                    SetOverrideClip(ovr, "Walk", clips, "archer_mouse_walk");
                    SetOverrideClip(ovr, "Attack", clips, "archer_mouse_attack_bow");
                    SetOverrideClip(ovr, "Hit", clips, "archer_mouse_walk");
                    SetOverrideClip(ovr, "Die", clips, "archer_mouse_death");
                    EditorUtility.SetDirty(ovr);
                    map[rk] = ovr;
                    continue;
                }

                if (rk == "rat_flyer")
                {
                    SetOverrideClip(ovr, "Idle", clips, "flying_mouse_fly");
                    SetOverrideClip(ovr, "Walk", clips, "flying_mouse_fly");
                    SetOverrideClip(ovr, "Attack", clips, "flying_mouse_attack");
                    SetOverrideClip(ovr, "Hit", clips, "flying_mouse_fly");
                    SetOverrideClip(ovr, "Die", clips, "flying_mouse_death");
                    EditorUtility.SetDirty(ovr);
                    map[rk] = ovr;
                    continue;
                }

                if (rk == "rat_mage")
                {
                    SetOverrideClip(ovr, "Idle", clips, "mage_mouse_idle");
                    SetOverrideClip(ovr, "Walk", clips, "mage_mouse_walk");
                    SetOverrideClip(ovr, "Attack", clips, "mage_mouse_cast_spell");
                    SetOverrideClip(ovr, "Hit", clips, "mage_mouse_idle");
                    SetOverrideClip(ovr, "Die", clips, "mage_mouse_death_ghost");
                    EditorUtility.SetDirty(ovr);
                    map[rk] = ovr;
                    continue;
                }

                SetOverrideClip(ovr, "Idle", clips, $"{rk}_idle");
                SetOverrideClip(ovr, "Walk", clips, $"{rk}_walk_sheet");
                SetOverrideClip(ovr, "Attack", clips, $"{rk}_attack_sheet");
                if (rk == "rat_walker")
                    SetOverrideClip(ovr, "Thrust", clips, "rat_walker_thrust_sheet");
                SetOverrideClip(ovr, "Hit", clips, $"{rk}_hit_sheet");
                SetOverrideClip(ovr, "Die", clips, $"{rk}_death_sheet");
                EditorUtility.SetDirty(ovr);
                map[rk] = ovr;
            }

            return map;
        }

        private static AnimatorOverrideController CreateOverride(string name, AnimatorController baseCtrl)
        {
            string path = $"{ControllerDir}/{name}.overrideController";
            var ovr = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (ovr == null)
            {
                ovr = new AnimatorOverrideController(baseCtrl);
                AssetDatabase.CreateAsset(ovr, path);
            }
            else
            {
                ovr.runtimeAnimatorController = baseCtrl;
            }
            return ovr;
        }

        private static void SetOverrideClip(AnimatorOverrideController ovr, string stateClipName, Dictionary<string, AnimationClip> clips, string clipKey)
        {
            if (!clips.TryGetValue(clipKey, out var targetClip) || targetClip == null) return;
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            ovr.GetOverrides(pairs);
            for (int i = 0; i < pairs.Count; i++)
            {
                if (pairs[i].Key != null && pairs[i].Key.name.Equals(stateClipName, StringComparison.OrdinalIgnoreCase))
                {
                    pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, targetClip);
                }
            }
            ovr.ApplyOverrides(pairs);
        }

        private static Projectile BuildProjectilePrefab(string prefabName, string spritePath, float speed, float arcHeight)
        {
            string path = $"{PrefabDir}/{prefabName}.prefab";
            var go = new GameObject(prefabName);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = 30;

            var proj = go.AddComponent<Projectile>();
            var so = new SerializedObject(proj);
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("arcHeight").floatValue = arcHeight;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Projectile>();
        }

        private static KnightDefender BuildKnightDefenderPrefab(RuntimeAnimatorController baseCtrl, Sprite defaultSprite)
        {
            string path = $"{PrefabDir}/KnightDefender.prefab";
            var go = new GameObject("KnightDefender");
            go.transform.localScale = Vector3.one * 0.5f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = defaultSprite;
            sr.sortingOrder = 16;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = baseCtrl;

            var def = go.AddComponent<KnightDefender>();
            var hpBar = CreateWorldHealthBar(go.transform, new Vector3(0f, 1.35f, 0f), new Color(0.2f, 0.85f, 0.3f, 1f), out var fillImg);

            var so = new SerializedObject(def);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("hpFillImage").objectReferenceValue = fillImg;
            so.FindProperty("hpBarRoot").objectReferenceValue = hpBar;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<KnightDefender>();
        }

        private static Tower BuildTowerPrefab(RuntimeAnimatorController baseCtrl, KnightDefender knightPrefab)
        {
            string path = $"{PrefabDir}/Tower.prefab";
            var go = new GameObject("Tower");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = baseCtrl;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.65f;

            var lr = go.AddComponent<LineRenderer>();
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            lr.startColor = new Color(1f, 1f, 1f, 0.45f);
            lr.endColor = new Color(1f, 1f, 1f, 0.45f);
            lr.sortingOrder = 5;
            lr.enabled = false;

            var firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(go.transform);
            firePoint.localPosition = new Vector3(0f, 0.6f, 0f);

            var tower = go.AddComponent<Tower>();
            var so = new SerializedObject(tower);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("firePoint").objectReferenceValue = firePoint;
            so.FindProperty("rangeCircle").objectReferenceValue = lr;
            so.FindProperty("knightDefenderPrefab").objectReferenceValue = knightPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Tower>();
        }

        private static TowerSpot BuildTowerSpotPrefab()
        {
            string path = $"{PrefabDir}/TowerSpot.prefab";
            var go = new GameObject("TowerSpot");
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite buildPadSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{MapDir}/build_pad.png");
            sr.sprite = buildPadSprite;
            sr.sortingOrder = 2;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.45f;
            col.isTrigger = true;

            var spot = go.AddComponent<TowerSpot>();
            var spotSO = new SerializedObject(spot);
            spotSO.FindProperty("defaultBuildPadSprite").objectReferenceValue = buildPadSprite;
            spotSO.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<TowerSpot>();
        }

        private static Enemy BuildEnemyPrefab(RuntimeAnimatorController baseCtrl, Sprite defaultSprite)
        {
            string path = $"{PrefabDir}/Enemy.prefab";
            var go = new GameObject("Enemy");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = defaultSprite;
            sr.sortingOrder = 15;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = baseCtrl;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.45f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var enemy = go.AddComponent<Enemy>();
            var hpBar = CreateWorldHealthBar(go.transform, new Vector3(0f, 1.35f, 0f), new Color(0.92f, 0.22f, 0.22f, 1f), out var fillImg);

            var so = new SerializedObject(enemy);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("hpFillImage").objectReferenceValue = fillImg;
            so.FindProperty("hpBarRoot").objectReferenceValue = hpBar;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<Enemy>();
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            string path = $"{SpritesDir}/UI_White.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject CreateWorldHealthBar(Transform parent, Vector3 localPos, Color fillColor, out Image fillImage)
        {
            Sprite whiteSprite = GetOrCreateWhiteSprite();

            var canvasGo = new GameObject("HP_Canvas");
            canvasGo.transform.SetParent(parent);
            canvasGo.transform.localPosition = localPos;
            canvasGo.transform.localScale = Vector3.one * 0.01f;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 40;

            var bgGo = new GameObject("BG");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = whiteSprite;
            bgImg.color = new Color(0f, 0f, 0f, 0.65f);
            bgImg.rectTransform.sizeDelta = new Vector2(100f, 14f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            fillImage = fillGo.AddComponent<Image>();
            fillImage.sprite = whiteSprite;
            fillImage.color = fillColor;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 1f;
            fillImage.rectTransform.sizeDelta = new Vector2(96f, 10f);

            return canvasGo;
        }

        private static TowerData CreateDogArcherData(
            Dictionary<string, List<Sprite>> sheets,
            Dictionary<string, AnimatorOverrideController> ovr,
            Projectile arrowProj)
        {
            var data = GetOrCreateAsset<TowerData>($"{DataDir}/Tower_DogArcher.asset");
            data.category = TowerCategory.DogArcher;
            data.displayName = "Chó Cung Thủ";
            data.isBarracksTower = false;

            data.level1 = MakeRangedTier("Cấp 1", ElementType.None, 70, 45, 16f, 3.6f, 1.35f, 0f, 0f, 0f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_attack_sheet"), ovr["archer"]);
            data.level2 = MakeRangedTier("Cấp 2", ElementType.None, 100, 110, 26f, 4.1f, 1.65f, 0f, 0f, 0f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv2_attack_sheet"), ovr["archer_dog_lv2"]);
            Sprite darkCatIdle = GetFirstSpriteAtPath("Assets/Resources/CatArcher/Lv3Shadow/meo/meo_1_dung_yen_01.png");
            var darkBranch = MakeRangedTier(
                "Bóng tối", ElementType.Dark, 160, 215, 48f, 4.3f, 1.5f, 0f, 0.4f, 1.1f,
                AttackMotionType.Shoot, arrowProj, darkCatIdle, null);
            darkBranch.icon = GetFirstSpriteAtPath("Assets/Resources/CatArcher/Lv3Shadow/thap/thap_bong_toi.png")
                ?? darkCatIdle;
            darkBranch.projectileSprite = GetFirstSpriteAtPath("Assets/Resources/CatArcher/Lv3Shadow/fx/mui_ten_bong.png");
            darkBranch.skillSprite = null;
            data.level3Branches = new List<TowerTierStats>
            {
                MakeRangedTier("Lửa", ElementType.Fire, 155, 210, 40f, 4.4f, 1.8f, 0.7f, 14f, 3.0f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv3_fire_attack_sheet"), ovr["archer_dog_lv3_fire"]),
                MakeRangedTier("Băng", ElementType.Ice, 145, 200, 34f, 4.5f, 1.75f, 0f, 0.42f, 2.8f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv3_ice_attack_sheet"), ovr["archer_dog_lv3_ice"]),
                darkBranch
            };

            EditorUtility.SetDirty(data);
            return data;
        }

        private static TowerData CreateCatMageData(
            Dictionary<string, List<Sprite>> sheets,
            Dictionary<string, AnimatorOverrideController> ovr,
            Projectile orbProj)
        {
            var data = GetOrCreateAsset<TowerData>($"{DataDir}/Tower_CatMage.asset");
            data.category = TowerCategory.CatMage;
            data.displayName = "Mèo Pháp Sư";
            data.isBarracksTower = false;

            data.level1 = MakeRangedTier("Cấp 1", ElementType.None, 90, 55, 24f, 3.3f, 0.9f, 0.8f, 0f, 0f, AttackMotionType.Shoot, orbProj, GetFirstFrame(sheets, "mage_attack_sheet"), ovr["mage"]);
            data.level2 = MakeRangedTier("Cấp 2", ElementType.None, 120, 130, 38f, 3.7f, 1.05f, 1.0f, 0f, 0f, AttackMotionType.Shoot, orbProj, GetFirstFrame(sheets, "mage_cat_lv2_attack_sheet"), ovr["mage_cat_lv2"]);
            data.level3Branches = new List<TowerTierStats>
            {
                MakeRangedTier("Lửa", ElementType.Fire, 175, 240, 56f, 4.0f, 1.15f, 1.3f, 18f, 3.2f, AttackMotionType.Shoot, orbProj, GetFirstFrame(sheets, "mage_cat_lv3_fire_attack_sheet"), ovr["mage_cat_lv3_fire"]),
                MakeRangedTier("Băng", ElementType.Ice, 165, 230, 46f, 4.1f, 1.1f, 1.3f, 0.5f, 3.0f, AttackMotionType.Shoot, orbProj, GetFirstFrame(sheets, "mage_cat_lv3_ice_attack_sheet"), ovr["mage_cat_lv3_ice"]),
                MakeRangedTier("Đất", ElementType.Earth, 180, 245, 65f, 3.9f, 0.95f, 1.4f, 0.45f, 1.3f, AttackMotionType.Shoot, orbProj, GetFirstFrame(sheets, "mage_cat_lv3_earth_attack_sheet"), ovr["mage_cat_lv3_earth"])
            };

            EditorUtility.SetDirty(data);
            return data;
        }

        private static TowerData CreateStoneCatData(
            Dictionary<string, List<Sprite>> sheets,
            Dictionary<string, AnimatorOverrideController> ovr,
            Projectile stoneProj)
        {
            var data = GetOrCreateAsset<TowerData>($"{DataDir}/Tower_StoneCat.asset");
            data.category = TowerCategory.StoneCat;
            data.displayName = "Mèo Ném Đá";
            data.isBarracksTower = false;

            data.level1 = MakeRangedTier("Cấp 1", ElementType.None, 95, 60, 32f, 3.5f, 0.65f, 1.25f, 0f, 0f, AttackMotionType.Throw, stoneProj, GetFirstFrame(sheets, "stone_attack_sheet"), ovr["stone"]);
            data.level1.canHitFlying = false;

            data.level2 = MakeRangedTier("Cấp 2", ElementType.None, 130, 140, 50f, 3.9f, 0.75f, 1.5f, 0f, 0f, AttackMotionType.Throw, stoneProj, GetFirstFrame(sheets, "stone_cat_lv2_attack_sheet"), ovr["stone_cat_lv2"]);
            data.level2.canHitFlying = false;

            var fire = MakeRangedTier("Lửa", ElementType.Fire, 185, 260, 72f, 4.2f, 0.85f, 1.8f, 20f, 3.5f, AttackMotionType.Throw, stoneProj, GetFirstFrame(sheets, "stone_cat_lv3_fire_attack_sheet"), ovr["stone_cat_lv3_fire"]);
            var ice = MakeRangedTier("Băng", ElementType.Ice, 175, 250, 62f, 4.2f, 0.85f, 1.8f, 0.48f, 3.0f, AttackMotionType.Throw, stoneProj, GetFirstFrame(sheets, "stone_cat_lv3_ice_attack_sheet"), ovr["stone_cat_lv3_ice"]);
            var earth = MakeRangedTier("Đất", ElementType.Earth, 195, 270, 90f, 4.1f, 0.8f, 2.0f, 0.55f, 1.5f, AttackMotionType.Throw, stoneProj, GetFirstFrame(sheets, "stone_cat_lv3_earth_attack_sheet"), ovr["stone_cat_lv3_earth"]);
            fire.canHitFlying = ice.canHitFlying = earth.canHitFlying = false;

            data.level3Branches = new List<TowerTierStats> { fire, ice, earth };
            EditorUtility.SetDirty(data);
            return data;
        }

        private static TowerData CreateKnightDogData(
            Dictionary<string, List<Sprite>> sheets,
            Dictionary<string, AnimatorOverrideController> ovr)
        {
            var data = GetOrCreateAsset<TowerData>($"{DataDir}/Tower_KnightDog.asset");
            data.category = TowerCategory.KnightDog;
            data.displayName = "Chó Hiệp Sĩ";
            data.isBarracksTower = true;

            Sprite towerSprite = catDefenseTowerSprite != null ? catDefenseTowerSprite : catDefenseIdleSprite;
            Sprite towerSprite2 = catDefense2TowerSprite != null ? catDefense2TowerSprite : towerSprite;
            data.level1 = MakeBarracksTier("Cấp 1", ElementType.None, 80, 50, 14f, 2.8f, 1.1f, 1, 180f, 4f, 6f, 0f, 0f, towerSprite, ovr["knight_lv1"], ovr["knight_tower_lv1"]);
            data.level2 = MakeBarracksTier("Cấp 2", ElementType.None, 115, 120, 22f, 3.0f, 1.25f, 2, 260f, 7f, 5.5f, 0f, 0f, towerSprite2, ovr["knight_lv2"], ovr["knight_tower_lv2"]);
            data.level3Branches = new List<TowerTierStats>
            {
                MakeBarracksTier("Lửa", ElementType.Fire, 170, 230, 36f, 3.2f, 1.4f, 2, 340f, 9f, 5f, 15f, 3f, towerSprite2, ovr["knight_lv3_fire"], ovr["knight_tower_lv3_fire"]),
                MakeBarracksTier("Băng", ElementType.Ice, 160, 220, 28f, 3.2f, 1.35f, 2, 380f, 12f, 5f, 0.45f, 2.5f, towerSprite2, ovr["knight_lv3_ice"], ovr["knight_tower_lv3_ice"]),
                MakeBarracksTier("Đất", ElementType.Earth, 175, 235, 32f, 3.2f, 1.2f, 2, 480f, 16f, 4.5f, 0.4f, 1.2f, towerSprite2, ovr["knight_lv3_earth"], ovr["knight_tower_lv3_earth"])
            };

            EditorUtility.SetDirty(data);
            return data;
        }

        private static TowerTierStats MakeRangedTier(
            string name, ElementType elem, int cost, int refund, float dmg, float range, float rate,
            float aoe, float elemPow, float elemDur, AttackMotionType motion, Projectile proj,
            Sprite sprite, RuntimeAnimatorController ctrl)
        {
            return new TowerTierStats
            {
                tierName = name,
                element = elem,
                cost = cost,
                sellRefund = refund,
                damage = dmg,
                range = range * TowerRangeScale,
                fireRate = rate,
                canHitFlying = true,
                aoeRadius = aoe,
                attackMotion = motion,
                elementPower = elemPow,
                elementDuration = elemDur,
                projectilePrefab = proj,
                icon = sprite,
                idleSprite = sprite,
                animatorOverride = ctrl
            };
        }

        private static Sprite GetFirstSpriteAtPath(string assetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        }

        private static TowerTierStats MakeBarracksTier(
            string name, ElementType elem, int cost, int refund, float dmg, float range, float rate,
            int count, float hp, float armor, float respawn, float elemPow, float elemDur,
            Sprite sprite, RuntimeAnimatorController ctrl, RuntimeAnimatorController towerCtrl = null)
        {
            return new TowerTierStats
            {
                tierName = name,
                element = elem,
                cost = cost,
                sellRefund = refund,
                damage = dmg,
                range = range * TowerRangeScale,
                fireRate = rate,
                canHitFlying = false,
                attackMotion = AttackMotionType.Slash,
                defenderCount = count,
                defenderMaxHP = hp,
                defenderArmor = armor,
                defenderRespawnTime = respawn,
                elementPower = elemPow,
                elementDuration = elemDur,
                icon = sprite,
                idleSprite = sprite,
                animatorOverride = ctrl,
                towerAnimatorOverride = towerCtrl
            };
        }

        private static EnemyData CreateEnemyData(
            string fileName, string displayName, bool isFlying, float hp, float speed, float armor,
            int gold, int dmgBase, AttackMotionType motion, float atkRange, float atkInterval,
            Projectile proj, Sprite defaultSprite, RuntimeAnimatorController ctrl,
            bool randomizeMeleeAttackAnimation = false, bool defaultFacingLeft = true, float visualScale = 1f)
        {
            var data = GetOrCreateAsset<EnemyData>($"{DataDir}/{fileName}.asset");
            data.enemyName = displayName;
            data.isFlying = isFlying;
            data.maxHP = hp;
            data.moveSpeed = speed;
            data.armor = armor;
            data.goldReward = gold;
            data.despawnOnReachBase = true;
            data.damageToBase = dmgBase;
            data.attackMotion = motion;
            data.attackRange = atkRange;
            data.attackInterval = atkInterval;
            data.enemyProjectilePrefab = proj;
            data.defaultSprite = defaultSprite;
            data.animatorController = ctrl;
            data.visualScale = visualScale;
            data.randomizeMeleeAttackAnimation = randomizeMeleeAttackAnimation;
            data.defaultFacingLeft = defaultFacingLeft;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void CreateLevel1WaveData(EnemyData walker, EnemyData flyer, EnemyData archer, EnemyData mage)
        {
            var waveData = GetOrCreateAsset<WaveData>($"{DataDir}/Level1_Waves.asset");
            waveData.waves = new List<WaveEntry>
            {
                new WaveEntry { waveName = "Đợt 1", bonusGoldOnClear = 40, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 5, spawnInterval = 1.1f, laneIndex = 1 },
                    new WaveSpawnGroup { enemyData = archer, count = 4, spawnInterval = 1.2f, delayBeforeGroup = 1.5f, laneIndex = 0 }
                } },
                new WaveEntry { waveName = "Đợt 2", bonusGoldOnClear = 50, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 0.9f, laneIndex = 2 },
                    new WaveSpawnGroup { enemyData = archer, count = 4, spawnInterval = 1.2f, delayBeforeGroup = 1.5f, laneIndex = 1 }
                } },
                new WaveEntry { waveName = "Đợt 3", bonusGoldOnClear = 60, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 1.5f, laneIndex = 0 },
                    new WaveSpawnGroup { enemyData = archer, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 2.0f, laneIndex = 2 },
                    new WaveSpawnGroup { enemyData = flyer, count = 5, spawnInterval = 1.0f, delayBeforeGroup = 2.5f, laneIndex = 3 }
                } },
                new WaveEntry { waveName = "Đợt 4", bonusGoldOnClear = 70, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 8, spawnInterval = 0.8f, laneIndex = 1, hpMultiplier = 1.2f },
                    new WaveSpawnGroup { enemyData = mage, count = 4, spawnInterval = 1.5f, delayBeforeGroup = 2f, laneIndex = 0 },
                    new WaveSpawnGroup { enemyData = archer, count = 4, spawnInterval = 1.2f, delayBeforeGroup = 2f, laneIndex = 2 }
                } },
                new WaveEntry { waveName = "Đợt 5 (Tổng tấn công)", bonusGoldOnClear = 100, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 8, spawnInterval = 0.75f, laneIndex = 0, hpMultiplier = 1.35f },
                    new WaveSpawnGroup { enemyData = walker, count = 8, spawnInterval = 0.75f, delayBeforeGroup = 1f, laneIndex = 1, hpMultiplier = 1.35f },
                    new WaveSpawnGroup { enemyData = flyer, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 1.5f, laneIndex = 3, hpMultiplier = 1.25f },
                    new WaveSpawnGroup { enemyData = archer, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 2f, laneIndex = 2, hpMultiplier = 1.25f },
                    new WaveSpawnGroup { enemyData = mage, count = 4, spawnInterval = 1.4f, delayBeforeGroup = 3f, laneIndex = 1, hpMultiplier = 1.3f }
                } }
            };
            EditorUtility.SetDirty(waveData);
        }

        private static void CreateLevel2WaveData(EnemyData walker, EnemyData flyer, EnemyData archer, EnemyData mage)
        {
            var waveData = GetOrCreateAsset<WaveData>($"{DataDir}/Level2_Waves.asset");
            waveData.waves = new List<WaveEntry>
            {
                new WaveEntry { waveName = "Đợt 1 (Tứ phía)", bonusGoldOnClear = 50, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 1.0f, laneIndex = 0 },
                    new WaveSpawnGroup { enemyData = archer, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 2.0f, laneIndex = 1 }
                } },
                new WaveEntry { waveName = "Đợt 2 (Đánh úp phía Đông)", bonusGoldOnClear = 60, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 7, spawnInterval = 0.9f, laneIndex = 2 },
                    new WaveSpawnGroup { enemyData = archer, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 1.5f, laneIndex = 0 }
                } },
                new WaveEntry { waveName = "Đợt 3 (Hỗn hợp)", bonusGoldOnClear = 70, groups = {
                    new WaveSpawnGroup { enemyData = flyer, count = 7, spawnInterval = 0.9f, delayBeforeGroup = 3.0f, laneIndex = 3 },
                    new WaveSpawnGroup { enemyData = walker, count = 8, spawnInterval = 0.85f, delayBeforeGroup = 1.5f, laneIndex = 1 },
                    new WaveSpawnGroup { enemyData = archer, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 2.5f, laneIndex = 2 }
                } },
                new WaveEntry { waveName = "Đợt 4 (Pháp sư chuột)", bonusGoldOnClear = 85, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 9, spawnInterval = 0.8f, laneIndex = 0, hpMultiplier = 1.25f },
                    new WaveSpawnGroup { enemyData = mage, count = 5, spawnInterval = 1.4f, delayBeforeGroup = 1.5f, laneIndex = 1 },
                    new WaveSpawnGroup { enemyData = mage, count = 5, spawnInterval = 1.4f, delayBeforeGroup = 2.5f, laneIndex = 2 }
                } },
                new WaveEntry { waveName = "Đợt 5 (Vây thành)", bonusGoldOnClear = 100, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 10, spawnInterval = 0.7f, laneIndex = 0, hpMultiplier = 1.35f },
                    new WaveSpawnGroup { enemyData = walker, count = 10, spawnInterval = 0.7f, delayBeforeGroup = 1.0f, laneIndex = 1, hpMultiplier = 1.35f },
                    new WaveSpawnGroup { enemyData = archer, count = 7, spawnInterval = 0.9f, delayBeforeGroup = 1.5f, laneIndex = 2, hpMultiplier = 1.3f },
                    new WaveSpawnGroup { enemyData = flyer, count = 8, spawnInterval = 0.85f, delayBeforeGroup = 2.0f, laneIndex = 3, hpMultiplier = 1.3f }
                } },
                new WaveEntry { waveName = "Đợt 6 (Đại quân cuối)", bonusGoldOnClear = 150, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 12, spawnInterval = 0.65f, laneIndex = 0, hpMultiplier = 1.5f },
                    new WaveSpawnGroup { enemyData = walker, count = 12, spawnInterval = 0.65f, delayBeforeGroup = 1.0f, laneIndex = 1, hpMultiplier = 1.5f },
                    new WaveSpawnGroup { enemyData = walker, count = 12, spawnInterval = 0.65f, delayBeforeGroup = 2.0f, laneIndex = 2, hpMultiplier = 1.5f },
                    new WaveSpawnGroup { enemyData = mage, count = 6, spawnInterval = 1.2f, delayBeforeGroup = 2.5f, laneIndex = 0, hpMultiplier = 1.4f },
                    new WaveSpawnGroup { enemyData = flyer, count = 10, spawnInterval = 0.8f, delayBeforeGroup = 3.0f, laneIndex = 3, hpMultiplier = 1.4f }
                } }
            };
            EditorUtility.SetDirty(waveData);
        }

        private static void AddDogRiderMouseToWaves(EnemyData dogRiderMouse)
        {
            var level1Groups = new[]
            {
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 3, spawnInterval = 1.1f, delayBeforeGroup = 2.5f, laneIndex = 0 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 4, spawnInterval = 1.0f, delayBeforeGroup = 3.0f, laneIndex = 1 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 5, spawnInterval = 0.95f, delayBeforeGroup = 3.0f, laneIndex = 0 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 3.5f, laneIndex = 2 }
            };
            var level2Groups = new[]
            {
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 4, spawnInterval = 1.0f, delayBeforeGroup = 2.5f, laneIndex = 2 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 5, spawnInterval = 0.95f, delayBeforeGroup = 2.5f, laneIndex = 1 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 3.5f, laneIndex = 0 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 7, spawnInterval = 0.85f, delayBeforeGroup = 3.5f, laneIndex = 2 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 8, spawnInterval = 0.8f, delayBeforeGroup = 3.5f, laneIndex = 1 },
                new WaveSpawnGroup { enemyData = dogRiderMouse, count = 10, spawnInterval = 0.75f, delayBeforeGroup = 4.0f, laneIndex = 2 }
            };

            AddDogRiderMouseGroupsToWaveData($"{DataDir}/Level1_Waves.asset", dogRiderMouse, 1, level1Groups);
            AddDogRiderMouseGroupsToWaveData($"{DataDir}/Level2_Waves.asset", dogRiderMouse, 0, level2Groups);
            AddDogRiderMouseGroupsToWaveData(
                "Assets/Resources/CampaignWaves/CampaignLevel01_Waves.asset", dogRiderMouse, 1, level1Groups);
            AddDogRiderMouseGroupsToWaveData(
                "Assets/Resources/CampaignWaves/CampaignLevel02_Waves.asset", dogRiderMouse, 0, level2Groups);
        }

        private static void AddDogRiderMouseGroupsToWaveData(
            string path, EnemyData dogRiderMouse, int firstWaveIndex, WaveSpawnGroup[] groups)
        {
            var waveData = AssetDatabase.LoadAssetAtPath<WaveData>(path);
            if (waveData == null)
                throw new InvalidOperationException($"Could not load wave data at {path}.");
            if (waveData.waves == null)
                throw new InvalidOperationException($"Wave data has no wave list at {path}.");

            for (int i = 0; i < groups.Length; i++)
            {
                int waveIndex = firstWaveIndex + i;
                if (waveIndex >= waveData.waves.Count)
                    throw new InvalidOperationException($"Wave data at {path} is missing wave index {waveIndex}.");

                WaveEntry wave = waveData.waves[waveIndex];
                if (wave == null || wave.groups == null)
                    throw new InvalidOperationException($"Wave index {waveIndex} has no spawn groups in {path}.");
                if (wave.groups.Any(group => group != null && group.enemyData == dogRiderMouse))
                    continue;

                wave.groups.Add(groups[i]);
                EditorUtility.SetDirty(waveData);
            }
        }

        private static Sprite GetFirstFrame(Dictionary<string, List<Sprite>> map, string key)
        {
            return map.TryGetValue(key, out var list) && list.Count > 0 ? list[0] : null;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
    }
}
#endif
