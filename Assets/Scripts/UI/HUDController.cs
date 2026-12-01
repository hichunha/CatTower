using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    public class HUDController : MonoBehaviour
    {
        [Header("Top Bar")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text livesText;
        [SerializeField] private Text waveText;

        [Header("Controls")]
        [SerializeField] private Button nextWaveButton;
        [SerializeField] private Button speedButton;
        [SerializeField] private Text speedButtonText;
        [SerializeField] private Button pauseButton;

        [Header("End / Pause Screens")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;

        private void Start()
        {
            if (nextWaveButton != null)
                nextWaveButton.gameObject.SetActive(false);
            ApplyHudTheme();
            Debug.Log($"[HUD] Start: goldText={goldText != null}, livesText={livesText != null}, waveText={waveText != null}");

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGoldChanged     += UpdateGold;
                GameManager.Instance.OnLivesChanged    += UpdateLives;
                GameManager.Instance.OnGameStateChanged += HandleGameState;
                GameManager.Instance.OnSpeedChanged    += UpdateSpeedLabel;

                UpdateGold(GameManager.Instance.Gold);
                UpdateLives(GameManager.Instance.Lives, GameManager.Instance.MaxLives);
                UpdateSpeedLabel(GameManager.Instance.IsFastForward);
                Debug.Log($"[HUD] Wired to GameManager OK: Gold={GameManager.Instance.Gold}, Lives={GameManager.Instance.Lives}");
            }
            else
            {
                Debug.LogError("[HUD] GameManager.Instance == null ! GameManagers object bi thieu trong scene.");
            }

            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnWaveChanged          += UpdateWave;
                UpdateWave(0, WaveSpawner.Instance.TotalWaves);
                Debug.Log($"[HUD] Wired to WaveSpawner OK: TotalWaves={WaveSpawner.Instance.TotalWaves}");
            }
            else
            {
                Debug.LogError("[HUD] WaveSpawner.Instance == null !");
            }

            if (speedButton != null)
                speedButton.onClick.AddListener(() => GameManager.Instance?.ToggleFastForward());

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());

            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());

            EnsurePowerUpBarAndLobbyButtons();
        }

        private void ApplyHudTheme()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (goldText != null) StyleHudStat(goldText, RuntimeButtonArt.CoinIcon, font);
            if (livesText != null) StyleHudStat(livesText, RuntimeButtonArt.HeartIcon, font);
            if (waveText != null) StyleHudStat(waveText, RuntimeButtonArt.FlagIcon, font);

            Transform topBar = goldText != null ? goldText.transform.parent : null;
            if (topBar != null)
            {
                CompactHudLayout(topBar);
                var background = topBar.GetComponent<Image>();
                if (background != null)
                {
                    background.enabled = false;
                    background.raycastTarget = false;
                }
            }

            StyleHudButton(speedButton, font, new Color(1f, 0.9f, 0.73f, 1f));
            StyleHudButton(pauseButton, font, new Color(0.9f, 0.82f, 0.67f, 1f));
            StyleModalPanel(victoryPanel, font);
            StyleModalPanel(defeatPanel, font);
            StyleModalPanel(pausePanel, font);
        }

        private void CompactHudLayout(Transform topBar)
        {
            var topBarRect = topBar as RectTransform;
            if (topBarRect != null)
            {
                topBarRect.sizeDelta = new Vector2(topBarRect.sizeDelta.x, 54f);
                topBarRect.anchoredPosition = new Vector2(topBarRect.anchoredPosition.x, -32f);
            }

            SetHudItemRect(goldText != null ? goldText.rectTransform : null, false, 82f, 140f, 44f);
            SetHudItemRect(livesText != null ? livesText.rectTransform : null, false, 232f, 140f, 44f);
            SetHudItemRect(waveText != null ? waveText.rectTransform : null, false, 382f, 140f, 44f);
            SetHudItemRect(speedButton != null ? speedButton.GetComponent<RectTransform>() : null, true, -132f, 76f, 46f);
            SetHudItemRect(pauseButton != null ? pauseButton.GetComponent<RectTransform>() : null, true, -48f, 58f, 46f);
        }

        private static void SetHudItemRect(RectTransform rect, bool alignRight, float x, float width, float height)
        {
            if (rect == null) return;
            Vector2 anchor = new Vector2(alignRight ? 1f : 0f, 0.5f);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StyleModalPanel(GameObject panel, Font font)
        {
            if (panel == null) return;
            var overlay = panel.GetComponent<Image>();
            if (overlay != null)
            {
                overlay.color = new Color(0.035f, 0.025f, 0.018f, 0.76f);
                overlay.raycastTarget = true;
            }

            const string frameName = "FantasyModalFrame";
            Transform existingFrame = panel.transform.Find(frameName);
            if (existingFrame == null)
            {
                var frame = new GameObject(frameName, typeof(RectTransform), typeof(Image));
                frame.transform.SetParent(panel.transform, false);
                var frameRect = frame.GetComponent<RectTransform>();
                frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
                frameRect.pivot = new Vector2(0.5f, 0.5f);
                frameRect.anchoredPosition = Vector2.zero;
                frameRect.sizeDelta = new Vector2(760f, 520f);
                RuntimeButtonArt.ApplyPanel(frame.GetComponent<Image>(), Color.white);
                frame.transform.SetAsFirstSibling();
            }

            Text[] labels = panel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].font = font;
                labels[i].fontStyle = FontStyle.Bold;
                labels[i].color = new Color(1f, 0.94f, 0.8f, 1f);
                var outline = labels[i].GetComponent<Outline>();
                if (outline == null) outline = labels[i].gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.96f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            Button[] buttons = panel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                StyleHudButton(buttons[i], font, Color.white);
        }

        private static void StyleHudStat(Text label, Sprite iconSprite, Font font)
        {
            Transform parent = label.transform.parent;
            if (parent == null) return;

            var labelRect = label.rectTransform;
            string pillName = label.name + "Pill";
            Transform existing = parent.Find(pillName);
            Image background;
            if (existing == null)
            {
                var pillObject = new GameObject(pillName, typeof(RectTransform), typeof(Image));
                pillObject.transform.SetParent(parent, false);
                RectTransform pillRect = pillObject.GetComponent<RectTransform>();
                pillRect.anchorMin = labelRect.anchorMin;
                pillRect.anchorMax = labelRect.anchorMax;
                pillRect.anchoredPosition = labelRect.anchoredPosition;
                pillRect.sizeDelta = labelRect.sizeDelta;
                pillRect.pivot = labelRect.pivot;
                pillObject.transform.SetSiblingIndex(label.transform.GetSiblingIndex());

                background = pillObject.GetComponent<Image>();
                RuntimeButtonArt.Apply(background);
                background.raycastTarget = false;
                background.color = Color.white;
                AddHudDepth(pillObject, 1.5f);

                var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObject.transform.SetParent(pillObject.transform, false);
                var iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(10f, 0f);
                iconRect.sizeDelta = new Vector2(22f, 22f);
                var icon = iconObject.GetComponent<Image>();
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            else
            {
                background = existing.GetComponent<Image>();
                if (background != null) background.sprite = RuntimeButtonArt.CardSprite;
                var icon = existing.Find("Icon")?.GetComponent<Image>();
                if (icon != null) icon.sprite = iconSprite;
            }

            label.font = font;
            label.fontSize = 16;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.95f, 0.83f, 1f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            label.supportRichText = false;

            var outline = label.GetComponent<Outline>();
            if (outline == null) outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
        }

        private static void StyleHudButton(Button button, Font font, Color tint)
        {
            if (button == null) return;
            RuntimeButtonArt.Apply(button);
            Image image = button.GetComponent<Image>();
            if (image != null) image.color = tint;

            Text[] labels = button.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].font = font;
                labels[i].fontSize = 18;
                labels[i].fontStyle = FontStyle.Bold;
                labels[i].color = new Color(1f, 0.96f, 0.86f, 1f);
                var outline = labels[i].GetComponent<Outline>();
                if (outline == null) outline = labels[i].gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
                outline.effectDistance = new Vector2(1.4f, -1.4f);
            }
        }

        private static void AddHudDepth(GameObject target, float outlineSize)
        {
            var outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = new Color(0.22f, 0.12f, 0.055f, 0.9f);
            outline.effectDistance = new Vector2(outlineSize, -outlineSize);

            var shadow = target.GetComponent<Shadow>();
            if (shadow == null) shadow = target.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.04f, 0.025f, 0.015f, 0.52f);
            shadow.effectDistance = new Vector2(0f, -3f);
        }

        private void EnsurePowerUpBarAndLobbyButtons()
        {
            if (PowerUpManager.Instance == null && GameManager.Instance != null)
            {
                GameManager.Instance.gameObject.AddComponent<PowerUpManager>();
            }

            if (GetComponentInChildren<PowerUpBarUI>(true) == null)
            {
                var barGo = new GameObject("PowerUpBar", typeof(RectTransform));
                barGo.transform.SetParent(transform, false);
                barGo.AddComponent<PowerUpBarUI>();
            }

            AddLobbyButtonIfMissing(victoryPanel, new Vector2(0f, -150f));
            AddLobbyButtonIfMissing(defeatPanel, new Vector2(0f, -150f));
            AddLobbyButtonIfMissing(pausePanel, new Vector2(0f, -150f));
        }

        private void AddLobbyButtonIfMissing(GameObject panel, Vector2 anchoredPos)
        {
            if (panel == null) return;
            if (panel.transform.Find("LobbyReturnBtn") != null) return;

            var btnGo = new GameObject("LobbyReturnBtn", typeof(RectTransform));
            btnGo.transform.SetParent(panel.transform, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(220f, 52f);

            var img = btnGo.AddComponent<Image>();
            var btn = btnGo.AddComponent<Button>();
            RuntimeButtonArt.Apply(btn);
            img.color = Color.white;
            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                GameManager.Instance?.LoadWorldMap();
            });

            var txtGo = new GameObject("Label", typeof(RectTransform));
            txtGo.transform.SetParent(btnGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1f, 0.94f, 0.8f, 1f);
            txt.text = "Bản Đồ";
            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.96f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGoldChanged      -= UpdateGold;
                GameManager.Instance.OnLivesChanged     -= UpdateLives;
                GameManager.Instance.OnGameStateChanged  -= HandleGameState;
                GameManager.Instance.OnSpeedChanged     -= UpdateSpeedLabel;
            }
            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnWaveChanged            -= UpdateWave;
            }
        }

        // ── Update methods ────────────────────────────────────────────

        private void UpdateGold(int gold)
        {
            if (goldText != null)
                goldText.text = gold.ToString();
        }

        private void UpdateLives(int lives, int maxLives)
        {
            if (livesText != null)
                livesText.text = lives + "/" + maxLives;
        }

        private void UpdateWave(int current, int total)
        {
            if (waveText != null)
                waveText.text = current + "/" + total;
        }

        private void UpdateSpeedLabel(bool fast)
        {
            if (speedButtonText != null)
                speedButtonText.text = fast ? "2x" : "1x";
        }

        private void HandleGameState(GameState state)
        {
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(state == GameState.Victory);
                if (state == GameState.Victory && GameManager.Instance != null)
                {
                    if (nextLevelButton != null)
                        nextLevelButton.gameObject.SetActive(GameManager.Instance.HasNextLevel);
                    ShowVictoryCoins(GameManager.Instance.LastEarnedCoins);
                }
            }
            if (defeatPanel  != null) defeatPanel.SetActive(state  == GameState.Defeat);
            if (pausePanel   != null) pausePanel.SetActive(state   == GameState.Paused);
        }

        private void ShowVictoryCoins(int coins)
        {
            if (victoryPanel == null || coins <= 0) return;
            var existing = victoryPanel.transform.Find("VictoryCoinsText");
            Text txt;
            if (existing == null)
            {
                var go = new GameObject("VictoryCoinsText", typeof(RectTransform));
                go.transform.SetParent(victoryPanel.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 30f);
                rt.sizeDelta = new Vector2(360f, 44f);
                txt = go.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (txt.font == null) txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 26;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(1f, 0.86f, 0.22f, 1f);
            }
            else
            {
                txt = existing.GetComponent<Text>();
            }
            if (txt != null) txt.text = $"+{coins} Xu thưởng!";
        }

        public void OnNextLevelClicked()
        {
            GameManager.Instance?.LoadNextLevel();
        }

        public void OnRestartClicked()
        {
            GameManager.Instance?.RestartLevel();
        }
    }
}
