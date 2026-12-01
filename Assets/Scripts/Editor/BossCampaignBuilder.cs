#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CatDogTD.EditorTools
{
    public static class BossCampaignBuilder
    {
        private const string SvgFolder = "Assets/Art/SVGs";
        private const string AnimationFolder = "Assets/Animations/Bosses";
        private const string ResourceFolder = "Assets/Resources/Bosses";

        private sealed class BossDefinition
        {
            public string id;
            public string displayName;
            public int order;
            public float hp;
            public float speed;
            public float armor;
            public int baseDamage;
            public int gold;
            public float scale;
            public float skillInterval;
            public BossSkillType skill;
            public AttackMotionType attack;
        }

        private static readonly BossDefinition[] Bosses =
        {
            new BossDefinition { id = "rat_king", displayName = "Vua Chuột Hoàng Kim", order = 0, hp = 1900f, speed = 1.15f, armor = 8f, baseDamage = 3, gold = 120, scale = 1.1f, skillInterval = 8f, skill = BossSkillType.RatKingRally, attack = AttackMotionType.Throw },
            new BossDefinition { id = "rat_mage", displayName = "Pháp Sư Hắc Ám", order = 1, hp = 1450f, speed = 1.3f, armor = 4f, baseDamage = 3, gold = 115, scale = 1.08f, skillInterval = 7f, skill = BossSkillType.ArcaneBlast, attack = AttackMotionType.Shoot },
            new BossDefinition { id = "rat_plague", displayName = "Chúa Dịch Bệnh", order = 2, hp = 1750f, speed = 1.05f, armor = 6f, baseDamage = 2, gold = 125, scale = 1.12f, skillInterval = 9f, skill = BossSkillType.PlagueBurst, attack = AttackMotionType.Throw },
            new BossDefinition { id = "rat_steel", displayName = "Đại Tướng Thép", order = 3, hp = 2600f, speed = 0.9f, armor = 14f, baseDamage = 4, gold = 150, scale = 1.15f, skillInterval = 10f, skill = BossSkillType.SteelCharge, attack = AttackMotionType.Slash },
            new BossDefinition { id = "rat_boss", displayName = "RatBoss - Chúa Tể Bóng Tối", order = 4, hp = 3200f, speed = 0.85f, armor = 16f, baseDamage = 5, gold = 200, scale = 1.55f, skillInterval = 8f, skill = BossSkillType.ArcaneBlast, attack = AttackMotionType.Shoot }
        };

        [MenuItem("Tools/CatDog TD/11. Build Boss Assets & Animations")]
        public static void BuildBossAssetsAndAnimations()
        {
            EnsureFolder("Assets", "Animations");
            EnsureFolder("Assets/Animations", "Bosses");
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Bosses");

            var projectile = AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Proj_RatOrb.prefab");
            foreach (BossDefinition boss in Bosses)
            {
                Sprite[] idleFrames, attackFrames, skillFrames, deathFrames;
                Sprite svg;

                if (boss.id == "rat_boss")
                {
                    svg = LoadSprite($"{SvgFolder}/BossMouse/RatBoss/walk/walk_01.png");
                    idleFrames = LoadFolderFrames("BossMouse/RatBoss", "walk");
                    attackFrames = LoadFolderFrames("BossMouse/RatBoss", "attack");
                    skillFrames = LoadFolderFrames("BossMouse/RatBoss", "skill");
                    deathFrames = LoadFolderFrames("BossMouse/RatBoss", "death");
                }
                else
                {
                    svg = LoadSprite($"{SvgFolder}/{boss.id}.svg");
                    idleFrames = LoadFrames(boss.id, "idle");
                    attackFrames = LoadFrames(boss.id, "attack");
                    skillFrames = LoadFrames(boss.id, "skill");
                    deathFrames = null;
                }

                if (svg == null || idleFrames.Length == 0 || attackFrames.Length == 0 || skillFrames.Length == 0)
                {
                    Debug.LogError($"[BossBuilder] Thiếu SVG hoặc sheet animation cho {boss.id}. Kiểm tra các file {boss.id}_*.png và {boss.id}.svg.");
                    continue;
                }

                string idlePath = CreateSpriteClip(boss.id, "Idle", idleFrames, true, 8f);
                string attackPath = CreateSpriteClip(boss.id, "Attack", attackFrames, false, 12f);
                string skillPath = CreateSpriteClip(boss.id, "Skill", skillFrames, false, 12f);
                string hitPath = CreateSpriteClip(boss.id, "Hit", idleFrames.Take(2).ToArray(), false, 8f);
                string deathPath = boss.id == "rat_boss" && deathFrames != null && deathFrames.Length > 0
                    ? CreateSpriteClip(boss.id, "Die", deathFrames, false, 12f)
                    : CreateDeathClip(boss);
                var controller = CreateBossController(boss.id, idlePath, attackPath, skillPath, hitPath, deathPath);

                string dataPath = $"{ResourceFolder}/Enemy_Boss_{boss.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<EnemyData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }

                data.enemyName = boss.displayName;
                data.isFlying = false;
                data.maxHP = boss.hp;
                data.moveSpeed = boss.speed;
                data.armor = boss.armor;
                data.goldReward = boss.gold;
                data.despawnOnReachBase = false;
                data.damageToBase = boss.baseDamage;
                data.attackMotion = boss.attack;
                data.attackRange = boss.attack == AttackMotionType.Slash ? 0.9f : 3.3f;
                data.attackInterval = boss.attack == AttackMotionType.Slash ? 1.15f : 1.55f;
                data.enemyProjectilePrefab = boss.attack == AttackMotionType.Slash ? null : projectile;
                // Use the same normalized sprite/pivot as Idle so the boss never pops between
                // the SVG portrait and the larger animation-sheet frames when it spawns.
                data.defaultSprite = idleFrames[0];
                data.animatorController = controller;
                data.visualScale = boss.scale;
                // RatBoss vẽ mặt sang PHẢI → defaultFacingLeft = false; các boss khác nhìn trái.
                data.defaultFacingLeft = boss.id != "rat_boss";
                data.isBoss = true;
                data.bossOrder = boss.order;
                data.bossSkill = boss.skill;
                data.bossSkillInterval = boss.skillInterval;
                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Boss đã sẵn sàng", "Đã tạo 5 BossData (bao gồm RatBoss), animation Idle/Attack/Skill/Hit/Die và Animator Controller. Boss sẽ được thêm vào wave cuối ở các màn bội số của 5. Màn 5 chỉ spawn RatBoss.", "OK");
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        private static Sprite[] LoadFrames(string bossId, string action)
        {
            string path = $"{SvgFolder}/{bossId}_{action}_sheet.png";
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                // Imported sheets contain placeholder 10x10 slices in unused grid cells.
                // Keep only full character frames so clips don't flash tiny/empty sprites.
                .Where(sprite => sprite.rect.width >= 64f && sprite.rect.height >= 64f)
                .OrderBy(sprite => FrameIndex(sprite.name))
                .ToArray();
        }

        private static Sprite[] LoadFolderFrames(string folder, string action)
        {
            string path = $"{SvgFolder}/{folder}/{action}";
            if (!AssetDatabase.IsValidFolder(path))
                return Array.Empty<Sprite>();

            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { path });
            var sprites = new List<(int index, Sprite sprite)>();
            foreach (var guid in guids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var all = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>();
                foreach (var sprite in all)
                {
                    if (sprite.rect.width < 64f || sprite.rect.height < 64f) continue;
                    sprites.Add((FrameIndex(sprite.name), sprite));
                }
            }
            return sprites.OrderBy(s => s.index).Select(s => s.sprite).ToArray();
        }

        private static int FrameIndex(string name)
        {
            int split = name.LastIndexOf('_');
            return split >= 0 && int.TryParse(name.Substring(split + 1), out int index) ? index : 0;
        }

        private static string CreateSpriteClip(string bossId, string action, Sprite[] frames, bool loop, float frameRate)
        {
            string path = $"{AnimationFolder}/{bossId}_{action}.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var clip = new AnimationClip { name = $"{bossId}_{action}", frameRate = frameRate };
            float frameTime = 1f / frameRate;
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[i] };

            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return path;
        }

        private static string CreateDeathClip(BossDefinition boss)
        {
            string path = $"{AnimationFolder}/{boss.id}_Die.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);

            const float duration = 0.85f;
            var clip = new AnimationClip { name = $"{boss.id}_Die", frameRate = 12f };
            var alpha = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.45f, 0.85f),
                new Keyframe(duration, 0f));
            var scaleX = new AnimationCurve(
                new Keyframe(0f, boss.scale),
                new Keyframe(0.45f, boss.scale * 1.08f),
                new Keyframe(duration, 0.01f));
            var scaleY = new AnimationCurve(
                new Keyframe(0f, boss.scale),
                new Keyframe(0.45f, boss.scale * 0.85f),
                new Keyframe(duration, 0.01f));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.a"), alpha);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"), scaleX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"), scaleY);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return path;
        }

        private static AnimatorController CreateBossController(string bossId, string idlePath, string attackPath,
            string skillPath, string hitPath, string deathPath)
        {
            string path = $"{AnimationFolder}/{bossId}_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Skill", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle");
            var walk = machine.AddState("Walk");
            var attack = machine.AddState("Attack");
            var skill = machine.AddState("Skill");
            var hit = machine.AddState("Hit");
            var die = machine.AddState("Die");
            machine.defaultState = idle;

            idle.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
            walk.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
            attack.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(attackPath);
            skill.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(skillPath);
            hit.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(hitPath);
            die.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(deathPath);

            AddConditionTransition(idle, walk, AnimatorConditionMode.If, "IsMoving");
            AddConditionTransition(walk, idle, AnimatorConditionMode.IfNot, "IsMoving");
            AddAnyStateTransition(machine, die, "Die");
            AddAnyStateTransition(machine, hit, "Hit");
            AddAnyStateTransition(machine, skill, "Skill");
            AddAnyStateTransition(machine, attack, "Attack");
            AddExitTransition(attack, idle, 0.95f);
            AddExitTransition(skill, idle, 0.95f);
            AddExitTransition(hit, idle, 0.95f);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddConditionTransition(AnimatorState from, AnimatorState to,
            AnimatorConditionMode mode, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(mode, 0f, parameter);
        }

        private static void AddAnyStateTransition(AnimatorStateMachine machine, AnimatorState to, string parameter)
        {
            var transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0f, parameter);
        }

        private static void AddExitTransition(AnimatorState from, AnimatorState to, float exitTime)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = true;
            transition.exitTime = exitTime;
            transition.duration = 0f;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
