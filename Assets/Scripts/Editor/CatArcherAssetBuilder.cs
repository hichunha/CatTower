#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// Builds the CatArcher level-1 animation set asset from the sliced atlas in Art/SVGs/CatArcher.
    /// Default frame map: idle 0-3, walkLeft 4-7, walkRight 8-11, aim 12-15, draw 16-19, shoot 20-23.
    /// </summary>
    public static class CatArcherAssetBuilder
    {
        private const string AtlasDir = "Assets/Art/SVGs/CatArcher";
        private const string OutDir = "Assets/Resources/CatArcher";
        private const string OutPath = OutDir + "/CatArcherAnimSet.asset";

        [MenuItem("Tools/CatDog TD/Build CatArcher Level 1 Anim Set")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(OutDir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
                AssetDatabase.CreateFolder("Assets/Resources", "CatArcher");
            }

            var frames = LoadOrdered(AtlasDir + "/archerLevel1.png", "archerLevel1");
            var tower = LoadOrdered(AtlasDir + "/tower.png", "tower").FirstOrDefault();

            if (frames.Count < 24)
            {
                EditorUtility.DisplayDialog("CatArcher", $"Cần 24 frame archerLevel1, tìm thấy {frames.Count}. Hãy kiểm tra atlas.", "OK");
                return;
            }

            var set = AssetDatabase.LoadAssetAtPath<CatArcherAnimSet>(OutPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CatArcherAnimSet>();
                AssetDatabase.CreateAsset(set, OutPath);
            }

            set.towerBase = tower;
            set.idle = Range(frames, 0, 4);
            set.walkLeft = Range(frames, 4, 4);
            set.walkRight = Range(frames, 8, 4);
            set.aim = Range(frames, 12, 4);
            set.draw = Range(frames, 16, 4);
            set.shoot = Range(frames, 20, 4);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("CatArcher", $"Đã tạo {OutPath} (idle/walk/aim/draw/shoot).", "OK");
        }

        private static Sprite[] Range(List<Sprite> frames, int start, int count)
        {
            var result = new Sprite[count];
            for (int i = 0; i < count; i++) result[i] = frames[start + i];
            return result;
        }

        private static List<Sprite> LoadOrdered(string assetPath, string prefix)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .Where(s => s.name.StartsWith(prefix))
                .OrderBy(s => Index(s.name))
                .ToList();
        }

        private static int Index(string name)
        {
            int i = name.LastIndexOf('_');
            return i >= 0 && int.TryParse(name.Substring(i + 1), out int n) ? n : 0;
        }
    }
}
#endif