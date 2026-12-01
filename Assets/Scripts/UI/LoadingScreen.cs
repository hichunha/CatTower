using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>
    /// Kingdom Rush-styled animated loading screen with progress bar and gameplay tips.
    /// Auto-instantiates itself as DontDestroyOnLoad on first call.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        private static LoadingScreen instance;

        private Canvas rootCanvas;
        private Image progressFill;
        private Text percentText;
        private Text tipText;
        private bool isLoading;

        private static readonly string[] Tips = new string[]
        {
            "Mẹo: Nhấn vào tháp Hiệp Sĩ rồi chạm trong vòng tròn để điều khiển chó di chuyển!",
            "Mẹo: Nhấn vào biểu tượng Đầu Lâu trước cổng để gọi quái sớm và nhận thưởng vàng!",
            "Mẹo: Nâng cấp tháp lên cấp 3 để mở khóa sức mạnh Lửa (đốt), Băng (làm chậm) và Đất (choáng + độc)!",
            "Mẹo: Dùng Coins thắng màn để mua Động Đất, Thiên Thạch và Tướng Thủ Vệ ở Cửa Hàng!",
            "Mẹo: Chuột Bay chỉ có thể bị bắn hạ bởi Mèo Cung và Mèo Phép!"
        };

        public static void LoadScene(string sceneName)
        {
            if (instance == null)
            {
                var go = new GameObject("LoadingScreen");
                instance = go.AddComponent<LoadingScreen>();
                DontDestroyOnLoad(go);
                instance.BuildUI();
            }

            if (!instance.isLoading)
            {
                instance.StartCoroutine(instance.LoadRoutine(sceneName));
            }
        }

        private void BuildUI()
        {
            rootCanvas = gameObject.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Dark parchment / forest backdrop
            var bgGo = new GameObject("Backdrop", typeof(RectTransform));
            bgGo.transform.SetParent(transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.12f, 0.08f, 1f);

            // Center title
            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(bgGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.68f);
            titleRt.anchorMax = new Vector2(0.5f, 0.68f);
            titleRt.sizeDelta = new Vector2(1000f, 120f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = font;
            titleTxt.fontSize = 68;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(1f, 0.85f, 0.25f, 1f);
            titleTxt.text = "CATDOG TOWER DEFENSE";
            var outline = titleGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.08f, 0.02f, 1f);
            outline.effectDistance = new Vector2(4f, -4f);

            // Progress bar frame
            var frameGo = new GameObject("BarFrame", typeof(RectTransform));
            frameGo.transform.SetParent(bgGo.transform, false);
            var frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0.42f);
            frameRt.anchorMax = new Vector2(0.5f, 0.42f);
            frameRt.sizeDelta = new Vector2(920f, 52f);
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.color = new Color(0.22f, 0.14f, 0.06f, 1f);

            // Progress fill
            var fillGo = new GameObject("BarFill", typeof(RectTransform));
            fillGo.transform.SetParent(frameGo.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(6f, 6f);
            fillRt.offsetMax = new Vector2(-6f, -6f);
            progressFill = fillGo.AddComponent<Image>();
            progressFill.color = new Color(0.95f, 0.68f, 0.12f, 1f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;

            // Percent label
            var pctGo = new GameObject("Percent", typeof(RectTransform));
            pctGo.transform.SetParent(frameGo.transform, false);
            var pctRt = pctGo.GetComponent<RectTransform>();
            pctRt.anchorMin = Vector2.zero;
            pctRt.anchorMax = Vector2.one;
            pctRt.offsetMin = Vector2.zero;
            pctRt.offsetMax = Vector2.zero;
            percentText = pctGo.AddComponent<Text>();
            percentText.font = font;
            percentText.fontSize = 28;
            percentText.fontStyle = FontStyle.Bold;
            percentText.alignment = TextAnchor.MiddleCenter;
            percentText.color = Color.white;

            // Tip text
            var tipGo = new GameObject("Tip", typeof(RectTransform));
            tipGo.transform.SetParent(bgGo.transform, false);
            var tipRt = tipGo.GetComponent<RectTransform>();
            tipRt.anchorMin = new Vector2(0.5f, 0.25f);
            tipRt.anchorMax = new Vector2(0.5f, 0.25f);
            tipRt.sizeDelta = new Vector2(1300f, 90f);
            tipText = tipGo.AddComponent<Text>();
            tipText.font = font;
            tipText.fontSize = 30;
            tipText.alignment = TextAnchor.MiddleCenter;
            tipText.color = new Color(0.92f, 0.96f, 0.85f, 1f);

            rootCanvas.enabled = false;
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            isLoading = true;
            Time.timeScale = 1f;
            rootCanvas.enabled = true;
            tipText.text = Tips[Random.Range(0, Tips.Length)];

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"Không thể tải scene '{sceneName}'. Hãy thêm scene vào Build Profiles hoặc kiểm tra tên scene.");
                rootCanvas.enabled = false;
                isLoading = false;
                yield break;
            }
            op.allowSceneActivation = false;

            float elapsed = 0f;
            const float minDisplayTime = 0.85f;

            while (!op.isDone)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawProgress = Mathf.Clamp01(op.progress / 0.9f);
                float visualProgress = Mathf.Min(rawProgress, Mathf.Clamp01(elapsed / minDisplayTime));

                if (progressFill != null) progressFill.fillAmount = visualProgress;
                if (percentText != null) percentText.text = $"Đang tải... {Mathf.RoundToInt(visualProgress * 100f)}%";

                if (op.progress >= 0.9f && elapsed >= minDisplayTime)
                {
                    if (progressFill != null) progressFill.fillAmount = 1f;
                    if (percentText != null) percentText.text = "Đang tải... 100%";
                    op.allowSceneActivation = true;
                }
                yield return null;
            }

            yield return null;
            rootCanvas.enabled = false;
            isLoading = false;
        }
    }
}
