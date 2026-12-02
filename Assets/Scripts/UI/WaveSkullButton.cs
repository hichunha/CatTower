using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>
    /// Kingdom Rush-style Skull icon placed in front of enemy spawn portals.
    /// - Hiển thị khi hết thời gian wave hiện tại và wave kế tiếp sẵn sàng
    /// - Nhấn vào skull để gọi wave kế tiếp
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class WaveSkullButton : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private float pulseSpeed = 2.5f;
        [SerializeField] private float baseScale = 0.9f;
        [SerializeField, Tooltip("Lane của đầu lâu. Để -1 để tự nhận diện theo tên/điểm vào đường.")]
        private int laneIndex = -1;

        // Ring UI (World Space Canvas với Image filled radial)
        private GameObject ringCanvasGo;
        private Image ringImage;
        private float maxCountdown = 10f;

        private CircleCollider2D col;
        private bool isVisible;
        private Vector3 authoredScale;
        private static Sprite cachedSkullSprite;
        private static Texture2D cachedRingTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeSprites()
        {
            cachedSkullSprite = null;
            cachedRingTex = null;
        }

        private void Awake()
        {
            // Preserve the Inspector/parent scale. The pulse is only an animation multiplier.
            authoredScale = transform.localScale;
            baseScale = Mathf.Min(baseScale, 0.68f);
            col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            if (col.radius < 0.45f) col.radius = 0.5f;

            // --- Skull Icon ---
            if (iconRenderer == null)
            {
                iconRenderer = GetComponentInChildren<SpriteRenderer>();
                if (iconRenderer == null)
                {
                    var iconGo = new GameObject("SkullIcon");
                    iconGo.transform.SetParent(transform, false);
                    iconRenderer = iconGo.AddComponent<SpriteRenderer>();
                    iconRenderer.sortingOrder = 45;
                }
            }

            if (iconRenderer.sprite == null)
                iconRenderer.sprite = GetOrCreateSkullSprite();

            // --- Circular Progress Ring (World Space Canvas) ---
            BuildRingCanvas();

            // Ẩn mặc định; Update sẽ bật lại nếu đường có quái ở đợt kế tiếp.
            SetVisible(false);
        }

        private void BuildRingCanvas()
        {
            ringCanvasGo = new GameObject("RingCanvas");
            ringCanvasGo.transform.SetParent(transform, false);
            ringCanvasGo.transform.localPosition = Vector3.zero;
            ringCanvasGo.transform.localScale = Vector3.one * 0.0125f; // scale world-to-canvas

            var canvas = ringCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 44; // below skull icon (45)

            var rt = ringCanvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(100f, 100f);

            // Background circle (dark, semi-transparent)
            var bgGo = new GameObject("RingBG", typeof(RectTransform));
            bgGo.transform.SetParent(ringCanvasGo.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(100f, 100f);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = GetOrCreateRingSprite();
            bgImg.color = new Color(0.12f, 0.08f, 0.04f, 0.28f);

            // Foreground ring (orange/gold countdown fill)
            var fgGo = new GameObject("RingFill", typeof(RectTransform));
            fgGo.transform.SetParent(ringCanvasGo.transform, false);
            var fgRt = fgGo.GetComponent<RectTransform>();
            fgRt.sizeDelta = new Vector2(100f, 100f);
            ringImage = fgGo.AddComponent<Image>();
            ringImage.sprite = GetOrCreateRingSprite();
            ringImage.type = Image.Type.Filled;
            ringImage.fillMethod = Image.FillMethod.Radial360;
            ringImage.fillOrigin = (int)Image.Origin360.Top;
            ringImage.fillClockwise = false; // fill drains clockwise (countdown)
            ringImage.color = new Color(0.82f, 0.58f, 0.27f, 0.72f);
            ringImage.fillAmount = 1f;
        }

        private void Start()
        {
            ResolveLaneIndex();
            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnCanCallNextWaveChanged += HandleCanCallChanged;
                WaveSpawner.Instance.OnWaveCountdownChanged += HandleCountdownChanged;
                RefreshAvailability();
            }
            else
            {
                SetVisible(false);
            }
        }

        private void OnDestroy()
        {
            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnCanCallNextWaveChanged -= HandleCanCallChanged;
                WaveSpawner.Instance.OnWaveCountdownChanged -= HandleCountdownChanged;
            }
        }

        private void Update()
        {
            // Luôn đồng bộ hiển thị theo đợt kế tiếp để đầu lâu chỉ hiện ở đường có quái.
            RefreshAvailability();

            if (!isVisible) return;
            // Pulse skull icon nhẹ
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * 0.035f;
            transform.localScale = authoredScale * (baseScale * pulse);
            float blink = 0.82f + 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed * 1.4f));
            iconRenderer.color = new Color(1f, 1f, 1f, blink);

            // Đồng bộ ring trực tiếp từ WaveSpawner mỗi frame để đảm bảo mượt 60fps
            if (ringImage != null && WaveSpawner.Instance != null && WaveSpawner.Instance.IsCountingDown)
            {
                float maxSec = WaveSpawner.Instance.TimeBetweenWaves;
                UpdateRingVisual(WaveSpawner.Instance.CountdownRemaining, maxSec);
            }
        }

        public void OnTapped()
        {
            if (!isVisible || WaveSpawner.Instance == null) return;
            WaveSpawner.Instance.StartNextWave(laneIndex);
        }

        private void HandleCanCallChanged(bool canCall)
        {
            RefreshAvailability();
            if (isVisible && ringImage != null)
            {
                ringImage.fillAmount = 1f;
                maxCountdown = 10f; // reset max mỗi lần hiện
            }
        }

        private void RefreshAvailability()
        {
            ResolveLaneIndex();
            bool hasEnemyOnLane = WaveSpawner.Instance != null &&
                                  WaveSpawner.Instance.HasEnemiesOnLaneInNextWave(laneIndex);
            if (hasEnemyOnLane == isVisible) return;
            SetVisible(hasEnemyOnLane);
        }

        private void ResolveLaneIndex()
        {
            if (PathManager.Instance == null) return;

            string laneObjectName = gameObject.name.StartsWith("Skull_", System.StringComparison.OrdinalIgnoreCase)
                ? gameObject.name.Substring("Skull_".Length)
                : gameObject.name;
            int namedLaneIndex = PathManager.Instance.GetGroundLaneIndexByName(laneObjectName);
            if (namedLaneIndex >= 0)
            {
                laneIndex = namedLaneIndex;
                return;
            }

            if (laneIndex < 0)
                laneIndex = PathManager.Instance.GetClosestGroundLaneIndex(transform.position);
        }

        private void HandleCountdownChanged(float seconds)
        {
            if (ringImage == null) return;
            if (seconds > maxCountdown) maxCountdown = seconds;
            UpdateRingVisual(seconds, maxCountdown);
        }

        private void UpdateRingVisual(float seconds, float maxSeconds)
        {
            if (ringImage == null) return;
            float t = maxSeconds > 0f ? Mathf.Clamp01(seconds / maxSeconds) : 0f;
            ringImage.fillAmount = t;
            ringImage.color = Color.Lerp(
                new Color(0.78f, 0.34f, 0.25f, 0.78f),
                new Color(0.84f, 0.64f, 0.32f, 0.78f),
                t
            );
        }

        private void SetVisible(bool visible)
        {
            isVisible = visible;
            if (iconRenderer != null) iconRenderer.enabled = visible;
            if (col != null) col.enabled = visible;

            // Hiện/ẩn ring canvas
            if (ringCanvasGo != null)
                ringCanvasGo.SetActive(visible);

            if (visible && ringImage != null)
                ringImage.fillAmount = 1f; // reset khi hiện
        }

        // ── Procedural sprites ───────────────────────────────────────────────

        private static Sprite GetOrCreateSkullSprite()
        {
            if (cachedSkullSprite != null) return cachedSkullSprite;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            float half = size * 0.5f;
            float outerR = 44f;
            float borderR = 39f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    Color c = Color.clear;
                    if (dist <= outerR)
                    {
                        c = dist > borderR
                            ? new Color(0.72f, 0.53f, 0.28f, 1f)
                            : new Color(0.59f, 0.29f, 0.26f, 0.94f);

                        // White skull cranium
                        float sx = dx;
                        float sy = dy - 5f;
                        bool inCranium = (sx * sx) / (19f * 19f) + (sy * sy) / (17f * 17f) <= 1f;
                        // Jaw
                        bool inJaw = Mathf.Abs(dx) <= 10.5f && dy >= -22f && dy <= -8f;

                        if (inCranium || inJaw)
                        {
                            c = new Color(0.9f, 0.86f, 0.75f, 1f);
                            float le = (dx + 7f) * (dx + 7f) + (dy - 4f) * (dy - 4f);
                            float re = (dx - 7f) * (dx - 7f) + (dy - 4f) * (dy - 4f);
                            bool nose = Mathf.Abs(dx) <= 2.2f && dy >= -8f && dy <= -3f;
                            bool teeth = (Mathf.Abs(dx + 4.5f) < 1.2f || Mathf.Abs(dx) < 1.2f || Mathf.Abs(dx - 4.5f) < 1.2f)
                                         && dy >= -22f && dy <= -15f;

                            if (le <= 18f || re <= 18f || nose || teeth)
                                c = new Color(0.24f, 0.14f, 0.11f, 1f);
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedSkullSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedSkullSprite;
        }

        /// <summary>Tạo texture hình tròn trắng dùng cho Image ring (Filled Radial360)</summary>
        private static Sprite GetOrCreateRingSprite()
        {
            if (cachedRingTex != null)
                return Sprite.Create(cachedRingTex, new Rect(0, 0, cachedRingTex.width, cachedRingTex.height), new Vector2(0.5f, 0.5f), 100f);

            const int size = 128;
            cachedRingTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            cachedRingTex.filterMode = FilterMode.Bilinear;

            float half = size * 0.5f;
            float outerR = 60f;
            float innerR = 42f; // độ dày vòng

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Anti-alias tại mép ngoài và mép trong
                    float outerAlpha = Mathf.Clamp01(outerR - dist + 1f);
                    float innerAlpha = Mathf.Clamp01(dist - innerR + 1f);
                    float alpha = Mathf.Min(outerAlpha, innerAlpha);

                    cachedRingTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            cachedRingTex.Apply();
            return Sprite.Create(cachedRingTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
