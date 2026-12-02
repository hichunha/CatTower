using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace CatDogTD
{
    /// <summary>
    /// Controls the four tower build buttons and their upgrade branches, plus selling.
    /// </summary>
    public class TowerUI : MonoBehaviour
    {
        [Header("Available Tower Types (4 Towers)")]
        [SerializeField] private TowerData dogArcherData;
        [SerializeField] private TowerData catMageData;
        [SerializeField] private TowerData stoneCatData;
        [SerializeField] private TowerData knightDogData;

        [Header("Panels")]
        [SerializeField] private GameObject buildPanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private GameObject level2UpgradeGroup;
        [SerializeField] private GameObject level3BranchGroup;

        [Header("Build Buttons")]
        [SerializeField] private Button buildDogArcherButton;
        [SerializeField] private Text dogArcherCostText;
        [SerializeField] private Button buildCatMageButton;
        [SerializeField] private Text catMageCostText;
        [SerializeField] private Button buildStoneCatButton;
        [SerializeField] private Text stoneCatCostText;
        [SerializeField] private Button buildKnightDogButton;
        [SerializeField] private Text knightDogCostText;

        [Header("Upgrade Info & Buttons")]
        [SerializeField] private Text towerTitleText;
        [SerializeField] private Text towerStatsText;
        [SerializeField] private Button upgradeToLv2Button;
        [SerializeField] private Text upgradeToLv2CostText;

        [SerializeField] private Button upgradeFireButton;
        [SerializeField] private Text fireCostText;
        [SerializeField] private Button upgradeIceButton;
        [SerializeField] private Text iceCostText;
        [SerializeField] private Button upgradeEarthButton;
        [SerializeField] private Text earthCostText;

        [SerializeField] private Button sellButton;
        [SerializeField] private Text sellValueText;

        private readonly Button[] level4VariantButtons = new Button[3];
        private readonly Text[] level4VariantLabels = new Text[3];
        private readonly Image[] level4VariantIcons = new Image[3];
        private GameObject level4VariantGroup;
        private static readonly string[] Level4StyleNames =
        {
            "C\u01b0\u1eddng H\u00f3a",
            "\u0110a M\u1ee5c Ti\u00eau",
            "\u0110\u1ea1n Xuy\u00ean"
        };

        private Tower selectedTower;
        private bool isGoldSubscribed;

        private void Awake()
        {
            ApplyPanelArtwork(buildPanel);
            ApplyPanelArtwork(upgradePanel);
            ApplyButtonArtwork(buildDogArcherButton, dogArcherData != null ? dogArcherData.level1.icon : null, dogArcherCostText, false);
            ApplyButtonArtwork(buildCatMageButton, catMageData != null ? catMageData.level1.icon : null, catMageCostText, false);
            ApplyButtonArtwork(buildStoneCatButton, stoneCatData != null ? stoneCatData.level1.icon : null, stoneCatCostText, false);
            ApplyButtonArtwork(buildKnightDogButton, knightDogData != null ? knightDogData.level1.icon : null, knightDogCostText, false);
            ApplyButtonArtwork(upgradeToLv2Button, Resources.Load<Sprite>("PowerUps/upgrade_lv2"), upgradeToLv2CostText, true);
            ApplyButtonArtwork(upgradeFireButton, Resources.Load<Sprite>("PowerUps/upgrade_fire"), fireCostText, false);
            ApplyButtonArtwork(upgradeIceButton, Resources.Load<Sprite>("PowerUps/upgrade_ice"), iceCostText, false);
            ApplyButtonArtwork(upgradeEarthButton, Resources.Load<Sprite>("PowerUps/upgrade_earth"), earthCostText, false);
            ApplyButtonArtwork(sellButton, Resources.Load<Sprite>("PowerUps/sell"), sellValueText, true);
            BuildLevel4VariantGroup();
            StylePanelLabels(buildPanel);
            StylePanelLabels(upgradePanel);
            ConfigureAnimatedPreview(buildDogArcherButton, dogArcherData != null ? dogArcherData.level1 : null);
            ConfigureAnimatedPreview(buildCatMageButton, catMageData != null ? catMageData.level1 : null);
            ConfigureAnimatedPreview(buildStoneCatButton, stoneCatData != null ? stoneCatData.level1 : null);
            ConfigureAnimatedPreview(buildKnightDogButton, knightDogData != null ? knightDogData.level1 : null);

            if (buildDogArcherButton != null)
                buildDogArcherButton.onClick.AddListener(() => TryBuild(dogArcherData));

            if (buildCatMageButton != null)
                buildCatMageButton.onClick.AddListener(() => TryBuild(catMageData));

            if (buildStoneCatButton != null)
                buildStoneCatButton.onClick.AddListener(() => TryBuild(stoneCatData));

            if (buildKnightDogButton != null)
                buildKnightDogButton.onClick.AddListener(() => TryBuild(knightDogData));

            if (upgradeToLv2Button != null)
                upgradeToLv2Button.onClick.AddListener(OnUpgradeLv2Clicked);

            if (upgradeFireButton != null)
                upgradeFireButton.onClick.AddListener(() => OnUpgradeLv3Clicked(ElementType.Fire));

            if (upgradeIceButton != null)
                upgradeIceButton.onClick.AddListener(() => OnUpgradeLv3Clicked(ElementType.Ice));

            if (upgradeEarthButton != null)
                upgradeEarthButton.onClick.AddListener(() => OnUpgradeLv3Clicked(GetThirdBranchElement()));

            if (sellButton != null)
                sellButton.onClick.AddListener(OnSellClicked);

            HideAll();
        }

        private static void ApplyPanelArtwork(GameObject panel)
        {
            if (panel == null) return;
            var image = panel.GetComponent<Image>();
            if (image != null)
                RuntimeButtonArt.ApplyPanel(image, Color.white);
        }

        private static void StylePanelLabels(GameObject panel)
        {
            if (panel == null) return;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Text[] labels = panel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
                StylePanelLabel(labels[i], font);
        }

        private static void StylePanelLabel(Text label, Font font)
        {
            if (label == null) return;
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.color = new Color(1f, 0.94f, 0.8f, 1f);
            label.raycastTarget = false;
            var outline = label.GetComponent<Outline>();
            if (outline == null) outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.17f, 0.08f, 0.035f, 0.96f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
        }

        private static void ApplyButtonArtwork(Button button, Sprite iconSprite, Text label, bool horizontal)
        {
            if (button == null) return;
            var background = button.GetComponent<Image>();
            if (background != null)
            {
                RuntimeButtonArt.Apply(button);
                background.color = Color.white;
            }

            var outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.78f, 0.28f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (label != null) StylePanelLabel(label, font);
            if (iconSprite == null) return;
            var iconObject = new GameObject("ArtworkIcon", typeof(RectTransform), typeof(SVGImage));
            iconObject.transform.SetParent(button.transform, false);
            var rt = iconObject.GetComponent<RectTransform>();
            var image = iconObject.GetComponent<SVGImage>();
            image.sprite = iconSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (label != null) label.raycastTarget = false;
            if (horizontal)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(8f, 0f);
                rt.sizeDelta = new Vector2(46f, 46f);
                if (label != null)
                {
                    var textRt = label.rectTransform;
                    textRt.anchorMin = new Vector2(0.2f, 0f);
                    textRt.anchorMax = Vector2.one;
                    textRt.offsetMin = new Vector2(3f, 3f);
                    textRt.offsetMax = new Vector2(-4f, -3f);
                }
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.77f);
                rt.sizeDelta = new Vector2(42f, 42f);
                if (label != null)
                {
                    var textRt = label.rectTransform;
                    textRt.anchorMin = new Vector2(0f, 0.02f);
                    textRt.anchorMax = new Vector2(1f, 0.48f);
                    textRt.offsetMin = new Vector2(4f, 2f);
                    textRt.offsetMax = new Vector2(-4f, -2f);
                }
            }
        }

        private static void ConfigureAnimatedPreview(Button button, TowerTierStats stats)
        {
            if (button == null || stats == null) return;
            var iconTransform = button.transform.Find("ArtworkIcon");
            if (iconTransform == null) return;
            var icon = iconTransform.GetComponent<SVGImage>();
            if (icon == null) return;
            var animation = iconTransform.GetComponent<TowerButtonAnimation>();
            if (animation == null) animation = iconTransform.gameObject.AddComponent<TowerButtonAnimation>();
            animation.Configure(stats.idleSprite != null ? stats.idleSprite : stats.icon, stats.animatorOverride);
        }

        private void OnEnable()
        {
            EnsureSubscribed();
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDisable()
        {
            if (isGoldSubscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnGoldChanged -= HandleGoldChanged;
            }
            isGoldSubscribed = false;
        }

        private void EnsureSubscribed()
        {
            if (!isGoldSubscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnGoldChanged += HandleGoldChanged;
                isGoldSubscribed = true;
            }
        }

        public void ShowBuildMenu(TowerSpot spot)
        {
            selectedTower = null;
            if (upgradePanel != null) upgradePanel.SetActive(false);
            if (buildPanel != null)
            {
                buildPanel.SetActive(true);
                AnimatePanelOpen(buildPanel);
            }
            RefreshBuildButtons();
        }

        public void ShowUpgradeMenu(Tower tower)
        {
            selectedTower = tower;
            if (buildPanel != null) buildPanel.SetActive(false);
            if (upgradePanel != null)
            {
                upgradePanel.SetActive(true);
                AnimatePanelOpen(upgradePanel);
            }
            RefreshUpgradePanel();
        }

        private Coroutine panelAnimRoutine;

        private void AnimatePanelOpen(GameObject panel)
        {
            if (panel == null || !gameObject.activeInHierarchy) return;
            if (panelAnimRoutine != null) StopCoroutine(panelAnimRoutine);
            panelAnimRoutine = StartCoroutine(PanelPopRoutine(panel));
        }

        private static System.Collections.IEnumerator PanelPopRoutine(GameObject panel)
        {
            var cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.AddComponent<CanvasGroup>();

            Transform tf = panel.transform;
            float elapsed = 0f;
            const float duration = 0.16f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                float scale = Mathf.Lerp(0.86f, 1f, ease);
                tf.localScale = new Vector3(scale, scale, 1f);
                cg.alpha = ease;
                yield return null;
            }
            tf.localScale = Vector3.one;
            cg.alpha = 1f;
        }

        public void HideAll()
        {
            selectedTower = null;
            if (buildPanel != null) buildPanel.SetActive(false);
            if (upgradePanel != null) upgradePanel.SetActive(false);
        }

        private void HandleGoldChanged(int _)
        {
            RefreshBuildButtons();
            if (upgradePanel != null && upgradePanel.activeSelf && selectedTower != null) RefreshUpgradePanel();
        }

        private void RefreshBuildButtons()
        {
            RefreshSingleBuildButton(dogArcherData, buildDogArcherButton, dogArcherCostText, "Mèo Cung");
            RefreshSingleBuildButton(catMageData, buildCatMageButton, catMageCostText, "Mèo Phép");
            RefreshSingleBuildButton(stoneCatData, buildStoneCatButton, stoneCatCostText, "Mèo Đá");
            RefreshSingleBuildButton(knightDogData, buildKnightDogButton, knightDogCostText, "Hiệp Sĩ");
        }

        private static void RefreshSingleBuildButton(TowerData data, Button btn, Text costText, string shortName)
        {
            if (data == null)
            {
                if (btn != null) btn.gameObject.SetActive(false);
                return;
            }
            if (btn != null) btn.gameObject.SetActive(true);
            if (costText != null) costText.text = $"{shortName}\n{data.level1.cost}g";
            if (btn != null && GameManager.Instance != null)
                btn.interactable = GameManager.Instance.CanAfford(data.level1.cost);
        }

        private void RefreshUpgradePanel()
        {
            if (selectedTower == null || selectedTower.Data == null) return;

            var stats = selectedTower.CurrentStats;
            if (towerTitleText != null)
                towerTitleText.text = $"{selectedTower.Data.displayName} - {stats.tierName}";

            if (towerStatsText != null)
            {
                towerStatsText.text = selectedTower.Data.isBarracksTower
                    ? $"DMG: {stats.damage:0} | HP Lính: {stats.defenderMaxHP:0} | SL: {stats.defenderCount}"
                    : $"DMG: {stats.damage:0} | Tốc độ: {stats.fireRate:0.0}/s | Tầm: {stats.range:0.0}";
            }

            bool canLv2 = selectedTower.CanUpgradeToLevel2();
            bool canLv3 = selectedTower.CanUpgradeToLevel3();
            bool canLv4 = selectedTower.CanUpgradeToLevel4();

            if (level2UpgradeGroup != null) level2UpgradeGroup.SetActive(canLv2);
            if (level3BranchGroup != null) level3BranchGroup.SetActive(canLv3);
            if (level4VariantGroup != null) level4VariantGroup.SetActive(canLv4);

            if (canLv2)
            {
                int cost = selectedTower.Data.level2.cost;
                ConfigureAnimatedPreview(upgradeToLv2Button, selectedTower.Data.level2);
                if (upgradeToLv2CostText != null) upgradeToLv2CostText.text = $"Nâng Cấp 2 ({cost}g)";
                if (upgradeToLv2Button != null && GameManager.Instance != null)
                    upgradeToLv2Button.interactable = GameManager.Instance.CanAfford(cost);
            }

            if (canLv3)
            {
                ElementType thirdBranchElement = GetThirdBranchElement();
                string thirdBranchLabel = thirdBranchElement == ElementType.Dark ? "Bóng tối" : "Đất";
                SetupBranchButton(ElementType.Fire, upgradeFireButton, fireCostText, "Lửa");
                SetupBranchButton(ElementType.Ice, upgradeIceButton, iceCostText, "Băng");
                SetupBranchButton(thirdBranchElement, upgradeEarthButton, earthCostText, thirdBranchLabel);
                ConfigureAnimatedPreview(upgradeFireButton, selectedTower.Data.GetLevel3Branch(ElementType.Fire));
                ConfigureAnimatedPreview(upgradeIceButton, selectedTower.Data.GetLevel3Branch(ElementType.Ice));
                ConfigureAnimatedPreview(upgradeEarthButton, selectedTower.Data.GetLevel3Branch(thirdBranchElement));
            }

            if (canLv4)
                for (int i = 0; i < level4VariantButtons.Length; i++) SetupLevel4VariantButton(i);

            if (sellValueText != null)
                sellValueText.text = $"Bán (+{selectedTower.GetSellValue()}g)";
        }

        private void BuildLevel4VariantGroup()
        {
            if (upgradePanel == null) return;
            level4VariantGroup = new GameObject("Level4VariantGroup", typeof(RectTransform));
            level4VariantGroup.transform.SetParent(upgradePanel.transform, false);
            var groupRect = level4VariantGroup.GetComponent<RectTransform>();
            groupRect.anchorMin = groupRect.anchorMax = new Vector2(0.5f, 0.5f);
            groupRect.pivot = new Vector2(0.5f, 0.5f);
            groupRect.anchoredPosition = Vector2.zero;
            groupRect.sizeDelta = new Vector2(900f, 150f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < level4VariantButtons.Length; i++)
            {
                int style = i;
                var buttonObject = new GameObject("Level4Style" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(level4VariantGroup.transform, false);
                var rect = buttonObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2((i - 1) * 300f, 0f);
                rect.sizeDelta = new Vector2(270f, 142f);

                var button = buttonObject.GetComponent<Button>();
                RuntimeButtonArt.Apply(button);
                var background = buttonObject.GetComponent<Image>();
                background.color = Color.white;
                button.targetGraphic = background;
                button.onClick.AddListener(() => OnUpgradeLv4Clicked(style));
                level4VariantButtons[i] = button;

                var iconObject = new GameObject("VariantArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconObject.transform.SetParent(buttonObject.transform, false);
                var iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.37f);
                iconRect.anchorMax = new Vector2(0.5f, 1f);
                iconRect.offsetMin = new Vector2(-62f, 0f);
                iconRect.offsetMax = new Vector2(62f, -5f);
                var icon = iconObject.GetComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                level4VariantIcons[i] = icon;

                var labelObject = new GameObject("StyleLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                labelObject.transform.SetParent(buttonObject.transform, false);
                var labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 0.38f);
                labelRect.offsetMin = new Vector2(4f, 3f);
                labelRect.offsetMax = new Vector2(-4f, -2f);
                var label = labelObject.GetComponent<Text>();
                label.font = font;
                label.fontSize = 18;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.raycastTarget = false;
                level4VariantLabels[i] = label;
            }
            level4VariantGroup.SetActive(false);
        }

        private void SetupLevel4VariantButton(int variantIndex)
        {
            if (selectedTower == null) return;
            var variant = selectedTower.Data.GetLevel4Variant(selectedTower.CurrentStats.element, variantIndex);
            var button = level4VariantButtons[variantIndex];
            if (variant == null)
            {
                button.gameObject.SetActive(false);
                return;
            }

            button.gameObject.SetActive(true);
            level4VariantIcons[variantIndex].sprite = variant.icon;
            level4VariantLabels[variantIndex].text = $"{Level4StyleNames[variantIndex]}\n({variant.cost}g)";
            button.interactable = GameManager.Instance != null && GameManager.Instance.CanAfford(variant.cost);
        }

        private void SetupBranchButton(ElementType elem, Button btn, Text label, string prefix)
        {
            if (selectedTower == null || selectedTower.Data == null) return;
            var branch = selectedTower.Data.GetLevel3Branch(elem);
            if (branch == null) return;

            if (label != null) label.text = $"{prefix}\n({branch.cost}g)";
            if (btn != null && GameManager.Instance != null)
                btn.interactable = GameManager.Instance.CanAfford(branch.cost);
        }

        private void TryBuild(TowerData data)
        {
            if (TowerSelectionManager.Instance != null)
            {
                TowerSelectionManager.Instance.BuildTowerOnSelectedSpot(data);
            }
        }

        private void OnUpgradeLv2Clicked()
        {
            if (selectedTower != null && selectedTower.TryUpgradeToLevel2())
            {
                if (TowerSelectionManager.Instance != null)
                    TowerSelectionManager.Instance.DeselectAll();
            }
        }

        private ElementType GetThirdBranchElement()
        {
            return selectedTower != null &&
                selectedTower.Data != null &&
                selectedTower.Data.category == TowerCategory.DogArcher
                ? ElementType.Dark
                : ElementType.Earth;
        }

        private void OnUpgradeLv3Clicked(ElementType element)
        {
            if (selectedTower != null && selectedTower.TryUpgradeToLevel3(element))
            {
                if (TowerSelectionManager.Instance != null)
                    TowerSelectionManager.Instance.DeselectAll();
            }
        }

        private void OnUpgradeLv4Clicked(int variantIndex)
        {
            if (selectedTower != null && selectedTower.TryUpgradeToLevel4(variantIndex))
            {
                if (TowerSelectionManager.Instance != null)
                    TowerSelectionManager.Instance.DeselectAll();
            }
        }

        private void OnSellClicked()
        {
            if (selectedTower != null)
            {
                selectedTower.Sell();
                if (TowerSelectionManager.Instance != null)
                    TowerSelectionManager.Instance.DeselectAll();
            }
        }
    }
}
