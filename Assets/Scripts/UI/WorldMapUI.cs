using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace CatDogTD
{
    /// <summary>
    /// Interactive 40-stage World Map transitioning from a bright Sunny CatDog Kingdom (left)
    /// to the dark, eerie Rat Demon Citadel (right). Tapping any node launches that level immediately.
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        private const float MapWidth = 3100f;
        private const float MapHeight = 1744f;

        private Font uiFont;
        private ScrollRect scrollRect;
        private Text coinsText;
        private GameObject shopPanel;
        private Text[] shopOwnedLabels;
        private Button[] shopBuyButtons;
        private static readonly PowerUpType[] ShopItems =
            { PowerUpType.Earthquake, PowerUpType.Meteor, PowerUpType.HeroGuard };
        private static Sprite cachedGradientMap;
        private static Sprite cachedCircleSprite;
        private static Sprite cachedShieldSprite;
        private static Sprite cachedRingSprite;
        private static Sprite cachedGlowSprite;
        private static Sprite cachedDiamondSprite;
        private static Sprite cachedVignetteSprite;
        private static Sprite cachedRatHeadSprite;

        private Canvas canvas;
        private bool editMode;
        private Button editToggleBtn;
        private readonly System.Collections.Generic.List<GameObject> nodeObjects = new System.Collections.Generic.List<GameObject>();

        private void Awake()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            BuildWorldMapCanvas();
        }

        private void OnEnable()
        {
            PlayerProgress.OnProgressChanged += RefreshProgress;
        }

        private void OnDisable()
        {
            PlayerProgress.OnProgressChanged -= RefreshProgress;
        }

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            if (scrollRect != null)
            {
                scrollRect.horizontalNormalizedPosition = 0f;
                scrollRect.verticalNormalizedPosition = 0.5f;
            }
            RefreshProgress();
        }

        private void BuildWorldMapCanvas()
        {
            canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            // 1. ScrollRect Viewport
            var scrollGo = CreateRect("MapScroll", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = true;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.12f;

            var vpGo = CreateRect("Viewport", scrollGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            vpGo.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.08f, 1f);
            vpGo.AddComponent<RectMask2D>();
            scrollRect.viewport = vpGo.GetComponent<RectTransform>();

            // 2. Scrollable 4800x1080 Map Content
            var contentGo = CreateRect("MapContent", vpGo.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(MapWidth * 0.5f, 0f), new Vector2(MapWidth, MapHeight));
            var contentRt = contentGo.GetComponent<RectTransform>();
            scrollRect.content = contentRt;

            // Rasterize the original continuous SVG artwork for reliable Unity/mobile rendering.
            Texture2D campaignArtwork = Resources.Load<Texture2D>("WorldMap/CampaignWorldMap");
            if (campaignArtwork != null)
            {
                var bgImg = contentGo.AddComponent<RawImage>();
                bgImg.texture = campaignArtwork;
                bgImg.raycastTarget = false;
            }
            else
            {
                Debug.LogError("CampaignWorldMap.png is missing from Resources/WorldMap.");
                var bgImg = contentGo.AddComponent<Image>();
                bgImg.sprite = GetOrCreateGradientMapSprite();
                bgImg.preserveAspect = false;
                bgImg.raycastTarget = false;
            }

            // Ambient life per region, created before nodes so it always renders behind them.
            BuildAmbientEffects(contentGo.transform);

            // 3. Trace a single organic journey through the four campaign regions.
            // Kept clear of the two citadels at the far west/east so gates never cover them.
            Vector2[] routeShape =
            {
                new Vector2(323f, 194f), new Vector2(613f, 245f), new Vector2(937f, 77f),
                new Vector2(1260f, -129f), new Vector2(1583f, -245f), new Vector2(1906f, -129f),
                new Vector2(2229f, 77f), new Vector2(2551f, 245f), new Vector2(2777f, 194f)
            };
            Vector2[] nodePositions = new Vector2[CampaignConfig.TotalLevels];
            for (int i = 0; i < CampaignConfig.TotalLevels; i++)
            {
                float t = i / (float)(CampaignConfig.TotalLevels - 1);
                nodePositions[i] = SampleCatmullRom(routeShape, t);
            }

            CreateRegionCaption(contentGo.transform, "SUNLIT CATDOG KINGDOM", new Vector2(433f, 558f), new Color(1f, 0.84f, 0.42f, 1f));
            CreateRegionCaption(contentGo.transform, "CURSED MISTFEN SWAMP", new Vector2(1072f, -558f), new Color(0.36f, 0.9f, 0.72f, 1f));
            CreateRegionCaption(contentGo.transform, "MOONLIT HAUNTED CRYPT", new Vector2(1880f, 574f), new Color(0.72f, 0.52f, 1f, 1f));
            CreateRegionCaption(contentGo.transform, "RAT DEMON CITADEL", new Vector2(2590f, -496f), new Color(1f, 0.36f, 0.42f, 1f));

            // Draw a trail of glowing embers between consecutive nodes.
            for (int i = 0; i < CampaignConfig.TotalLevels - 1; i++)
            {
                Vector2 a = nodePositions[i];
                Vector2 b = nodePositions[i + 1];
                Color ember = CampaignConfig.GetRegionColor(CampaignConfig.GetLevelInfo(i + 1).region);
                ember = Color.Lerp(ember, new Color(1f, 0.85f, 0.5f, 1f), 0.35f);
                const int dots = 7;
                for (int d = 1; d < dots; d++)
                {
                    Vector2 p = Vector2.Lerp(a, b, d / (float)dots);
                    var glowGo = CreateRect("EmberGlow", contentGo.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), p, new Vector2(44f, 44f));
                    var glowImg = glowGo.AddComponent<Image>();
                    glowImg.sprite = GetGlowSprite();
                    glowImg.color = new Color(ember.r, ember.g, ember.b, 0.62f);
                    glowImg.raycastTarget = false;

                    var dotGo = CreateRect("PathStone", contentGo.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), p, new Vector2(15f, 15f));
                    var dotImg = dotGo.AddComponent<Image>();
                    dotImg.sprite = GetDiamondSprite();
                    dotImg.color = Color.Lerp(ember, Color.white, 0.55f);
                    dotImg.raycastTarget = false;
                }
            }

            // Create 40 Clickable Level Nodes
            for (int i = 0; i < CampaignConfig.TotalLevels; i++)
            {
                int levelNum = i + 1;
                CreateLevelNode(contentGo.transform, levelNum, nodePositions[i]);
            }

            // Compact floating controls leave the panorama and all 40 stages unobstructed.
            var safeGo = CreateRect("SafeOverlay", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeGo.AddComponent<SafeAreaFitter>();

            // Cinematic dark-fantasy vignette framing the whole viewport.
            var vignetteGo = CreateRect("Vignette", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vignetteImg = vignetteGo.AddComponent<Image>();
            vignetteImg.sprite = GetVignetteSprite();
            vignetteImg.type = Image.Type.Simple;
            vignetteImg.raycastTarget = false;

            var topBar = CreateRect("TopBar", safeGo.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -48f), new Vector2(-28f, 72f));
            RuntimeButtonArt.ApplyPanel(topBar.AddComponent<Image>(), Color.white);

            var backBtn = CreateButton("BackLobby", topBar.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(112f, 48f),
                new Color(0.06f, 0.05f, 0.08f, 0.92f), "← SẢNH", 16);
            backBtn.onClick.AddListener(() => { SoundManager.Instance?.PlayClick(); LoadingScreen.LoadScene("Lobby"); });

            editToggleBtn = CreateButton("EditNodes", topBar.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(180f, 0f), new Vector2(150f, 48f),
                new Color(0.1f, 0.08f, 0.06f, 0.92f), "CHỈNH NÚT", 15);
            editToggleBtn.onClick.AddListener(() => { SoundManager.Instance?.PlayClick(); SetEditMode(!editMode); });

            var coinPanel = CreateRect("CoinsBadge", topBar.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-98f, 0f), new Vector2(196f, 56f));
            var coinBg = coinPanel.AddComponent<Image>();
            RuntimeButtonArt.ApplyPanel(coinBg, Color.white);
            var coinIcon = CreateRect("CoinIcon", coinPanel.transform, new Vector2(0.19f, 0.5f), new Vector2(0.19f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            var coinImage = coinIcon.AddComponent<Image>();
            coinImage.sprite = RuntimeButtonArt.CoinIcon;
            coinImage.preserveAspect = true;
            coinImage.raycastTarget = false;
            coinsText = CreateLabel("CoinsText", coinPanel.transform, PlayerProgress.Coins.ToString("N0") + " XU", 18, new Color(1f, 0.9f, 0.62f, 1f));
            coinsText.rectTransform.anchorMin = new Vector2(0.34f, 0f);
            coinsText.rectTransform.anchorMax = Vector2.one;
            coinsText.rectTransform.offsetMin = Vector2.zero;
            coinsText.rectTransform.offsetMax = Vector2.zero;

            var shopButton = CreateButton("OpenShop", safeGo.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-105f, 76f), new Vector2(176f, 58f),
                new Color(0.1f, 0.08f, 0.06f, 0.96f), "✦  CỬA HÀNG", 19);
            shopButton.onClick.AddListener(OpenShop);
            BuildShopPanel(safeGo.transform);

        }

        private void BuildAmbientEffects(Transform parent)
        {
            SpawnCatClouds(parent);
            SpawnFallingLeaves(parent);
            SpawnLavaEmbers(parent);
            SpawnWindStreaks(parent);
            SpawnMidMist(parent);
            SpawnSnow(parent);
            SpawnFlowingWater(parent);
            SpawnSwayingTrees(parent);
        }

        // Sunlit cat kingdom (left): slow drifting cloud banks.
        private void SpawnCatClouds(Transform parent)
        {
            for (int i = 0; i < 8; i++)
            {
                float y = 280f + (i % 4) * 78f + Random.Range(-20f, 20f);
                float w = Random.Range(240f, 380f);
                var cloud = CreateRect("CatCloud" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(-150f, 950f), y), new Vector2(w, w * 0.42f));
                var img = cloud.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(1f, 1f, 1f, Random.Range(0.22f, 0.36f));
                img.raycastTarget = false;
                StartCoroutine(DriftCloud(cloud.GetComponent<RectTransform>(), Random.Range(10f, 22f), y, Random.value * 6f));
            }
        }

        // Sunlit cat kingdom (left): a few leaves carried gently on the wind, each with its own gust.
        private void SpawnFallingLeaves(Transform parent)
        {
            for (int i = 0; i < 10; i++)
            {
                var leaf = CreateRect("FallingLeaf" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(40f, 940f), Random.Range(-680f, 700f)), Vector2.one * Random.Range(14f, 22f));
                var img = leaf.AddComponent<Image>();
                img.sprite = GetCircleSprite();
                Color leafColor = Random.value < 0.5f
                    ? new Color(0.55f, 0.9f, 0.35f, 1f)
                    : new Color(1f, 0.58f, 0.76f, 1f);
                img.color = leafColor;
                img.raycastTarget = false;

                // A little wind gust that travels with this leaf (not a child, so it never spins).
                var windGo = CreateRect("LeafWind" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    leaf.GetComponent<RectTransform>().anchoredPosition, new Vector2(Random.Range(50f, 90f), Random.Range(6f, 10f)));
                var windImg = windGo.AddComponent<Image>();
                windImg.sprite = GetGlowSprite();
                windImg.color = new Color(0.85f, 0.92f, 1f, Random.Range(0.12f, 0.22f));
                windImg.raycastTarget = false;

                // Wind blows leftward; leaves drift slowly and sway gently.
                StartCoroutine(FallLeaf(leaf.GetComponent<RectTransform>(), img, windGo.GetComponent<RectTransform>(), windImg,
                    Random.Range(30f, 55f), Random.Range(10f, 22f), Random.Range(30f, 70f) * (Random.value < 0.5f ? -1f : 1f),
                    Random.Range(-40f, -20f), Random.value * 6f));
            }
        }

        // Rat demon citadel (right): embers and lava sparks rising from the ground.
        private void SpawnLavaEmbers(Transform parent)
        {
            for (int i = 0; i < 30; i++)
            {
                var ember = CreateRect("LavaEmber" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(2160f, 3060f), Random.Range(-680f, 700f)), Vector2.one * Random.Range(14f, 30f));
                var img = ember.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(1f, Random.Range(0.35f, 0.55f), 0.08f, Random.Range(0.7f, 1f));
                img.raycastTarget = false;
                StartCoroutine(RiseEmber(ember.GetComponent<RectTransform>(), img,
                    Random.Range(40f, 90f), Random.value * 6f, Random.Range(0.6f, 1.6f)));
            }
        }

        // Rat demon citadel (right): pale wind streaks sweeping across the dead land.
        private void SpawnWindStreaks(Transform parent)
        {
            for (int i = 0; i < 12; i++)
            {
                float y = Random.Range(-620f, 640f);
                var streak = CreateRect("WindStreak" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(2120f, 3100f), y), new Vector2(Random.Range(120f, 230f), Random.Range(8f, 14f)));
                var img = streak.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(0.8f, 0.85f, 1f, Random.Range(0.16f, 0.3f));
                img.raycastTarget = false;
                StartCoroutine(WindStreak(streak.GetComponent<RectTransform>(), Random.Range(240f, 400f), y));
            }
        }

        // Transition band at the centre (x ~1550) where the bright kingdom melts into the dark citadel:
        // a swirling wall of mist that blends warm gold on the left into cold violet on the right.
        private void SpawnMidMist(Transform parent)
        {
            for (int i = 0; i < 16; i++)
            {
                float x = 1550f + Random.Range(-160f, 160f);
                float y = Random.Range(-720f, 720f);
                float size = Random.Range(220f, 380f);
                var mist = CreateRect("MidMist" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(x, y), new Vector2(size, size * 0.7f));
                var img = mist.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                bool warm = x < 1550f;
                img.color = warm
                    ? new Color(1f, 0.82f, 0.48f, Random.Range(0.14f, 0.24f))
                    : new Color(0.55f, 0.4f, 0.85f, Random.Range(0.14f, 0.26f));
                img.raycastTarget = false;
                StartCoroutine(DriftMist(mist.GetComponent<RectTransform>(), img, Random.Range(40f, 80f), Random.value * 6f, warm));
            }
        }

        // Centre (x ~1550): icy snow drifting down through the transition band.
        private void SpawnSnow(Transform parent)
        {
            for (int i = 0; i < 26; i++)
            {
                float size = Random.Range(6f, 14f);
                var flake = CreateRect("Snowflake" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(1360f, 1740f), Random.Range(-720f, 760f)), Vector2.one * size);
                var img = flake.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(0.88f, 0.95f, 1f, Random.Range(0.7f, 1f));
                img.raycastTarget = false;
                StartCoroutine(SnowFall(flake.GetComponent<RectTransform>(), img,
                    Random.Range(26f, 58f), Random.Range(16f, 40f), Random.value * 6f, Random.Range(0.6f, 1.6f), size));
            }
        }

        // Flowing water: vertical waterfall streaks down the cat kingdom cliffs (left)
        // plus horizontal current highlights drifting along the swamp river (lower centre).
        private void SpawnFlowingWater(Transform parent)
        {
            // Waterfalls: thin bright streaks that plunge downward and wrap to the top.
            for (int i = 0; i < 14; i++)
            {
                float x = Random.Range(150f, 980f);
                float topY = Random.Range(360f, 720f);
                var fall = CreateRect("WaterfallStreak" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(x, Random.Range(-200f, topY)), new Vector2(Random.Range(8f, 16f), Random.Range(90f, 180f)));
                var img = fall.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(0.72f, 0.92f, 1f, Random.Range(0.22f, 0.4f));
                img.raycastTarget = false;
                StartCoroutine(WaterfallFall(fall.GetComponent<RectTransform>(), img,
                    Random.Range(180f, 320f), topY, Random.value * 6f));
            }

            // River current: horizontal glints sliding along the water surface.
            for (int i = 0; i < 16; i++)
            {
                float y = Random.Range(-720f, -360f);
                var glint = CreateRect("RiverGlint" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(Random.Range(700f, 1900f), y), new Vector2(Random.Range(70f, 150f), Random.Range(6f, 12f)));
                var img = glint.AddComponent<Image>();
                img.sprite = GetGlowSprite();
                img.color = new Color(0.6f, 0.9f, 1f, Random.Range(0.16f, 0.3f));
                img.raycastTarget = false;
                StartCoroutine(RiverFlow(glint.GetComponent<RectTransform>(), img,
                    Random.Range(40f, 90f) * (Random.value < 0.5f ? -1f : 1f), y, Random.value * 6f));
            }
        }

        // A few soft foreground trees whose canopies sway gently in the breeze (pivot at the base).
        private void SpawnSwayingTrees(Transform parent)
        {
            Vector2[] spots =
            {
                new Vector2(180f, -560f), new Vector2(360f, -630f), new Vector2(560f, -560f),
                new Vector2(770f, -640f), new Vector2(980f, -580f),
                new Vector2(1180f, -620f), new Vector2(1360f, -560f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var root = CreateRect("SwayTree" + i, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), spots[i], new Vector2(130f, 190f));
                var rt = root.GetComponent<RectTransform>();
                rt.pivot = new Vector2(0.5f, 0f);

                bool swamp = spots[i].x > 900f;
                Color bark = new Color(0.28f, 0.18f, 0.09f, 0.92f);
                Color leaf = swamp ? new Color(0.22f, 0.55f, 0.5f, 0.9f) : new Color(0.34f, 0.6f, 0.28f, 0.92f);

                var trunk = CreateRect("Trunk", root.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(12f, 80f));
                var trunkImg = trunk.AddComponent<Image>();
                trunkImg.sprite = GetCircleSprite();
                trunkImg.color = bark;
                trunkImg.raycastTarget = false;

                AddFoliage(root.transform, new Vector2(0f, 150f), 96f, leaf);
                AddFoliage(root.transform, new Vector2(-38f, 118f), 70f, leaf);
                AddFoliage(root.transform, new Vector2(38f, 122f), 74f, leaf);

                StartCoroutine(SwayTree(rt, Random.Range(1.6f, 2.8f), Random.Range(0.5f, 0.9f), Random.value * 6f));
            }
        }

        private void AddFoliage(Transform parent, Vector2 pos, float size, Color color)
        {
            var go = CreateRect("Foliage", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, Vector2.one * size);
            var img = go.AddComponent<Image>();
            img.sprite = GetGlowSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        private IEnumerator SwayTree(RectTransform rt, float amplitude, float speed, float phase)
        {
            while (true)
            {
                float angle = Mathf.Sin(Time.time * speed + phase) * amplitude;
                rt.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
        }

        private IEnumerator WaterfallFall(RectTransform rt, Image img, float speed, float topY, float phase)
        {
            float baseX = rt.anchoredPosition.x;
            Color c = img.color;
            while (true)
            {
                rt.anchoredPosition += new Vector2(0f, -speed * Time.deltaTime);
                float sway = baseX + Mathf.Sin(Time.time * 2f + phase) * 3f;
                rt.anchoredPosition = new Vector2(sway, rt.anchoredPosition.y);
                float a = c.a * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 3f + phase)));
                img.color = new Color(c.r, c.g, c.b, a);
                if (rt.anchoredPosition.y < -260f)
                    rt.anchoredPosition = new Vector2(baseX, topY);
                yield return null;
            }
        }

        private IEnumerator RiverFlow(RectTransform rt, Image img, float speed, float baseY, float phase)
        {
            Color c = img.color;
            while (true)
            {
                rt.anchoredPosition += new Vector2(speed * Time.deltaTime, 0f);
                float x = rt.anchoredPosition.x;
                if (speed > 0f && x > 1950f) x = 680f;
                else if (speed < 0f && x < 680f) x = 1950f;
                rt.anchoredPosition = new Vector2(x, baseY + Mathf.Sin(Time.time * 1.5f + phase) * 5f);
                float a = c.a * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 2f + phase)));
                img.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }
        }

        private IEnumerator DriftCloud(RectTransform rt, float speed, float baseY, float phase)
        {
            while (true)
            {
                rt.anchoredPosition += Vector2.right * speed * Time.deltaTime;
                if (rt.anchoredPosition.x > 1100f) rt.anchoredPosition = new Vector2(-200f, rt.anchoredPosition.y);
                float y = baseY + Mathf.Sin(Time.time * 0.5f + phase) * 8f;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
                yield return null;
            }
        }

        private IEnumerator FallLeaf(RectTransform rt, Image img, RectTransform windRt, Image windImg, float fall, float drift, float spin, float wind, float phase)
        {
            float baseX = rt.anchoredPosition.x;
            Color wc = windImg.color;
            while (true)
            {
                baseX += wind * Time.deltaTime;
                if (baseX < 20f) baseX = 960f;
                else if (baseX > 960f) baseX = 20f;

                rt.anchoredPosition += new Vector2(0f, -fall * Time.deltaTime);
                float sway = baseX + Mathf.Sin(Time.time * 0.6f + phase) * drift;
                rt.anchoredPosition = new Vector2(sway, rt.anchoredPosition.y);
                rt.Rotate(0f, 0f, spin * 0.5f * Time.deltaTime);

                // Gust trails just behind (to the right of) the leaf and bobs gently.
                windRt.anchoredPosition = new Vector2(
                    rt.anchoredPosition.x + 34f + Mathf.Sin(Time.time * 1.1f + phase) * 6f,
                    rt.anchoredPosition.y + Mathf.Cos(Time.time * 0.9f + phase) * 5f);
                windImg.color = new Color(wc.r, wc.g, wc.b, wc.a * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 1.3f + phase))));

                if (rt.anchoredPosition.y < -700f)
                {
                    baseX = Random.Range(40f, 940f);
                    rt.anchoredPosition = new Vector2(baseX, Random.Range(700f, 820f));
                }
                yield return null;
            }
        }

        private IEnumerator RiseEmber(RectTransform rt, Image img, float rise, float phase, float flicker)
        {
            float baseX = rt.anchoredPosition.x;
            Color c = img.color;
            while (true)
            {
                rt.anchoredPosition += new Vector2(Mathf.Sin(Time.time * 2f + phase) * 12f * Time.deltaTime, rise * Time.deltaTime);
                float a = c.a * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * flicker * 3f + phase)));
                img.color = new Color(c.r, c.g, c.b, a);
                if (rt.anchoredPosition.y > 720f)
                {
                    baseX = Random.Range(2160f, 3060f);
                    rt.anchoredPosition = new Vector2(baseX, Random.Range(-760f, -640f));
                }
                yield return null;
            }
        }

        private IEnumerator WindStreak(RectTransform rt, float speed, float baseY)
        {
            while (true)
            {
                rt.anchoredPosition += Vector2.left * speed * Time.deltaTime;
                if (rt.anchoredPosition.x < 2080f) rt.anchoredPosition = new Vector2(3140f, rt.anchoredPosition.y);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY + Mathf.Sin(Time.time * 3f + baseY) * 4f);
                yield return null;
            }
        }

        private IEnumerator SnowFall(RectTransform rt, Image img, float fall, float drift, float phase, float twinkle, float size)
        {
            float baseX = rt.anchoredPosition.x;
            Color c = img.color;
            while (true)
            {
                rt.anchoredPosition += new Vector2(0f, -fall * Time.deltaTime);
                float sway = baseX + Mathf.Sin(Time.time * 0.8f + phase) * drift;
                rt.anchoredPosition = new Vector2(sway, rt.anchoredPosition.y);
                rt.Rotate(0f, 0f, 30f * Time.deltaTime);
                float a = c.a * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * twinkle + phase)));
                img.color = new Color(c.r, c.g, c.b, a);
                if (rt.anchoredPosition.y < -760f)
                {
                    baseX = Random.Range(1360f, 1740f);
                    rt.anchoredPosition = new Vector2(baseX, Random.Range(760f, 880f));
                }
                yield return null;
            }
        }

        private IEnumerator DriftMist(RectTransform rt, Image img, float rise, float phase, bool warm)
        {
            float baseX = rt.anchoredPosition.x;
            Color c = img.color;
            while (true)
            {
                rt.anchoredPosition += new Vector2(Mathf.Sin(Time.time * 0.6f + phase) * 10f * Time.deltaTime, rise * Time.deltaTime);
                float sway = baseX + Mathf.Sin(Time.time * 0.5f + phase) * 30f;
                rt.anchoredPosition = new Vector2(sway, rt.anchoredPosition.y);
                float a = c.a * (0.7f + 0.3f * Mathf.Sin(Time.time * 0.8f + phase));
                img.color = new Color(c.r, c.g, c.b, a);
                if (rt.anchoredPosition.y > 760f)
                {
                    baseX = 1550f + Random.Range(-160f, 160f);
                    rt.anchoredPosition = new Vector2(baseX, Random.Range(-820f, -700f));
                }
                yield return null;
            }
        }

        private void CreateLevelNode(Transform parent, int levelNum, Vector2 pos)
        {
            var info = CampaignConfig.GetLevelInfo(levelNum);
            bool cleared = CampaignConfig.IsLevelCleared(levelNum);

            // Restore a player-saved position (edit mode) if present.
            string saveKey = "CatDogTD_NodePos_" + levelNum;
            if (PlayerPrefs.HasKey(saveKey))
            {
                var sp = PlayerPrefs.GetString(saveKey).Split(',');
                float sx, sy;
                if (sp.Length == 2 && float.TryParse(sp[0], out sx) && float.TryParse(sp[1], out sy))
                    pos = new Vector2(sx, sy);
            }

            bool finalStage = levelNum == CampaignConfig.TotalLevels;
            float size = finalStage ? 99f : info.isBossStage ? 76f : 58f;
            Color regionColor = CampaignConfig.GetRegionColor(info.region);

            // Palette per state: gold = cleared, blood = boss, void-violet = final rat king.
            Color coreColor = cleared ? new Color(1f, 0.82f, 0.32f, 1f)
                : finalStage ? new Color(0.62f, 0.1f, 0.22f, 1f)
                : info.isBossStage ? new Color(0.82f, 0.16f, 0.2f, 1f)
                : Color.Lerp(regionColor, Color.white, 0.12f);
            Color ringColor = cleared ? new Color(1f, 0.9f, 0.55f, 1f)
                : finalStage ? new Color(0.95f, 0.45f, 0.2f, 1f)
                : info.isBossStage ? new Color(1f, 0.72f, 0.3f, 1f)
                : new Color(0.82f, 0.74f, 0.55f, 1f);

            bool isBossNode = info.isBossStage || finalStage;

            // 1. Outer aura glow (fiery for boss, region-tinted otherwise).
            var auraGo = CreateRect($"Aura_{levelNum}", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, new Vector2(size * (isBossNode ? 2.6f : 2.05f), size * (isBossNode ? 2.6f : 2.05f)));
            var aura = auraGo.AddComponent<Image>();
            aura.sprite = GetGlowSprite();
            aura.color = isBossNode
                ? new Color(1f, 0.42f, 0.08f, finalStage ? 0.6f : 0.5f)
                : new Color(coreColor.r, coreColor.g, coreColor.b, 0.26f);
            aura.raycastTarget = false;
            StartCoroutine(PulseAura(aura, aura.color, isBossNode ? 1.7f : 1.1f, levelNum * 0.37f));

            // 2. Dark iron base disc so the gem reads against bright terrain.
            var baseGo = CreateRect($"MapNodeBase_{levelNum}", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos + new Vector2(0f, -7f), new Vector2(size + 16f, size + 16f));
            var baseImg = baseGo.AddComponent<Image>();
            baseImg.sprite = GetCircleSprite();
            baseImg.color = new Color(0.05f, 0.045f, 0.07f, 0.96f);
            baseImg.raycastTarget = false;

            var nodeGo = CreateRect($"MapNode_{levelNum}", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, new Vector2(size, size));

            // 3. Boss node = fiery rat-head background; normal node = ring + gem.
            if (isBossNode)
            {
                CreateRatHeadNode(nodeGo.transform, size, finalStage);
            }
            else
            {
                var ring = CreateRect("Ring", nodeGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
                var ringImg = ring.AddComponent<Image>();
                ringImg.sprite = GetRingSprite();
                ringImg.color = ringColor;
                ringImg.raycastTarget = false;

                var gem = CreateRect("Gem", nodeGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.74f, size * 0.74f));
                var gemImg = gem.AddComponent<Image>();
                gemImg.sprite = GetDiamondSprite();
                gemImg.color = coreColor;
                gemImg.raycastTarget = false;
                var gemGlow = CreateRect("GemGlow", gem.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.1f, size * 1.1f));
                var gemGlowImg = gemGlow.AddComponent<Image>();
                gemGlowImg.sprite = GetGlowSprite();
                gemGlowImg.color = new Color(coreColor.r, coreColor.g, coreColor.b, 0.55f);
                gemGlowImg.raycastTarget = false;
            }

            var btn = nodeGo.AddComponent<Button>();
            var hit = nodeGo.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            btn.targetGraphic = hit;
            int capturedLevel = levelNum;
            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                CampaignConfig.StartCampaignLevel(capturedLevel);
            });

            string textStr = levelNum.ToString();
            var lbl = CreateLabel("Num", nodeGo.transform, textStr, levelNum == CampaignConfig.TotalLevels ? 20 : info.isBossStage ? 19 : 25, Color.white);
            lbl.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.01f, 0.03f, 0.95f);
            lbl.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);

            if (cleared)
            {
                var starGo = CreateRect("Star", nodeGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(44f, 34f));
                var starGlow = starGo.AddComponent<Image>();
                starGlow.sprite = GetGlowSprite();
                starGlow.color = new Color(1f, 0.9f, 0.3f, 0.7f);
                starGlow.raycastTarget = false;
                CreateLabel("S", starGo.transform, "★", 30, new Color(1f, 0.94f, 0.2f, 1f));
            }

            nodeObjects.Add(nodeGo);
        }

        private IEnumerator PulseAura(Image aura, Color baseColor, float speed, float phase)
        {
            while (true)
            {
                float k = 0.72f + 0.28f * Mathf.Sin(Time.time * speed + phase);
                aura.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);
                yield return null;
            }
        }

        private static Vector2 SampleCatmullRom(Vector2[] points, float t)
        {
            float scaled = Mathf.Clamp01(t) * (points.Length - 1);
            int segment = Mathf.Min(Mathf.FloorToInt(scaled), points.Length - 2);
            float u = scaled - segment;
            Vector2 p0 = points[Mathf.Max(0, segment - 1)];
            Vector2 p1 = points[segment];
            Vector2 p2 = points[segment + 1];
            Vector2 p3 = points[Mathf.Min(points.Length - 1, segment + 2)];
            float u2 = u * u;
            float u3 = u2 * u;
            return 0.5f * ((2f * p1) + (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        private void CreateRegionCaption(Transform parent, string title, Vector2 position, Color accent)
        {
            var tag = CreateRect("Region_" + title.Replace(' ', '_'), parent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), position, new Vector2(820f, 130f));

            // Soft accent halo behind the text for readability on any terrain (no box/plaque).
            var halo = CreateRect("Halo", tag.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(580f, 130f));
            var haloImg = halo.AddComponent<Image>();
            haloImg.sprite = GetGlowSprite();
            haloImg.color = new Color(accent.r, accent.g, accent.b, 0.3f);
            haloImg.raycastTarget = false;

            // Floating fantasy title: bright gradient text, dark outline + coloured glow.
            var label = CreateLabel("Name", tag.transform, title, 40, Color.Lerp(accent, Color.white, 0.6f));
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.02f, 0.05f, 0.98f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(accent.r, accent.g, accent.b, 0.95f);
            shadow.effectDistance = new Vector2(0f, -7f);

            // Ornamental divider: a thin glowing rule with a centre gem and two flanking gems.
            var rule = CreateRect("Rule", tag.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(380f, 8f));
            var ruleImg = rule.AddComponent<Image>();
            ruleImg.sprite = GetGlowSprite();
            ruleImg.color = new Color(accent.r, accent.g, accent.b, 0.9f);
            ruleImg.raycastTarget = false;

            AddCaptionGem(tag.transform, new Vector2(0f, 24f), 26f, accent);
            AddCaptionGem(tag.transform, new Vector2(-200f, 24f), 14f, accent);
            AddCaptionGem(tag.transform, new Vector2(200f, 24f), 14f, accent);

            StartCoroutine(PulseCaption(haloImg, accent, 0.22f, 0.4f, position.x * 0.01f));
        }

        private void AddCaptionGem(Transform parent, Vector2 pos, float size, Color accent)
        {
            var gem = CreateRect("Flourish", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, new Vector2(size, size));
            var img = gem.AddComponent<Image>();
            img.sprite = GetDiamondSprite();
            img.color = Color.Lerp(accent, Color.white, 0.25f);
            img.raycastTarget = false;

            var glow = CreateRect("GemGlow", gem.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 2.2f, size * 2.2f));
            var glowImg = glow.AddComponent<Image>();
            glowImg.sprite = GetGlowSprite();
            glowImg.color = new Color(accent.r, accent.g, accent.b, 0.6f);
            glowImg.raycastTarget = false;
        }

        private IEnumerator PulseCaption(Image halo, Color accent, float min, float max, float phase)
        {
            while (true)
            {
                float a = Mathf.Lerp(min, max, (Mathf.Sin(Time.time * 0.9f + phase) + 1f) * 0.5f);
                halo.color = new Color(accent.r, accent.g, accent.b, a);
                yield return null;
            }
        }

        private void BuildShopPanel(Transform parent)
        {
            var overlay = CreateRect("ShopOverlay", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = overlay.AddComponent<Image>();
            dim.color = new Color(0.015f, 0.025f, 0.04f, 0.78f);
            dim.raycastTarget = true;

            bool landscape = Screen.width >= Screen.height;
            Vector2 panelSize = landscape ? new Vector2(1440f, 820f) : new Vector2(900f, 1500f);
            shopPanel = CreateRect("ShopPanel", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);
            RuntimeButtonArt.ApplyPanel(shopPanel.AddComponent<Image>(), Color.white);

            CreateLabel("ShopTitle", shopPanel.transform, "KHO BÁU CHIẾN THUẬT", 42, new Color(1f, 0.86f, 0.48f, 1f))
                .rectTransform.anchoredPosition = new Vector2(0f, 342f);
            var subtitle = CreateLabel("ShopSubtitle", shopPanel.transform, "Chọn trợ giúp cho trận chiến kế tiếp", 20, new Color(1f, 0.91f, 0.73f, 1f));
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, 296f);

            var closeButton = CreateButton("CloseShop", shopPanel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(54f, 54f),
                new Color(0.22f, 0.12f, 0.15f, 1f), "×", 32);
            closeButton.onClick.AddListener(CloseShop);

            shopOwnedLabels = new Text[ShopItems.Length];
            shopBuyButtons = new Button[ShopItems.Length];
            for (int i = 0; i < ShopItems.Length; i++)
                BuildShopCard(shopPanel.transform, i, ShopItems[i]);

            shopPanel.transform.parent.gameObject.SetActive(false);
        }

        private void BuildShopCard(Transform parent, int index, PowerUpType type)
        {
            bool landscape = Screen.width >= Screen.height;
            float x = landscape ? (index - 1) * 455f : 0f;
            float y = landscape ? -46f : 350f - index * 350f;
            Vector2 cardSize = landscape ? new Vector2(410f, 540f) : new Vector2(760f, 330f);
            var card = CreateRect($"ShopCard_{type}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), cardSize);
            RuntimeButtonArt.ApplyPanel(card.AddComponent<Image>(), Color.white);

            var ribbon = CreateRect("Category", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -29f), new Vector2(260f, 34f));
            RuntimeButtonArt.ApplyPanel(ribbon.AddComponent<Image>(), new Color(0.82f, 0.68f, 0.48f, 1f));
            string category = type == PowerUpType.Earthquake ? "KHỐNG CHẾ" : type == PowerUpType.Meteor ? "SÁT THƯƠNG DIỆN RỘNG" : "PHÒNG THỦ CƠ ĐỘNG";
            CreateLabel("CategoryText", ribbon.transform, category, 14, PlayerProgress.GetThemeColor(type));

            var iconRoot = CreateRect("Icon", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(150f, 150f));
            var icon = iconRoot.AddComponent<Image>();
            icon.sprite = GetCircleSprite();
            icon.color = PlayerProgress.GetThemeColor(type);
            var iconArt = CreateRect("IconArt", iconRoot.transform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero).AddComponent<SVGImage>();
            iconArt.sprite = Resources.Load<Sprite>($"PowerUps/{GetShopIconName(type)}");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            iconArt.preserveAspect = true;
            iconArt.raycastTarget = false;

            var title = CreateLabel("Name", card.transform, PlayerProgress.GetDisplayName(type), 25, Color.white);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.49f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.62f);
            title.fontSize = 30;
            title.fontStyle = FontStyle.Bold;

            var description = CreateLabel("Description", card.transform, PlayerProgress.GetDescription(type), 20, new Color(0.78f, 0.85f, 0.88f, 1f));
            description.rectTransform.anchorMin = new Vector2(0.1f, 0.27f);
            description.rectTransform.anchorMax = new Vector2(0.9f, 0.47f);
            description.alignment = TextAnchor.UpperCenter;
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Overflow;

            shopOwnedLabels[index] = CreateLabel("Owned", card.transform, "Đang có: 0", 17, new Color(0.55f, 0.9f, 0.69f, 1f));
            shopOwnedLabels[index].rectTransform.anchorMin = new Vector2(0.05f, 0.15f);
            shopOwnedLabels[index].rectTransform.anchorMax = new Vector2(0.95f, 0.23f);
            shopOwnedLabels[index].fontSize = 19;

            int captured = index;
            shopBuyButtons[index] = CreateButton("Buy", card.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(300f, 72f),
                new Color(0.18f, 0.48f, 0.34f, 1f), $"MUA VỚI  {PlayerProgress.GetCost(type)} XU", 21);
            shopBuyButtons[index].onClick.AddListener(() =>
            {
                if (PlayerProgress.BuyItem(ShopItems[captured])) SoundManager.Instance?.PlayCoin();
                else SoundManager.Instance?.PlayClick();
            });
        }

        private static string GetShopIconName(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Earthquake: return "power_earthquake";
                case PowerUpType.Meteor: return "power_meteor";
                default: return "power_guardian";
            }
        }

        private void OpenShop()
        {
            SoundManager.Instance?.PlayClick();
            RefreshProgress();
            if (shopPanel != null) shopPanel.transform.parent.gameObject.SetActive(true);
        }

        private void CloseShop()
        {
            SoundManager.Instance?.PlayClick();
            if (shopPanel != null) shopPanel.transform.parent.gameObject.SetActive(false);
        }

        private void RefreshProgress()
        {
            if (coinsText != null) coinsText.text = PlayerProgress.Coins.ToString("N0") + " XU";
            if (shopOwnedLabels == null || shopBuyButtons == null) return;
            for (int i = 0; i < ShopItems.Length; i++)
            {
                int count = PlayerProgress.GetItemCount(ShopItems[i]);
                if (shopOwnedLabels[i] != null) shopOwnedLabels[i].text = $"Đang có: {count}";
                if (shopBuyButtons[i] != null) shopBuyButtons[i].interactable = PlayerProgress.Coins >= PlayerProgress.GetCost(ShopItems[i]);
            }
        }

        // â”€â”€ Procedural Map Artwork & Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        private static Sprite GetOrCreateGradientMapSprite()
        {
            if (cachedGradientMap != null) return cachedGradientMap;

            const int w = 512, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] groundCols =
            {
                new Color(0.56f, 0.78f, 0.34f, 1f), // Sunlit kingdom
                new Color(0.15f, 0.42f, 0.34f, 1f), // Cursed swamp
                new Color(0.18f, 0.14f, 0.28f, 1f), // Haunted crypt
                new Color(0.10f, 0.025f, 0.075f, 1f) // Rat kingdom in darkness
            };

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float seg = u * 3f;
                int idx = Mathf.Min(2, Mathf.FloorToInt(seg));
                float frac = seg - idx;

                Color ground = Color.Lerp(groundCols[idx], groundCols[idx + 1], frac);

                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float grain = Mathf.PerlinNoise(x * 0.045f, y * 0.055f) * 0.06f;
                    Color c = Color.Lerp(ground * 0.78f, ground, 0.25f + v * 0.45f);
                    c *= 1f - grain;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedGradientMap = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return cachedGradientMap;
        }

        private static Sprite GetCircleSprite()
        {
            if (cachedCircleSprite != null) return cachedCircleSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float a = Mathf.Clamp01(29f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return cachedCircleSprite;
        }

        private static Sprite GetShieldSprite()
        {
            if (cachedShieldSprite != null) return cachedShieldSprite;

            const int width = 96;
            const int height = 112;
            const int samples = 4;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        float v = (y + (sy + 0.5f) / samples) / height;
                        float halfWidth = v < 0.34f
                            ? Mathf.Lerp(3f, 35f, v / 0.34f)
                            : v < 0.82f ? 35f : Mathf.Lerp(35f, 27f, (v - 0.82f) / 0.18f);
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = x + (sx + 0.5f) / samples;
                            if (Mathf.Abs(px - width * 0.5f) <= halfWidth) inside++;
                        }
                    }
                    float alpha = inside / (float)(samples * samples);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            cachedShieldSprite = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            return cachedShieldSprite;
        }

        // Soft radial glow used for node auras, embers and the final rat eclipse.
        private static Sprite GetGlowSprite()
        {
            if (cachedGlowSprite != null) return cachedGlowSprite;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return cachedGlowSprite;
        }

        // Hollow metallic ring that frames each level node.
        private static Sprite GetRingSprite()
        {
            if (cachedRingSprite != null) return cachedRingSprite;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = s * 0.5f;
            const float outer = 60f, inner = 46f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            tex.Apply();
            cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return cachedRingSprite;
        }

        // Faceted diamond gem for the node core.
        private static Sprite GetDiamondSprite()
        {
            if (cachedDiamondSprite != null) return cachedDiamondSprite;
            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - half);
                    float dy = Mathf.Abs(y - half);
                    float a = Mathf.Clamp01(half - (dx + dy) * 0.92f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            cachedDiamondSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return cachedDiamondSprite;
        }

        // Full-screen cinematic vignette: transparent center, dark corners.
        private static Sprite GetVignetteSprite()
        {
            if (cachedVignetteSprite != null) return cachedVignetteSprite;
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1) * 2f - 1f;
                    float v = y / (float)(h - 1) * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v) / 1.41421f;
                    float a = Mathf.Clamp01((d - 0.42f) / 0.58f);
                    a = a * a * 0.82f;
                    tex.SetPixel(x, y, new Color(0.02f, 0.015f, 0.04f, a));
                }
            tex.Apply();
            cachedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return cachedVignetteSprite;
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private Text CreateLabel(string name, Transform parent, string text, int size, Color color)
        {
            var go = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.fontSize = size;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = text;
            return txt;
        }

        private static Sprite GetRatHeadSprite()
        {
            if (cachedRatHeadSprite != null) return cachedRatHeadSprite;
            Texture2D tex = Resources.Load<Texture2D>("WorldMap/RatDemonHead");
            if (tex == null) return null;
            cachedRatHeadSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return cachedRatHeadSprite;
        }

        private void CreateRatHeadNode(Transform parent, float size, bool finalStage)
        {
            var root = CreateRect("RatHeadNode", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.4f, size * 1.4f));
            root.transform.SetAsFirstSibling();

            var glow = root.AddComponent<Image>();
            glow.sprite = GetGlowSprite();
            glow.color = new Color(1f, 0.42f, 0.08f, finalStage ? 0.55f : 0.4f);
            glow.raycastTarget = false;

            Sprite headSprite = GetRatHeadSprite();
            if (headSprite != null)
            {
                var headGo = CreateRect("HeadArt", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.35f, size * 1.35f));
                var headImg = headGo.AddComponent<Image>();
                headImg.sprite = headSprite;
                headImg.preserveAspect = true;
                headImg.raycastTarget = false;
                return;
            }

            Color head = new Color(0.17f, 0.05f, 0.07f, 1f);
            Color ear = new Color(0.10f, 0.03f, 0.05f, 1f);
            Color eye = new Color(1f, 0.78f, 0.22f, 1f);
            Color nose = new Color(1f, 0.42f, 0.16f, 1f);
            Color horn = new Color(1f, 0.7f, 0.22f, 1f);

            AddCircle(root.transform, "EarL", new Vector2(-size * 0.30f, size * 0.30f), size * 0.48f, ear);
            AddCircle(root.transform, "EarR", new Vector2(size * 0.30f, size * 0.30f), size * 0.48f, ear);
            AddDiamond(root.transform, "HornL", new Vector2(-size * 0.26f, size * 0.40f), size * 0.20f, horn);
            AddDiamond(root.transform, "HornR", new Vector2(size * 0.26f, size * 0.40f), size * 0.20f, horn);
            AddCircle(root.transform, "Head", new Vector2(0f, -size * 0.04f), size * 0.86f, head);
            AddCircle(root.transform, "EyeL", new Vector2(-size * 0.18f, size * 0.05f), size * 0.17f, eye);
            AddCircle(root.transform, "EyeR", new Vector2(size * 0.18f, size * 0.05f), size * 0.17f, eye);
            AddCircle(root.transform, "Nose", new Vector2(0f, -size * 0.24f), size * 0.16f, nose);
        }

        private void AddDiamond(Transform parent, string name, Vector2 pos, float size, Color color)
        {
            var go = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = go.AddComponent<Image>();
            img.sprite = GetDiamondSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        private void AddCircle(Transform parent, string name, Vector2 pos, float size, Color color)
        {
            var go = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = go.AddComponent<Image>();
            img.sprite = GetCircleSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        private void SetEditMode(bool on)
        {
            editMode = on;
            if (editToggleBtn != null)
            {
                var t = editToggleBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = on ? "XONG" : "CHỈNH NÚT";
            }

            foreach (var go in nodeObjects)
            {
                if (go == null) continue;
                var btn = go.GetComponent<Button>();
                if (btn != null) btn.interactable = !on;

                var drag = go.GetComponent<NodeDragHandler>();
                if (on && drag == null)
                {
                    int lvl;
                    int.TryParse(go.name.Replace("MapNode_", ""), out lvl);
                    drag = go.AddComponent<NodeDragHandler>();
                    drag.level = lvl;
                    drag.content = scrollRect.content;
                    drag.canvas = canvas;
                    drag.onMoved = SaveNodePos;
                }
                else if (!on && drag != null)
                {
                    Destroy(drag);
                }
            }
        }

        private void SaveNodePos(int level, Vector2 pos)
        {
            PlayerPrefs.SetString("CatDogTD_NodePos_" + level, pos.x + "," + pos.y);
            PlayerPrefs.Save();
        }

        private Button CreateButton(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bg, string label, int fontSize)
        {
            var go = CreateRect(name, parent, aMin, aMax, pos, size);
            var background = go.AddComponent<Image>();
            var btn = go.AddComponent<Button>();
            RuntimeButtonArt.Apply(btn);
            background.color = Color.Lerp(Color.white, bg, 0.16f);
            var txt = CreateLabel("Label", go.transform, label, fontSize, Color.white);
            txt.color = new Color(1f, 0.95f, 0.82f, 1f);
            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.035f, 0.015f, 0.7f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return btn;
        }
    }
}
