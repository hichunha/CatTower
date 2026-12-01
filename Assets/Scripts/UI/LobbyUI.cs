using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>Animated title screen built over the campaign kingdom panorama.</summary>
    public sealed class LobbyUI : MonoBehaviour
    {
        private Font uiFont;
        private static Sprite softCircle;
        private static Sprite pawSprite;

        private void Awake()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildLobbyCanvas();
        }

        private void BuildLobbyCanvas()
        {
            var canvas = GetComponent<Canvas>() ?? gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            // Reuse the campaign panorama as the new lobby backdrop.
            var map = Resources.Load<Texture2D>("WorldMap/CampaignWorldMap");
            var background = Rect("LobbyBackground", transform, Vector2.zero, Vector2.one);
            if (map != null)
            {
                var raw = background.AddComponent<RawImage>();
                raw.texture = map;
                raw.raycastTarget = false;
            }
            else
            {
                var image = background.AddComponent<Image>();
                image.color = new Color(0.12f, 0.22f, 0.38f);
                image.raycastTarget = false;
                Debug.LogError("CampaignWorldMap.png was not found for the lobby background.");
            }

            BuildAtmosphere(transform);

            var safe = Rect("LobbySafeArea", transform, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeAreaFitter>();
            var title = Label("GameTitle", safe.transform, "CATDOG", 76, new Color(1f, 0.88f, 0.5f),
                new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(720f, 100f));
            title.fontStyle = FontStyle.Bold;
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.96f);
            titleOutline.effectDistance = new Vector2(4f, -4f);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
            var subtitle = Label("GameSubtitle", safe.transform, "TOWER DEFENSE", 25, new Color(1f, 0.94f, 0.78f, 1f),
                new Vector2(0.5f, 0.81f), Vector2.zero, new Vector2(500f, 42f));
            subtitle.fontStyle = FontStyle.Bold;
            var subtitleOutline = subtitle.gameObject.AddComponent<Outline>();
            subtitleOutline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
            subtitleOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Round bronze-and-wood medallion keeps the Play button distinct from rectangular menu cards.
            var play = Rect("PlayButton", safe.transform, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(248f, 248f));

            var playImage = play.AddComponent<Image>();
            playImage.sprite = Circle();
            playImage.color = new Color(0.91f, 0.66f, 0.29f, 1f);
            playImage.preserveAspect = true;
            playImage.raycastTarget = true;

            var button = play.AddComponent<Button>();
            button.targetGraphic = playImage;
            var outline = play.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.12f, 0.035f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = play.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.035f, 0.015f, 0.62f);
            shadow.effectDistance = new Vector2(0f, -7f);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.82f, 1f);
            colors.pressedColor = new Color(0.78f, 0.58f, 0.3f, 1f);
            colors.selectedColor = new Color(1f, 0.9f, 0.68f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var rim = Rect("PlayButtonRim", play.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(220f, 220f));
            var rimImage = rim.AddComponent<Image>();
            rimImage.sprite = Circle();
            rimImage.color = new Color(0.35f, 0.18f, 0.07f, 1f);
            rimImage.raycastTarget = false;

            var face = Rect("PlayButtonFace", play.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(204f, 204f));
            var faceImage = face.AddComponent<Image>();
            faceImage.sprite = Circle();
            faceImage.color = new Color(0.48f, 0.28f, 0.12f, 1f);
            faceImage.raycastTarget = false;

            var pawGlow = Rect("PawGlow", play.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(148f, 148f));
            var pawGlowImg = pawGlow.AddComponent<Image>();
            pawGlowImg.sprite = Circle();
            pawGlowImg.color = new Color(1f, 0.72f, 0.34f, 0.2f);
            pawGlowImg.raycastTarget = false;
            StartCoroutine(Pulse(pawGlowImg, 0.12f, 0.3f, 1.1f));

            var pawIcon = Rect("PlayPaw", play.transform, new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.69f),
                Vector2.zero, new Vector2(112f, 112f));
            var pawImage = pawIcon.AddComponent<Image>();
            pawImage.sprite = PawSprite();
            pawImage.color = new Color(1f, 0.83f, 0.49f, 1f);
            pawImage.raycastTarget = false;
            var pawShadow = pawIcon.AddComponent<Shadow>();
            pawShadow.effectColor = new Color(0.15f, 0.07f, 0.025f, 0.75f);
            pawShadow.effectDistance = new Vector2(1f, -2f);

            var label = Label("PlayLabel", play.transform, "CHƠI", 36, new Color(1f, 0.94f, 0.79f, 1f),
                new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(190f, 60f));
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            var labelOutline = label.gameObject.AddComponent<Outline>();
            labelOutline.effectColor = new Color(0.16f, 0.08f, 0.035f, 0.95f);
            labelOutline.effectDistance = new Vector2(2f, -2f);

            StartCoroutine(Breathe(play.GetComponent<RectTransform>()));

            button.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                LoadingScreen.LoadScene("WorldMap");
            });
        }

        private void BuildAtmosphere(Transform parent)
        {
            // Soft cloud banks move slowly across the sky.
            for (int i = 0; i < 7; i++)
            {
                var cloud = Rect("DriftingCloud" + i, parent, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(-1050f + i * 340f, 300f + (i % 3) * 62f), new Vector2(210f, 64f));
                AddCloudPuffs(cloud.transform);
                StartCoroutine(Drift(cloud.GetComponent<RectTransform>(), 12f + i * 2.1f, -1250f, 2100f));
            }

            // Thin, offset highlights make the painted falls feel like moving water.
            Vector2[] falls = { new Vector2(-545f, -170f), new Vector2(-120f, -265f), new Vector2(425f, -180f), new Vector2(770f, -255f) };
            for (int i = 0; i < falls.Length; i++)
            {
                var streak = Rect("WaterfallShimmer" + i, parent, Vector2.zero, Vector2.zero, falls[i], new Vector2(52f, 150f));
                var img = streak.AddComponent<Image>();
                img.sprite = Circle();
                img.color = new Color(0.65f, 0.91f, 1f, 0.22f);
                img.raycastTarget = false;
                StartCoroutine(Shimmer(streak.GetComponent<RectTransform>(), img, i * 0.8f));
            }

            // Pennants flutter near both castle silhouettes.
            AddWavingPennant(parent, new Vector2(-760f, 374f), new Color(1f, 0.72f, 0.28f, 0.72f));
            AddWavingPennant(parent, new Vector2(840f, 330f), new Color(0.76f, 0.18f, 0.34f, 0.72f));

            // The image already contains banners, a glowing gate, lava, and a red sky vortex.
            // Gentle pulses emphasize those painted details without covering them with solid blocks.
            var gateGlow = Glow(parent, new Vector2(-765f, 235f), 210f, new Color(1f, 0.7f, 0.28f, 0.17f));
            StartCoroutine(Pulse(gateGlow, 0.10f, 0.26f, 1.15f));
            var evilGlow = Glow(parent, new Vector2(820f, -5f), 300f, new Color(1f, 0.08f, 0.34f, 0.14f));
            StartCoroutine(Pulse(evilGlow, 0.08f, 0.22f, 0.7f));
            var lavaGlow = Glow(parent, new Vector2(720f, -405f), 360f, new Color(1f, 0.25f, 0.04f, 0.15f));
            StartCoroutine(Pulse(lavaGlow, 0.08f, 0.22f, 1.05f));

            // A faint elliptical ring follows the painted red vortex and turns slowly.
            var vortex = Rect("VortexTurn", parent, Vector2.zero, Vector2.zero, new Vector2(830f, 430f), new Vector2(300f, 92f));
            var vortexImage = vortex.AddComponent<Image>();
            vortexImage.sprite = Circle();
            vortexImage.color = new Color(1f, 0.18f, 0.42f, 0.16f);
            vortexImage.raycastTarget = false;
            StartCoroutine(RotateVortex(vortex.GetComponent<RectTransform>()));

            for (int i = 0; i < 16; i++)
            {
                var fly = Rect("Firefly" + i, parent, Vector2.zero, Vector2.zero,
                    new Vector2(Random.Range(-900f, 900f), Random.Range(-420f, 120f)), Vector2.one * Random.Range(4f, 8f));
                var img = fly.AddComponent<Image>();
                img.sprite = Circle();
                img.color = new Color(1f, 0.93f, 0.5f, 0.8f);
                img.raycastTarget = false;
                StartCoroutine(Twinkle(img, Random.Range(0.7f, 1.8f), Random.value * 6f));
            }

            for (int i = 0; i < 14; i++)
            {
                var petal = Rect("CherryPetal" + i, parent, Vector2.zero, Vector2.zero,
                    new Vector2(Random.Range(-960f, 960f), Random.Range(100f, 650f)), new Vector2(11f, 18f));
                var img = petal.AddComponent<Image>();
                img.sprite = Circle();
                img.color = new Color(1f, 0.52f, 0.73f, 0.78f);
                img.raycastTarget = false;
                StartCoroutine(FallPetal(petal.GetComponent<RectTransform>(), Random.Range(28f, 58f), Random.Range(24f, 60f)));
            }
        }

        private void AddCloudPuffs(Transform cloud)
        {
            Color tint = new Color(1f, 1f, 1f, 0.25f);
            Vector2[] offsets = { new Vector2(-58f, -5f), new Vector2(-23f, 10f), new Vector2(18f, 12f), new Vector2(55f, -4f) };
            Vector2[] sizes = { new Vector2(78f, 44f), new Vector2(82f, 58f), new Vector2(88f, 54f), new Vector2(76f, 42f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                var puff = Rect("Puff" + i, cloud, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), offsets[i], sizes[i]);
                var image = puff.AddComponent<Image>();
                image.sprite = Circle();
                image.color = tint;
                image.raycastTarget = false;
            }
        }

        private void AddWavingPennant(Transform parent, Vector2 position, Color color)
        {
            var flag = Rect("CastlePennant", parent, Vector2.zero, Vector2.zero, position, new Vector2(26f, 42f));
            var image = flag.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            StartCoroutine(Wave(flag.GetComponent<RectTransform>(), 5f, 2.2f));
        }

        private static Image Glow(Transform parent, Vector2 position, float size, Color color)
        {
            var go = Rect("AmbientGlow", parent, Vector2.zero, Vector2.zero, position, Vector2.one * size);
            var image = go.AddComponent<Image>(); image.sprite = Circle(); image.color = color; image.raycastTarget = false;
            return image;
        }

        private static Sprite Circle()
        {
            if (softCircle != null) return softCircle;
            const int resolution = 64;
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            texture.name = "LobbySoftCircle";
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < resolution; y++) for (int x = 0; x < resolution; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = Mathf.Clamp01((1f - d) * 12f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            softCircle = Sprite.Create(texture, new Rect(0, 0, resolution, resolution), new Vector2(0.5f, 0.5f));
            return softCircle;
        }

        private static Sprite PawSprite()
        {
            if (pawSprite != null) return pawSprite;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "LobbyPawSprite";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Vector2[] toes =
            {
                new Vector2(64f, 170f), new Vector2(104f, 200f),
                new Vector2(152f, 200f), new Vector2(192f, 170f)
            };
            const float toeRadius = 27f;
            var padCenter = new Vector2(128f, 84f);
            var padRadius = new Vector2(66f, 56f);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float bestAlpha = 0f;
                float bestShade = 1f;

                for (int i = 0; i < toes.Length; i++)
                {
                    float dx = (x - toes[i].x) / toeRadius;
                    float dy = (y - toes[i].y) / toeRadius;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1f - d) * toeRadius);
                    if (alpha > bestAlpha)
                    {
                        bestAlpha = alpha;
                        bestShade = Mathf.Lerp(1f, 0.68f, Mathf.Clamp01(d));
                    }
                }

                float pdx = (x - padCenter.x) / padRadius.x;
                float pdy = (y - padCenter.y) / padRadius.y;
                float pd = Mathf.Sqrt(pdx * pdx + pdy * pdy);
                float padAlpha = Mathf.Clamp01((1f - pd) * Mathf.Min(padRadius.x, padRadius.y));
                if (padAlpha > bestAlpha)
                {
                    bestAlpha = padAlpha;
                    bestShade = Mathf.Lerp(1f, 0.66f, Mathf.Clamp01(pd));
                }

                texture.SetPixel(x, y, new Color(bestShade, bestShade, bestShade, bestAlpha));
            }

            texture.Apply();
            pawSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return pawSprite;
        }

        private static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return go;
        }

        private static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            return Rect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        }

        private Text Label(string name, Transform parent, string value, int size, Color color, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            var go = Rect(name, parent, anchor, anchor, position, dimensions);
            var text = go.AddComponent<Text>(); text.font = uiFont; text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter; text.color = color; text.text = value;
            return text;
        }

        private IEnumerator Drift(RectTransform rt, float speed, float left, float right)
        {
            while (true) { rt.anchoredPosition += Vector2.right * speed * Time.deltaTime; if (rt.anchoredPosition.x > right) rt.anchoredPosition = new Vector2(left, rt.anchoredPosition.y); yield return null; }
        }

        private IEnumerator Wave(RectTransform rt, float angle, float speed)
        {
            while (true) { rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed) * angle); yield return null; }
        }

        private IEnumerator Breathe(RectTransform rt)
        {
            while (true)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 1.6f) * 0.04f;
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        private IEnumerator RotateVortex(RectTransform rt)
        {
            while (true) { rt.Rotate(0f, 0f, -5f * Time.deltaTime); yield return null; }
        }

        private IEnumerator Shimmer(RectTransform rt, Image image, float phase)
        {
            Vector2 origin = rt.anchoredPosition;
            while (true)
            {
                float t = Time.time * 1.3f + phase;
                rt.anchoredPosition = origin + new Vector2(Mathf.Sin(t) * 5f, Mathf.Repeat(t * 28f, 42f) - 21f);
                var c = image.color; c.a = 0.12f + (Mathf.Sin(t * 1.7f) + 1f) * 0.1f; image.color = c;
                yield return null;
            }
        }

        private IEnumerator Pulse(Image image, float min, float max, float speed)
        {
            while (true) { var c = image.color; c.a = Mathf.Lerp(min, max, (Mathf.Sin(Time.time * speed) + 1f) * 0.5f); image.color = c; yield return null; }
        }

        private IEnumerator Twinkle(Image image, float speed, float phase)
        {
            while (true) { var c = image.color; c.a = Mathf.Lerp(0.08f, 0.9f, (Mathf.Sin(Time.time * speed + phase) + 1f) * 0.5f); image.color = c; yield return null; }
        }

        private IEnumerator FallPetal(RectTransform rt, float fallSpeed, float driftSpeed)
        {
            while (true)
            {
                rt.anchoredPosition += new Vector2(driftSpeed * Time.deltaTime, -fallSpeed * Time.deltaTime);
                rt.Rotate(0f, 0f, 55f * Time.deltaTime);
                if (rt.anchoredPosition.y < -570f)
                {
                    rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(560f, 760f));
                    rt.localRotation = Quaternion.identity;
                }
                yield return null;
            }
        }
    }
}
