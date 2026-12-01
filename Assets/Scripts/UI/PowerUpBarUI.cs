using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace CatDogTD
{
    /// <summary>
    /// Displays the 3 in-game Power-Up skill buttons (Earthquake, Meteor, HeroGuard)
    /// at the bottom-left corner of the HUD, updating item counts live.
    /// </summary>
    public class PowerUpBarUI : MonoBehaviour
    {
        private struct SkillSlot
        {
            public PowerUpType type;
            public Button button;
            public Image bgImage;
            public SVGImage iconImage;
            public Text countText;
            public Outline highlight;
            public Image rotationRing;
            public RectTransform rotationRingTransform;
            public bool isSelected;
        }

        private SkillSlot[] slots;
        private Text hintText;
        private GameObject hintRoot;

        private void Awake()
        {
            BuildBarUI();
        }

        private void OnEnable()
        {
            PlayerProgress.OnProgressChanged += RefreshCounts;
            if (PowerUpManager.Instance != null)
                PowerUpManager.Instance.OnPendingSkillChanged += HandlePendingChanged;
        }

        private void Start()
        {
            // OnEnable can run before PowerUpManager.Awake, so bind here only when
            // the manager became available later. Avoid duplicate event handlers.
            BindPowerUpManager();
            RefreshCounts();
        }

        private void Update()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].isSelected && slots[i].rotationRingTransform != null &&
                    slots[i].rotationRing != null && slots[i].rotationRing.enabled)
                {
                    slots[i].rotationRingTransform.Rotate(0f, 0f, -32f * Time.unscaledDeltaTime);
                }
            }
        }

        private void BindPowerUpManager()
        {
            if (PowerUpManager.Instance == null) return;
            PowerUpManager.Instance.OnPendingSkillChanged -= HandlePendingChanged;
            PowerUpManager.Instance.OnPendingSkillChanged += HandlePendingChanged;
            HandlePendingChanged(PowerUpManager.Instance.PendingTargetSkill);
        }

        private void OnDisable()
        {
            PlayerProgress.OnProgressChanged -= RefreshCounts;
            if (PowerUpManager.Instance != null)
                PowerUpManager.Instance.OnPendingSkillChanged -= HandlePendingChanged;
        }

        private void BuildBarUI()
        {
            var rt = GetComponent<RectTransform>();
            if (rt == null) rt = gameObject.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(14f, 14f);
            rt.sizeDelta = new Vector2(210f, 70f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            PowerUpType[] types = { PowerUpType.Earthquake, PowerUpType.Meteor, PowerUpType.HeroGuard };
            string[] iconNames = { "power_earthquake", "power_meteor", "power_guardian" };
            slots = new SkillSlot[types.Length];

            for (int i = 0; i < types.Length; i++)
            {
                PowerUpType t = types[i];
                var btnGo = new GameObject($"Skill_{t}", typeof(RectTransform));
                btnGo.transform.SetParent(transform, false);

                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = Vector2.zero;
                btnRt.anchorMax = Vector2.zero;
                btnRt.pivot = Vector2.zero;
                btnRt.anchoredPosition = new Vector2(i * 70f, 0f);
                btnRt.sizeDelta = new Vector2(64f, 64f);

                var img = btnGo.AddComponent<Image>();
                RuntimeButtonArt.Apply(img);
                Color slotTint = Color.Lerp(Color.white, PlayerProgress.GetThemeColor(t), 0.14f);
                slotTint.a = 0.68f;
                img.color = slotTint;
                img.raycastTarget = true;

                var outline = btnGo.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.72f, 0.34f, 0.95f);
                outline.effectDistance = new Vector2(2f, -2f);

                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = img;
                RuntimeButtonArt.Apply(btn);
                // These HUD controls stay visually steady. Unity's default ColorTint
                // transition can flash the whole card during touch/pointer changes.
                btn.transition = Selectable.Transition.None;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                PowerUpType captured = t;
                btn.onClick.AddListener(() => PowerUpManager.Instance?.OnSkillButtonClicked(captured));

                // Large skill illustration
                var iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(btnGo.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.7f);
                iconRt.sizeDelta = new Vector2(32f, 32f);
                var icon = iconGo.AddComponent<SVGImage>();
                icon.sprite = Resources.Load<Sprite>($"PowerUps/{iconNames[i]}");
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                var ringGo = new GameObject("RotationRing", typeof(RectTransform), typeof(Image));
                ringGo.transform.SetParent(btnGo.transform, false);
                var ringRt = ringGo.GetComponent<RectTransform>();
                ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.7f);
                ringRt.sizeDelta = new Vector2(40f, 40f);
                var ring = ringGo.GetComponent<Image>();
                ring.sprite = RuntimeButtonArt.RotationRingSprite;
                ring.color = new Color(1f, 0.77f, 0.34f, 0.45f);
                ring.raycastTarget = false;

                // Skill name
                var lblGo = new GameObject("Label", typeof(RectTransform));
                lblGo.transform.SetParent(btnGo.transform, false);
                var lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0f, 0.02f);
                lblRt.anchorMax = new Vector2(1f, 0.34f);
                lblRt.offsetMin = new Vector2(1f, 0f);
                lblRt.offsetMax = new Vector2(-1f, 0f);
                var lbl = lblGo.AddComponent<Text>();
                lbl.font = font;
                lbl.fontSize = 10;
                lbl.fontStyle = FontStyle.Bold;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.color = new Color(1f, 0.97f, 0.87f, 1f);
                lbl.text = PlayerProgress.GetDisplayName(t);
                lbl.raycastTarget = false;
                var labelOutline = lbl.gameObject.AddComponent<Outline>();
                labelOutline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
                labelOutline.effectDistance = new Vector2(1f, -1f);

                // Count medallion
                var badgeGo = new GameObject("CountBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(btnGo.transform, false);
                var badgeRt = badgeGo.GetComponent<RectTransform>();
                badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(1f, 1f);
                badgeRt.pivot = new Vector2(1f, 1f);
                badgeRt.anchoredPosition = new Vector2(-2f, -2f);
                badgeRt.sizeDelta = new Vector2(31f, 19f);
                badgeGo.GetComponent<Image>().color = new Color(0.24f, 0.15f, 0.09f, 0.82f);
                badgeGo.GetComponent<Image>().raycastTarget = false;
                var badgeOutline = badgeGo.AddComponent<Outline>();
                badgeOutline.effectColor = new Color(0.94f, 0.66f, 0.25f, 0.95f);
                badgeOutline.effectDistance = new Vector2(1.5f, -1.5f);

                var cntGo = new GameObject("Count", typeof(RectTransform));
                cntGo.transform.SetParent(badgeGo.transform, false);
                var cntRt = cntGo.GetComponent<RectTransform>();
                cntRt.anchorMin = Vector2.zero;
                cntRt.anchorMax = Vector2.one;
                cntRt.offsetMin = Vector2.zero;
                cntRt.offsetMax = Vector2.zero;
                var cnt = cntGo.AddComponent<Text>();
                cnt.font = font;
                cnt.fontSize = 11;
                cnt.fontStyle = FontStyle.Bold;
                cnt.alignment = TextAnchor.MiddleCenter;
                cnt.color = new Color(1f, 0.9f, 0.45f, 1f);
                cnt.raycastTarget = false;

                slots[i] = new SkillSlot
                {
                    type = t,
                    button = btn,
                    bgImage = img,
                    iconImage = icon,
                    countText = cnt,
                    highlight = outline,
                    rotationRing = ring,
                    rotationRingTransform = ringRt
                };
            }

            // Hint label above bar when targeting
            var hintGo = new GameObject("Hint", typeof(RectTransform));
            hintRoot = hintGo;
            hintGo.transform.SetParent(transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 1f);
            hintRt.anchorMax = new Vector2(0f, 1f);
            hintRt.pivot = new Vector2(0f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 8f);
            hintRt.sizeDelta = new Vector2(250f, 30f);
            var hintBg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            hintBg.transform.SetParent(hintGo.transform, false);
            var hintBgRt = hintBg.GetComponent<RectTransform>();
            hintBgRt.anchorMin = Vector2.zero;
            hintBgRt.anchorMax = Vector2.one;
            hintBgRt.offsetMin = Vector2.zero;
            hintBgRt.offsetMax = Vector2.zero;
            RuntimeButtonArt.Apply(hintBg.GetComponent<Image>());
            hintBg.GetComponent<Image>().color = new Color(0.85f, 0.65f, 0.35f, 0.82f);
            var hintOutline = hintBg.AddComponent<Outline>();
            hintOutline.effectColor = new Color(0.94f, 0.66f, 0.25f, 0.95f);
            hintOutline.effectDistance = new Vector2(1f, -1f);
            hintBg.AddComponent<Shadow>().effectDistance = new Vector2(0f, -2f);
            var hintLabel = new GameObject("Label", typeof(RectTransform));
            hintLabel.transform.SetParent(hintGo.transform, false);
            var hintLabelRt = hintLabel.GetComponent<RectTransform>();
            hintLabelRt.anchorMin = Vector2.zero;
            hintLabelRt.anchorMax = Vector2.one;
            hintLabelRt.offsetMin = new Vector2(8f, 0f);
            hintLabelRt.offsetMax = new Vector2(-8f, 0f);
            hintText = hintLabel.AddComponent<Text>();
            hintText.font = font;
            hintText.fontSize = 15;
            hintText.fontStyle = FontStyle.Bold;
            hintText.color = new Color(1f, 0.92f, 0.25f, 1f);
            hintText.alignment = TextAnchor.MiddleLeft;
            hintText.raycastTarget = false;
            hintText.gameObject.SetActive(false);
            hintRoot.SetActive(false);
        }

        private void RefreshCounts()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                int count = PlayerProgress.GetItemCount(slots[i].type);
                if (slots[i].countText != null)
                    slots[i].countText.text = $"x{count}";
                if (slots[i].button != null)
                    slots[i].button.interactable = count > 0;
                if (slots[i].rotationRing != null)
                    slots[i].rotationRing.enabled = count > 0;
            }
            ApplySlotColors(PowerUpManager.Instance != null ? PowerUpManager.Instance.PendingTargetSkill : null);
        }

        private void HandlePendingChanged(PowerUpType? pending)
        {
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    bool selected = pending.HasValue && pending.Value == slots[i].type;
                    if (slots[i].highlight != null)
                    {
                        slots[i].highlight.effectColor = selected
                            ? new Color(1f, 0.92f, 0.15f, 1f)
                            : new Color(0.67f, 0.77f, 0.92f, 0.9f);
                    }
                }
            }

            ApplySlotColors(pending);

            if (hintText != null)
            {
                if (hintRoot != null) hintRoot.SetActive(pending.HasValue);
                if (pending.HasValue)
                    hintText.text = $"Chạm lên bản đồ để thả {PlayerProgress.GetDisplayName(pending.Value)}!";
            }
        }

        private void ApplySlotColors(PowerUpType? pending)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].bgImage == null) continue;
                Color theme = PlayerProgress.GetThemeColor(slots[i].type);
                int count = PlayerProgress.GetItemCount(slots[i].type);
                bool selected = pending.HasValue && pending.Value == slots[i].type;
                slots[i].isSelected = selected;
                Color slotColor = count <= 0
                    ? Color.Lerp(new Color(0.34f, 0.25f, 0.17f, 1f), theme, 0.08f)
                    : selected ? Color.Lerp(Color.white, theme, 0.2f) : Color.Lerp(Color.white, theme, 0.14f);
                slotColor.a = count <= 0 ? 0.48f : selected ? 0.86f : 0.68f;
                slots[i].bgImage.color = slotColor;
                if (slots[i].rotationRing != null)
                    slots[i].rotationRing.color = selected
                        ? new Color(1f, 0.86f, 0.42f, 0.95f)
                        : new Color(1f, 0.77f, 0.34f, 0.42f);
            }
        }
    }
}
