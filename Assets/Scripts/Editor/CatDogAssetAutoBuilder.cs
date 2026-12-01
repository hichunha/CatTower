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
        private const string DataDir = "Assets/Data";

        private const int ColumnsPerSheet = 8;
        private const float DefaultPPU = 420f;

        [MenuItem("Tools/CatDog TD/1. Auto-Build Assets & Prefabs")]
        public static void BuildAllAssetsAndPrefabs()
        {
            EnsureFolders();

            // 1. Slice all 46 sprite sheets (8x1) & configure projectile sprites
            var sheetSprites = SliceAllSheets();
            ConfigureSingleSprites();

            // 2. Create AnimationClips from sliced sheets
            var clips = BuildAllClips(sheetSprites);

            // 3. Create Base AnimatorControllers + Overrides
            var towerBaseCtrl = BuildTowerBaseController();
            var knightBaseCtrl = BuildKnightBaseController();
            var enemyBaseCtrl = BuildEnemyBaseController();

            var overrides = BuildAllOverrideControllers(towerBaseCtrl, knightBaseCtrl, enemyBaseCtrl, clips);

            // 4. Build Projectiles, KnightDefender, Tower, TowerSpot, Enemy Prefabs
            var arrowProj = BuildProjectilePrefab("Proj_Arrow", $"{SpritesDir}/arrow.png", 11f, 0f);
            var mageOrbProj = BuildProjectilePrefab("Proj_MageOrb", $"{SpritesDir}/mage_orb.png", 9f, 0f);
            var stoneProj = BuildProjectilePrefab("Proj_Stone", $"{SpritesDir}/stone.png", 7.5f, 1.8f);
            var ratArrowProj = BuildProjectilePrefab("Proj_RatArrow", $"{SpritesDir}/arrow.png", 9f, 0f);
            var ratOrbProj = BuildProjectilePrefab("Proj_RatOrb", $"{SpritesDir}/mage_orb.png", 7.5f, 0f);

            var knightDefenderPrefab = BuildKnightDefenderPrefab(knightBaseCtrl, GetFirstFrame(sheetSprites, "knight_attack_sheet"));
            var towerPrefab = BuildTowerPrefab(towerBaseCtrl, knightDefenderPrefab);
            var spotPrefab = BuildTowerSpotPrefab();
            var enemyPrefab = BuildEnemyPrefab(enemyBaseCtrl, GetFirstFrame(sheetSprites, "rat_walker_walk_sheet"));

            // 5. Build ScriptableObjects (4 Towers, 4 Enemies, 10-Wave Level)
            var archerData = CreateDogArcherData(sheetSprites, overrides, arrowProj);
            var mageData = CreateCatMageData(sheetSprites, overrides, mageOrbProj);
            var stoneData = CreateStoneCatData(sheetSprites, overrides, stoneProj);
            var knightData = CreateKnightDogData(sheetSprites, overrides);

            var ratWalker = CreateEnemyData("Enemy_RatWalker", "Chuột Bộ Binh", false, 110f, 1.7f, 1f, 15, 1, AttackMotionType.Slash, 0.75f, 1.2f, null, sheetSprites["rat_walker_walk_sheet"][0], overrides["rat_walker"]);
            var ratFlyer = CreateEnemyData("Enemy_RatFlyer", "Chuột Cánh Dơi", true, 85f, 2.3f, 0f, 18, 1, AttackMotionType.Slash, 0.8f, 1.0f, null, sheetSprites["rat_flyer_walk_sheet"][0], overrides["rat_flyer"]);
            var ratArcher = CreateEnemyData("Enemy_RatArcher", "Chuột Xạ Thủ", false, 80f, 1.6f, 0f, 20, 1, AttackMotionType.Shoot, 3.2f, 1.5f, ratArrowProj, sheetSprites["rat_archer_walk_sheet"][0], overrides["rat_archer"]);
            var ratMage = CreateEnemyData("Enemy_RatMage", "Chuột Pháp Sư", false, 130f, 1.4f, 2f, 28, 2, AttackMotionType.Throw, 3.0f, 1.8f, ratOrbProj, sheetSprites["rat_mage_walk_sheet"][0], overrides["rat_mage"]);

            CreateLevel1WaveData(ratWalker, ratFlyer, ratArcher, ratMage);
            CreateLevel2WaveData(ratWalker, ratFlyer, ratArcher, ratMage);

            // Save reference registry asset or refresh
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "CatDog TD - Hoàn Tất Bước 1!",
                $"Đã tự động cắt {sheetSprites.Count} Sprite Sheets (8 frames/sheet), tạo {clips.Count} AnimationClips, toàn bộ Prefab và ScriptableObjects trong Assets/Data & Assets/Prefabs.\n\nTiếp theo bấm: Tools -> CatDog TD -> 2. Create Complete Playable Scene",
                "OK");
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

            // KnightDog tiers (Idle + Attack + Hit + Die)
            var knightMapping = new (string key, string atk, string hit, string die)[] {
                ("knight_lv1", "knight_attack_sheet", "knight_dog_hit_sheet", "knight_dog_death_sheet"),
                ("knight_lv2", "knight_dog_lv2_attack_sheet", "knight_dog_lv2_hit_sheet", "knight_dog_lv2_death_sheet"),
                ("knight_lv3_fire", "knight_dog_lv3_fire_attack_sheet", "knight_dog_lv3_fire_hit_sheet", "knight_dog_lv3_fire_death_sheet"),
                ("knight_lv3_ice", "knight_dog_lv3_ice_attack_sheet", "knight_dog_lv3_ice_hit_sheet", "knight_dog_lv3_ice_death_sheet"),
                ("knight_lv3_earth", "knight_dog_lv3_earth_attack_sheet", "knight_dog_lv3_earth_hit_sheet", "knight_dog_lv3_earth_death_sheet")
            };

            foreach (var km in knightMapping)
            {
                var ovr = CreateOverride($"{km.key}_Override", knightBase);
                string idleKey = km.atk.Replace("_attack_sheet", "_idle");
                SetOverrideClip(ovr, "Idle", clips, idleKey);
                SetOverrideClip(ovr, "Attack", clips, km.atk);
                SetOverrideClip(ovr, "Hit", clips, km.hit);
                SetOverrideClip(ovr, "Die", clips, km.die);
                EditorUtility.SetDirty(ovr);
                map[km.key] = ovr;
            }

            // 4 Rat enemies
            string[] ratKeys = { "rat_walker", "rat_flyer", "rat_archer", "rat_mage" };
            foreach (string rk in ratKeys)
            {
                var ovr = CreateOverride($"{rk}_Override", enemyBase);
                SetOverrideClip(ovr, "Idle", clips, $"{rk}_idle");
                SetOverrideClip(ovr, "Walk", clips, $"{rk}_walk_sheet");
                SetOverrideClip(ovr, "Attack", clips, $"{rk}_attack_sheet");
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
            string spritePath = $"{PrefabDir}/TowerSpotSprite.png";
            if (!File.Exists(spritePath))
            {
                Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[128 * 128];
                Vector2 center = new Vector2(64f, 64f);
                for (int y = 0; y < 128; y++)
                {
                    for (int x = 0; x < 128; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), center);
                        if (d < 54f) pixels[y * 128 + x] = new Color(0.55f, 0.42f, 0.25f, 0.78f);
                        else if (d < 60f) pixels[y * 128 + x] = new Color(0.95f, 0.85f, 0.55f, 0.9f);
                        else pixels[y * 128 + x] = Color.clear;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(spritePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(spritePath);

                var imp = AssetImporter.GetAtPath(spritePath) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spritePixelsPerUnit = 100f;
                    imp.SaveAndReimport();
                }
            }

            string path = $"{PrefabDir}/TowerSpot.prefab";
            var go = new GameObject("TowerSpot");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = 2;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.45f;
            col.isTrigger = true;

            go.AddComponent<TowerSpot>();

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
            data.level3Branches = new List<TowerTierStats>
            {
                MakeRangedTier("Lửa", ElementType.Fire, 155, 210, 40f, 4.4f, 1.8f, 0.7f, 14f, 3.0f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv3_fire_attack_sheet"), ovr["archer_dog_lv3_fire"]),
                MakeRangedTier("Băng", ElementType.Ice, 145, 200, 34f, 4.5f, 1.75f, 0f, 0.42f, 2.8f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv3_ice_attack_sheet"), ovr["archer_dog_lv3_ice"]),
                MakeRangedTier("Đất", ElementType.Earth, 160, 215, 48f, 4.3f, 1.5f, 0f, 0.4f, 1.1f, AttackMotionType.Shoot, arrowProj, GetFirstFrame(sheets, "archer_dog_lv3_earth_attack_sheet"), ovr["archer_dog_lv3_earth"])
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

            data.level1 = MakeBarracksTier("Cấp 1", ElementType.None, 80, 50, 14f, 2.8f, 1.1f, 1, 180f, 4f, 6f, 0f, 0f, GetFirstFrame(sheets, "knight_attack_sheet"), ovr["knight_lv1"]);
            data.level2 = MakeBarracksTier("Cấp 2", ElementType.None, 115, 120, 22f, 3.0f, 1.25f, 2, 260f, 7f, 5.5f, 0f, 0f, GetFirstFrame(sheets, "knight_dog_lv2_attack_sheet"), ovr["knight_lv2"]);
            data.level3Branches = new List<TowerTierStats>
            {
                MakeBarracksTier("Lửa", ElementType.Fire, 170, 230, 36f, 3.2f, 1.4f, 2, 340f, 9f, 5f, 15f, 3f, GetFirstFrame(sheets, "knight_dog_lv3_fire_attack_sheet"), ovr["knight_lv3_fire"]),
                MakeBarracksTier("Băng", ElementType.Ice, 160, 220, 28f, 3.2f, 1.35f, 2, 380f, 12f, 5f, 0.45f, 2.5f, GetFirstFrame(sheets, "knight_dog_lv3_ice_attack_sheet"), ovr["knight_lv3_ice"]),
                MakeBarracksTier("Đất", ElementType.Earth, 175, 235, 32f, 3.2f, 1.2f, 2, 480f, 16f, 4.5f, 0.4f, 1.2f, GetFirstFrame(sheets, "knight_dog_lv3_earth_attack_sheet"), ovr["knight_lv3_earth"])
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
                range = range,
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

        private static TowerTierStats MakeBarracksTier(
            string name, ElementType elem, int cost, int refund, float dmg, float range, float rate,
            int count, float hp, float armor, float respawn, float elemPow, float elemDur,
            Sprite sprite, RuntimeAnimatorController ctrl)
        {
            return new TowerTierStats
            {
                tierName = name,
                element = elem,
                cost = cost,
                sellRefund = refund,
                damage = dmg,
                range = range,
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
                animatorOverride = ctrl
            };
        }

        private static EnemyData CreateEnemyData(
            string fileName, string displayName, bool isFlying, float hp, float speed, float armor,
            int gold, int dmgBase, AttackMotionType motion, float atkRange, float atkInterval,
            Projectile proj, Sprite defaultSprite, RuntimeAnimatorController ctrl)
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
            data.visualScale = 1f;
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
                    new WaveSpawnGroup { enemyData = walker, count = 4, spawnInterval = 1.2f, delayBeforeGroup = 1.5f, laneIndex = 0 }
                } },
                new WaveEntry { waveName = "Đợt 2", bonusGoldOnClear = 50, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 0.9f, laneIndex = 2 },
                    new WaveSpawnGroup { enemyData = archer, count = 4, spawnInterval = 1.2f, delayBeforeGroup = 1.5f, laneIndex = 1 }
                } },
                new WaveEntry { waveName = "Đợt 3", bonusGoldOnClear = 60, groups = {
                    new WaveSpawnGroup { enemyData = flyer, count = 5, spawnInterval = 1.0f, laneIndex = 3 },
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 1.5f, laneIndex = 0 },
                    new WaveSpawnGroup { enemyData = walker, count = 6, spawnInterval = 0.9f, delayBeforeGroup = 2.0f, laneIndex = 2 }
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
                    new WaveSpawnGroup { enemyData = walker, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 2.0f, laneIndex = 1 }
                } },
                new WaveEntry { waveName = "Đợt 2 (Đánh úp phía Đông)", bonusGoldOnClear = 60, groups = {
                    new WaveSpawnGroup { enemyData = walker, count = 7, spawnInterval = 0.9f, laneIndex = 2 },
                    new WaveSpawnGroup { enemyData = archer, count = 5, spawnInterval = 1.1f, delayBeforeGroup = 1.5f, laneIndex = 0 }
                } },
                new WaveEntry { waveName = "Đợt 3 (Không kích)", bonusGoldOnClear = 70, groups = {
                    new WaveSpawnGroup { enemyData = flyer, count = 7, spawnInterval = 0.9f, laneIndex = 3 },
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
