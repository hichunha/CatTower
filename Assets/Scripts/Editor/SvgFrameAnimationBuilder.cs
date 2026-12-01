#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CatDogTD.EditorTools
{
    /// <summary>
    /// Editor utility to handle large batches of SVG frame files:
    /// 1) Batch-configure SVGImporter settings for mobile (Textured Sprite mode) without hard assembly deps.
    /// 2) Automatically build looping or one-shot Sprite AnimationClips (.anim) from a selected folder of SVG/PNG frames.
    /// </summary>
    public class SvgFrameAnimationBuilder : EditorWindow
    {
        private DefaultAsset sourceFolder;
        private string clipName = "NewAnimation";
        private float frameRate = 12f;
        private bool loopTime = true;
        private string outputFolder = "Assets/Animations";

        // SVG batch import settings
        private float pixelsPerUnit = 100f;
        private int targetTextureSize = 256;

        [MenuItem("Tools/CatDog TD/SVG Frame Animation Builder")]
        public static void ShowWindow()
        {
            GetWindow<SvgFrameAnimationBuilder>("SVG Animation Builder");
        }

        private void OnGUI()
        {
            GUILayout.Label("1. Cấu hình hàng loạt file SVG cho Mobile", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Chọn thư mục chứa nhiều file SVG (bắn, chém, ném, đi, bay) để chuyển sang chế độ Textured Sprite (nhẹ CPU/GPU cho điện thoại) và tạo AnimationClip tự động.",
                MessageType.Info);

            sourceFolder = (DefaultAsset)EditorGUILayout.ObjectField("Thư mục chứa Frame (SVG/PNG)", sourceFolder, typeof(DefaultAsset), false);

            EditorGUILayout.Space(6);
            pixelsPerUnit = EditorGUILayout.FloatField("Pixels Per Unit (SVG)", pixelsPerUnit);
            targetTextureSize = EditorGUILayout.IntPopup("Max Texture Size", targetTextureSize, new[] { "128", "256", "512", "1024" }, new[] { 128, 256, 512, 1024 });

            if (GUILayout.Button("Tối ưu SVG Importer (Textured Sprite) trong thư mục"))
            {
                ConfigureSvgImportersInFolder();
            }

            EditorGUILayout.Space(12);
            GUILayout.Label("2. Tạo AnimationClip từ thư mục Frame", EditorStyles.boldLabel);
            clipName = EditorGUILayout.TextField("Tên AnimationClip", clipName);
            frameRate = EditorGUILayout.FloatField("FPS (Khuyên dùng 12 - 24)", frameRate);
            loopTime = EditorGUILayout.Toggle("Loop Time (Đi/Bay = Bật, Bắn/Chém = Tắt)", loopTime);
            outputFolder = EditorGUILayout.TextField("Lưu vào thư mục", outputFolder);

            if (GUILayout.Button("Tạo AnimationClip (.anim)"))
            {
                BuildAnimationClip();
            }
        }

        private void ConfigureSvgImportersInFolder()
        {
            if (sourceFolder == null)
            {
                EditorUtility.DisplayDialog("Thiếu thư mục", "Vui lòng kéo thư mục chứa SVG vào ô phía trên.", "OK");
                return;
            }

            string folderPath = AssetDatabase.GetAssetPath(sourceFolder);
            string[] guids = AssetDatabase.FindAssets("", new[] { folderPath });
            int updatedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) continue;

                AssetImporter importer = AssetImporter.GetAtPath(path);
                if (importer == null) continue;

                // Use reflection so this compiles cleanly before & after com.unity.vectorgraphics is installed
                Type importerType = importer.GetType();
                if (!importerType.Name.Contains("SVGImporter")) continue;

                SetEnumPropertyIfPresent(importer, importerType, "SvgType", "TexturedSprite");
                SetPropertyIfPresent(importer, importerType, "SvgPixelsPerUnit", pixelsPerUnit);
                SetPropertyIfPresent(importer, importerType, "TextureSize", targetTextureSize);
                SetPropertyIfPresent(importer, importerType, "GeneratePhysicsShape", false);

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                updatedCount++;
            }

            EditorUtility.DisplayDialog("Hoàn tất", $"Đã tối ưu {updatedCount} file SVG sang TexturedSprite.", "OK");
        }

        private void BuildAnimationClip()
        {
            if (sourceFolder == null)
            {
                EditorUtility.DisplayDialog("Thiếu thư mục", "Vui lòng chọn thư mục chứa các frame SVG hoặc PNG.", "OK");
                return;
            }

            string folderPath = AssetDatabase.GetAssetPath(sourceFolder);
            List<Sprite> sprites = LoadSpritesNaturalOrder(folderPath);

            if (sprites.Count == 0)
            {
                EditorUtility.DisplayDialog(
                    "Không tìm thấy Sprite",
                    "Không tìm thấy Sprite nào trong thư mục. Nếu là file .svg, hãy cài gói 'com.unity.vectorgraphics' trước và bấm nút 'Tối ưu SVG Importer'.",
                    "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
                AssetDatabase.Refresh();
            }

            AnimationClip clip = new AnimationClip
            {
                frameRate = Mathf.Max(1f, frameRate)
            };

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyFrames = new ObjectReferenceKeyframe[sprites.Count];
            float frameDuration = 1f / clip.frameRate;

            for (int i = 0; i < sprites.Count; i++)
            {
                keyFrames[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameDuration,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyFrames);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loopTime;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string safeName = string.IsNullOrWhiteSpace(clipName) ? sourceFolder.name : clipName.Trim();
            string clipPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolder.TrimEnd('/')}/{safeName}.anim");
            AssetDatabase.CreateAsset(clip, clipPath);
            AssetDatabase.SaveAssets();

            Selection.activeObject = clip;
            EditorUtility.DisplayDialog("Thành công", $"Đã tạo AnimationClip ({sprites.Count} frames) tại:\n{clipPath}", "OK");
        }

        private static List<Sprite> LoadSpritesNaturalOrder(string folderPath)
        {
            string[] guids = AssetDatabase.FindAssets("", new[] { folderPath });
            var paths = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => NaturalSortKey(Path.GetFileNameWithoutExtension(p)))
                .ToList();

            var result = new List<Sprite>();
            foreach (string path in paths)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    // Fallback: check sub-assets in case SVG/Texture generated nested Sprite
                    sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
                }
                if (sprite != null) result.Add(sprite);
            }
            return result;
        }

        private static string NaturalSortKey(string input)
        {
            return Regex.Replace(input, @"\d+", m => m.Value.PadLeft(8, '0'));
        }

        private static void SetPropertyIfPresent(object target, Type type, string propName, object value)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, Convert.ChangeType(value, prop.PropertyType));
            }
        }

        private static void SetEnumPropertyIfPresent(object target, Type type, string propName, string enumValueName)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite && prop.PropertyType.IsEnum)
            {
                if (Enum.TryParse(prop.PropertyType, enumValueName, true, out object parsed))
                {
                    prop.SetValue(target, parsed);
                }
            }
        }
    }
}
#endif
