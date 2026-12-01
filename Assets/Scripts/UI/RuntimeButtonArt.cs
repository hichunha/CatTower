using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>Shared rounded card sprite used by runtime-created game buttons.</summary>
    public static class RuntimeButtonArt
    {
        private static Sprite cardSprite;
        private static Sprite rotationRingSprite;
        private static readonly Sprite[] statusIcons = new Sprite[3];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeSprites()
        {
            cardSprite = null;
            rotationRingSprite = null;
            for (int i = 0; i < statusIcons.Length; i++)
                statusIcons[i] = null;
        }

        public static Sprite CardSprite
        {
            get
            {
                if (cardSprite != null) return cardSprite;
                const int width = 128;
                const int height = 96;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "RuntimeButtonCardTexture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                const float radius = 12f;
                Vector2[] rivets =
                {
                    new Vector2(11f, 11f), new Vector2(width - 12f, 11f),
                    new Vector2(11f, height - 12f), new Vector2(width - 12f, height - 12f)
                };
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float cx = x < radius ? radius : x >= width - radius ? width - radius - 1 : x;
                    float cy = y < radius ? radius : y >= height - radius ? height - radius - 1 : y;
                    bool inside = (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius;
                    if (!inside)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    int edge = Mathf.Min(x, y, width - 1 - x, height - 1 - y);
                    Color color;
                    if (edge < 2) color = new Color(1f, 0.82f, 0.48f, 1f);
                    else if (edge < 3) color = new Color(0.72f, 0.48f, 0.2f, 1f);
                    else if (edge < 6) color = new Color(0.3f, 0.17f, 0.09f, 1f);
                    else
                    {
                        color = Color.Lerp(new Color(0.54f, 0.36f, 0.2f, 1f), new Color(0.25f, 0.15f, 0.09f, 1f), y / (float)(height - 1));
                        float grain = Mathf.Sin((y + Mathf.Sin(x * 0.12f) * 2.2f) * 0.46f) * 0.018f
                                    + Mathf.Sin(x * 0.09f + y * 0.16f) * 0.008f;
                        color += new Color(grain * 1.1f, grain * 0.72f, grain * 0.38f, 0f);
                    }

                    Vector2 point = new Vector2(x, y);
                    for (int i = 0; i < rivets.Length; i++)
                    {
                        float distance = Vector2.Distance(point, rivets[i]);
                        if (distance <= 2.5f)
                        {
                            color = distance <= 0.9f
                                ? new Color(1f, 0.88f, 0.56f, 1f)
                                : new Color(0.68f, 0.43f, 0.18f, 1f);
                            break;
                        }
                    }
                    texture.SetPixel(x, y, color);
                }
                texture.Apply(false, true);
                cardSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f,
                    0, SpriteMeshType.FullRect, new Vector4(18f, 18f, 18f, 18f));
                cardSprite.name = "RuntimeButtonCard";
                return cardSprite;
            }
        }

        public static Image Apply(Image image)
        {
            if (image == null) return null;
            image.sprite = CardSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            return image;
        }

        public static Image ApplyPanel(Image image, Color tint)
        {
            if (image == null) return null;
            Apply(image);
            image.color = tint;

            var outline = image.GetComponent<Outline>();
            if (outline == null) outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.82f, 0.58f, 0.27f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);

            var shadow = image.GetComponent<Shadow>();
            if (shadow == null) shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.04f, 0.025f, 0.015f, 0.62f);
            shadow.effectDistance = new Vector2(0f, -5f);
            return image;
        }

        public static void Apply(Button button)
        {
            if (button == null) return;
            var image = Apply(button.GetComponent<Image>());
            if (image != null) button.targetGraphic = image;
            var outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.77f, 0.3f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = button.GetComponent<Shadow>();
            if (shadow == null) shadow = button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.045f, 0.02f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -3f);

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.76f, 1f);
            colors.pressedColor = new Color(0.78f, 0.86f, 1f, 1f);
            colors.selectedColor = new Color(1f, 0.97f, 0.84f, 1f);
            colors.disabledColor = new Color(0.52f, 0.56f, 0.62f, 0.72f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        public static Sprite CoinIcon => GetStatusIcon(0);
        public static Sprite HeartIcon => GetStatusIcon(1);
        public static Sprite FlagIcon => GetStatusIcon(2);

        public static Sprite RotationRingSprite
        {
            get
            {
                if (rotationRingSprite != null) return rotationRingSprite;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "RuntimeSkillRotationRingTexture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 31.5f;
                    float dy = y - 31.5f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f, 360f);
                    bool inArc = angle >= 12f && angle <= 112f;
                    float alpha = inArc ? Mathf.Clamp01(Mathf.Min(radius - 22f, 30f - radius) + 1f) : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                texture.Apply(false, true);
                rotationRingSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
                rotationRingSprite.name = "RuntimeSkillRotationRing";
                return rotationRingSprite;
            }
        }

        private static Sprite GetStatusIcon(int index)
        {
            if (statusIcons[index] != null) return statusIcons[index];

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"RuntimeHudIconTexture_{index}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - 31.5f) / 25f;
                float ny = (y - 31.5f) / 25f;
                Color color = Color.clear;

                if (index == 0)
                {
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    if (radius <= 1f)
                        color = radius > 0.78f
                            ? new Color(0.45f, 0.24f, 0.07f, 1f)
                            : new Color(1f, 0.78f, 0.24f, 1f);
                    if (radius <= 0.53f)
                        color = new Color(1f, 0.9f, 0.52f, 1f);
                }
                else if (index == 1)
                {
                    float heartX = nx * 1.25f;
                    float heartY = ny * 1.15f;
                    float equation = Mathf.Pow(heartX * heartX + heartY * heartY - 1f, 3f) -
                                     heartX * heartX * heartY * heartY * heartY;
                    if (equation <= 0f)
                        color = new Color(0.93f, 0.3f, 0.25f, 1f);
                }
                else
                {
                    if (x >= 17 && x <= 21 && y >= 8 && y <= 55)
                        color = new Color(0.42f, 0.24f, 0.12f, 1f);
                    float left = 20f;
                    float right = 51f;
                    if (x >= left && x <= right)
                    {
                        float t = (x - left) / (right - left);
                        float top = Mathf.Lerp(51f, 43f, t);
                        float bottom = Mathf.Lerp(35f, 29f, t);
                        if (y >= bottom && y <= top)
                            color = new Color(0.96f, 0.72f, 0.28f, 1f);
                    }
                }

                texture.SetPixel(x, y, color);
            }
            texture.Apply(false, true);
            statusIcons[index] = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            statusIcons[index].name = $"RuntimeHudIcon_{index}";
            return statusIcons[index];
        }
    }
}
