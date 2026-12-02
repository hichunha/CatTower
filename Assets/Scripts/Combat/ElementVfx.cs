using System.Collections;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Spawns lightweight procedural 2D particle/ring VFX for Fire, Ice, Earth/Poison, and Stun
    /// without requiring external ParticleSystem prefabs.
    /// </summary>
    public static class ElementVfx
    {
        private static Sprite softCircleSprite;
        private static Sprite starSprite;
        private static Sprite ringFallbackSprite;
        private static Sprite crackFallbackSprite;

        public static void SpawnPowerUpWave(Vector3 center, float radius)
        {
            Sprite ring = Resources.Load<Sprite>("PowerUps/earthquake_ring");
            if (ring == null) ring = GetRingFallbackSprite();
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject($"EarthquakeWave_{i}");
                go.transform.position = new Vector3(center.x, center.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ring;
                // Green tint is intentional: the source SVG is mostly pale yellow/blue,
                // which made the quake read as a faint white flash on the battle map.
                sr.color = new Color(0.34f, 1f, 0.24f, 0.96f - i * 0.18f);
                sr.sortingOrder = 70 + i;
                go.transform.localScale = Vector3.one * 0.25f;
                go.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * radius, 0.75f, i * 0.12f);
            }
        }

        public static void SpawnEarthquakeAcrossScreen(Camera camera)
        {
            if (camera == null) return;

            // The quake must still have a ground response when no enemies have spawned.
            Vector3[] viewportPoints =
            {
                new Vector3(0.30f, 0.35f, 0f), new Vector3(0.68f, 0.30f, 0f),
                new Vector3(0.48f, 0.50f, 0f), new Vector3(0.25f, 0.68f, 0f),
                new Vector3(0.73f, 0.67f, 0f), new Vector3(0.52f, 0.82f, 0f)
            };
            float depth = Mathf.Abs(camera.transform.position.z);
            for (int i = 0; i < viewportPoints.Length; i++)
            {
                Vector3 world = camera.ViewportToWorldPoint(new Vector3(
                    viewportPoints[i].x, viewportPoints[i].y, depth));
                SpawnEarthCrack(new Vector3(world.x, world.y, 0f));
            }
        }

        public static void SpawnHeroSummonEffect(Vector3 position)
        {
            SpawnImpactBurst(position, ElementType.Ice, 1.1f, unscaledTime: true);
            Sprite ring = Resources.Load<Sprite>("PowerUps/earthquake_ring");
            if (ring == null) ring = GetRingFallbackSprite();
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"GuardianSummonRing_{i}");
                go.transform.position = new Vector3(position.x, position.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ring;
                sr.color = new Color(0.18f, 0.82f, 1f, 1f);
                sr.sortingOrder = 86 + i;
                go.transform.localScale = Vector3.one * 0.24f;
                go.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * (i == 0 ? 1.65f : 1.25f), 0.58f, i * 0.1f);
            }
        }

        public static void SpawnTowerTierUpEffect(Vector3 position)
        {
            Color gold = new Color(1f, 0.78f, 0.24f, 1f);
            Sprite ring = Resources.Load<Sprite>("PowerUps/earthquake_ring");
            if (ring == null) ring = GetRingFallbackSprite();

            var ringObject = new GameObject("TowerTierUpRing");
            ringObject.transform.position = new Vector3(position.x, position.y, 0f);
            ringObject.transform.localScale = Vector3.one * 0.18f;
            var ringRenderer = ringObject.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = ring;
            ringRenderer.color = gold;
            ringRenderer.sortingOrder = 88;
            ringObject.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * 1.55f, 0.48f);

            const int sparkCount = 10;
            for (int i = 0; i < sparkCount; i++)
            {
                float angle = i * Mathf.PI * 2f / sparkCount + Random.Range(-0.12f, 0.12f);
                float speed = Random.Range(1.1f, 2f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * speed;
                Color spark = Color.Lerp(gold, Color.white, Random.Range(0.15f, 0.55f));
                SpawnAnimatedParticle(position, spark, 0.14f, 0.015f, 0.38f,
                    velocity, gravity: -0.35f, sortingOrder: 89, useStar: true, unscaledTime: true);
            }
        }

        public static void SpawnEarthCrack(Vector3 position)
        {
            Sprite crack = Resources.Load<Sprite>("PowerUps/earthquake_crack");
            if (crack == null) crack = GetCrackFallbackSprite();
            var go = new GameObject("EarthquakeCrack");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            go.transform.localScale = Vector3.one * Random.Range(0.6f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = crack;
            sr.color = new Color(0.76f, 1f, 0.42f, 0.95f);
            sr.sortingOrder = 69;
            go.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * 1.5f, 0.8f);
        }

        public static Color GetElementColor(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire:  return new Color(1f, 0.42f, 0.12f, 1f);
                case ElementType.Ice:   return new Color(0.35f, 0.88f, 1f, 1f);
                case ElementType.Earth: return new Color(0.48f, 0.92f, 0.25f, 1f);
                case ElementType.Dark:  return new Color(0.56f, 0.28f, 0.82f, 1f);
                default:                return Color.white;
            }
        }

        public static void SpawnMeteorTrail(Vector3 position)
        {
            SpawnAnimatedParticle(position, new Color(1f, 0.34f, 0.08f, 0.9f), 0.22f, 0.015f,
                0.22f, new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-1.4f, -0.65f), 0f),
                0.45f, 76, false, true);
            SpawnAnimatedParticle(position, new Color(1f, 0.86f, 0.38f, 0.94f), 0.10f, 0.01f,
                0.15f, new Vector3(Random.Range(-0.12f, 0.12f), -0.65f, 0f),
                0.25f, 77, false, true);
        }

        public static void SpawnMeteorImpact(Vector3 position)
        {
            Sprite ring = Resources.Load<Sprite>("PowerUps/earthquake_ring");
            if (ring == null) ring = GetRingFallbackSprite();
            var ringGo = new GameObject("MeteorImpactRing");
            ringGo.transform.position = new Vector3(position.x, position.y, 0f);
            var ringRenderer = ringGo.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = ring;
            ringRenderer.color = new Color(1f, 0.58f, 0.12f, 1f);
            ringRenderer.sortingOrder = 84;
            ringGo.transform.localScale = Vector3.one * 0.12f;
            ringGo.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * 1.75f, 0.34f);

            SpawnImpactBurst(position, ElementType.Fire, 2.1f, unscaledTime: true);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f + Random.Range(-0.12f, 0.12f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(1.5f, 2.8f);
                SpawnAnimatedParticle(position, Color.Lerp(new Color(1f, 0.35f, 0.04f), Color.yellow, Random.value),
                    0.13f, 0.01f, Random.Range(0.28f, 0.42f), velocity, 2.4f, 75, true, true);
            }
        }

        /// <summary>
        /// Spawns an expanding ring + radial particles when an elemental attack hits.
        /// </summary>
        public static void SpawnImpactBurst(Vector3 pos, ElementType element, float radius = 0.7f, bool unscaledTime = false)
        {
            if (element == ElementType.None) return;

            SoundManager.Instance?.PlayElementImpact(element);

            Color c = GetElementColor(element);
            float ringScale = Mathf.Max(0.55f, radius * 1.15f);

            // Expanding ring
            SpawnAnimatedParticle(
                pos, c, 0.2f, ringScale, 0.36f,
                Vector3.zero, gravity: 0f, sortingOrder: 68, useStar: false, unscaledTime: unscaledTime
            );

            // Radial sparks/droplets
            int count = element == ElementType.Fire ? 6 : 5;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                float spd = Random.Range(1.2f, 2.6f);
                Vector3 vel = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + (element == ElementType.Fire ? 0.8f : 0f), 0f);
                Color sparkColor = Color.Lerp(c, Color.white, Random.Range(0.1f, 0.45f));
                SpawnAnimatedParticle(
                    pos, sparkColor, 0.22f, 0.04f, Random.Range(0.25f, 0.42f),
                    vel, gravity: element == ElementType.Earth ? 2.5f : -0.8f,
                    sortingOrder: 69, useStar: element == ElementType.Ice || element == ElementType.Dark,
                    unscaledTime: unscaledTime
                );
            }
        }

        /// <summary>Shows the matching archer skill emblem on an elemental hit.</summary>
        public static void SpawnSpriteImpact(Vector3 position, Sprite sprite, float radius)
        {
            if (sprite == null) return;
            var go = new GameObject("ArcherSkillImpact");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 71;
            go.transform.localScale = Vector3.one * 0.18f;
            go.AddComponent<PowerUpSpriteFx>().Play(Vector3.one * Mathf.Max(0.7f, radius * 1.15f), 0.48f);
        }

        /// <summary>
        /// Spawns a rising flame wisp, ice glint, or poison bubble on an afflicted enemy.
        /// </summary>
        public static void SpawnStatusTick(Vector3 enemyPos, ElementType element)
        {
            Vector3 offset = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.35f), 0f);
            Color c = GetElementColor(element);
            float startScale = element == ElementType.Earth ? 0.16f : 0.2f;
            Vector3 vel = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.65f, 1.15f), 0f);

            SpawnAnimatedParticle(
                enemyPos + offset, c, startScale, 0.03f, 0.42f,
                vel, gravity: -0.3f, sortingOrder: 68, useStar: element == ElementType.Ice
            );
        }

        /// <summary>
        /// Spawns a small dust puff plus a faint smoke wisp at a walking ground enemy's feet.
        /// Uses the walker's sorting layer and appears at foot height so the puff stays visible.
        /// </summary>
        public static void SpawnWalkDust(Vector3 pos, SpriteRenderer walkerRenderer = null)
        {
            int sortingLayer = walkerRenderer != null ? walkerRenderer.sortingLayerID : 0;
            int sortingOrder = walkerRenderer != null ? walkerRenderer.sortingOrder + 1 : 16;
            Color dustColor = new Color(0.72f, 0.6f, 0.44f, 0.76f);
            SpawnGroundParticle(
                pos + new Vector3(Random.Range(-0.12f, 0.12f), 0.03f, 0f),
                dustColor, 0.18f, 0.5f, 0.62f,
                new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.05f, 0.22f), 0f),
                gravity: -0.1f, sortingLayer: sortingLayer, sortingOrder: sortingOrder);

            if (Random.value < 0.6f)
            {
                Color smokeColor = new Color(0.6f, 0.6f, 0.62f, 0.46f);
                SpawnGroundParticle(
                    pos + new Vector3(Random.Range(-0.1f, 0.1f), 0.16f, 0f),
                    smokeColor, 0.14f, 0.42f, 0.8f,
                    new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.35f, 0.6f), 0f),
                    gravity: -0.12f, sortingLayer: sortingLayer, sortingOrder: sortingOrder);
            }
        }

        private static void SpawnGroundParticle(
            Vector3 pos, Color color, float startScale, float endScale,
            float duration, Vector3 velocity, float gravity, int sortingLayer, int sortingOrder)
        {
            var go = new GameObject("GroundDust");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetSoftCircleSprite();
            sr.color = color;
            sr.sortingLayerID = sortingLayer;
            sr.sortingOrder = sortingOrder;

            var runner = go.AddComponent<VfxParticleRunner>();
            runner.Run(sr, color, startScale, endScale, duration, velocity, gravity, false);
        }

        /// <summary>
        /// Attaches/updates orbiting stun stars above a stunned enemy's head.
        /// </summary>
        public static GameObject CreateStunStars(Transform parent)
        {
            var root = new GameObject("StunStars");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            for (int i = 0; i < 3; i++)
            {
                var star = new GameObject($"Star_{i}");
                star.transform.SetParent(root.transform, false);
                var sr = star.AddComponent<SpriteRenderer>();
                sr.sprite = GetStarSprite();
                sr.color = new Color(1f, 0.92f, 0.25f, 1f);
                sr.sortingOrder = 68;
                star.transform.localScale = Vector3.one * 0.22f;
            }
            return root;
        }

        public static void AnimateStunStars(GameObject root, float time)
        {
            if (root == null) return;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                float angle = time * 5.5f + (i * Mathf.PI * 2f / 3f);
                root.transform.GetChild(i).localPosition = new Vector3(
                    Mathf.Cos(angle) * 0.26f,
                    Mathf.Sin(angle) * 0.09f,
                    0f
                );
            }
        }

        private static void SpawnAnimatedParticle(
            Vector3 pos, Color color, float startScale, float endScale,
            float duration, Vector3 velocity, float gravity, int sortingOrder, bool useStar, bool unscaledTime = false)
        {
            var go = new GameObject("ElemVfx");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = useStar ? GetStarSprite() : GetSoftCircleSprite();
            sr.color = color;
            sr.sortingOrder = Mathf.Max(68, sortingOrder);

            var runner = go.AddComponent<VfxParticleRunner>();
            runner.Run(sr, color, startScale, endScale, duration, velocity, gravity, unscaledTime);
        }

        private static Sprite GetSoftCircleSprite()
        {
            if (softCircleSprite != null) return softCircleSprite;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            softCircleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return softCircleSprite;
        }

        private static Sprite GetStarSprite()
        {
            if (starSprite != null) return starSprite;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    // 4-point diamond/star shape
                    float cross = Mathf.Min(dx * 2.4f + dy * 0.6f, dy * 2.4f + dx * 0.6f);
                    float a = Mathf.Clamp01(1f - cross);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            starSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return starSprite;
        }

        private static Sprite GetRingFallbackSprite()
        {
            if (ringFallbackSprite != null) return ringFallbackSprite;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = d > 0.78f && d < 0.94f ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            ringFallbackSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return ringFallbackSprite;
        }

        private static Sprite GetCrackFallbackSprite()
        {
            if (crackFallbackSprite != null) return crackFallbackSprite;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var points = new Vector2[]
            {
                new Vector2(48, 48), new Vector2(35, 63), new Vector2(25, 59), new Vector2(16, 75),
                new Vector2(38, 61), new Vector2(42, 80), new Vector2(49, 48), new Vector2(60, 62),
                new Vector2(73, 55), new Vector2(83, 69), new Vector2(58, 63), new Vector2(67, 82),
                new Vector2(48, 48), new Vector2(50, 31), new Vector2(39, 20), new Vector2(51, 8),
                new Vector2(52, 32), new Vector2(66, 23), new Vector2(77, 30)
            };
            for (int i = 0; i < points.Length - 1; i++)
                DrawLine(texture, points[i], points[i + 1], 2, new Color(1f, 1f, 1f, 1f));
            texture.Apply();
            crackFallbackSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return crackFallbackSprite;
        }

        private static void DrawLine(Texture2D texture, Vector2 from, Vector2 to, int width, Color color)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(from, to) * 1.5f);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, i / (float)Mathf.Max(1, steps));
                for (int y = -width; y <= width; y++)
                    for (int x = -width; x <= width; x++)
                    {
                        int px = Mathf.RoundToInt(p.x) + x;
                        int py = Mathf.RoundToInt(p.y) + y;
                        if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                            texture.SetPixel(px, py, color);
                    }
            }
        }

        private class VfxParticleRunner : MonoBehaviour
        {
            public void Run(SpriteRenderer sr, Color baseColor, float s0, float s1, float dur, Vector3 vel, float grav, bool unscaledTime)
            {
                StartCoroutine(Routine(sr, baseColor, s0, s1, dur, vel, grav, unscaledTime));
            }

            private IEnumerator Routine(SpriteRenderer sr, Color baseColor, float s0, float s1, float dur, Vector3 vel, float grav, bool unscaledTime)
            {
                float t = 0f;
                while (t < dur && this != null)
                {
                    float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                    t += dt;
                    float k = Mathf.Clamp01(t / dur);
                    vel.y -= grav * dt;
                    transform.position += vel * dt;
                    transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, k);
                    if (sr != null)
                        sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - k));
                    yield return null;
                }
                if (this != null) Destroy(gameObject);
            }
        }
    }
}
