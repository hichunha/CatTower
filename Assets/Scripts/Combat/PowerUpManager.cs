using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Handles in-battle Power-Up items: Earthquake, Meteor Strike, and Hero Guard.
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }

        [SerializeField] private TowerData knightDogReference;
        [SerializeField] private KnightDefender knightPrefabReference;

        public PowerUpType? PendingTargetSkill { get; private set; }
        public event Action<PowerUpType?> OnPendingSkillChanged;

        // Enter Play Mode can skip the domain reload in the Editor. Clear this
        // scene-bound singleton so a previous Play run cannot leave the bar using
        // a destroyed manager.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void OnSkillButtonClicked(PowerUpType type)
        {
#if UNITY_EDITOR
            Debug.Log($"[PowerUp] Button clicked: {type}; inventory={PlayerProgress.GetItemCount(type)}; state={(GameManager.Instance != null ? GameManager.Instance.CurrentState.ToString() : "no GameManager")}; timeScale={Time.timeScale}.");
#endif
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Victory ||
                 GameManager.Instance.CurrentState == GameState.Defeat))
            {
                return;
            }

            if (PlayerProgress.GetItemCount(type) <= 0)
            {
                Debug.Log($"[PowerUp] Hết vật phẩm {PlayerProgress.GetDisplayName(type)}! Hãy mua thêm ở Shop.");
                return;
            }

            SoundManager.Instance?.PlayClick();

            // Động đất kích hoạt ngay lập tức trên toàn bản đồ
            if (type == PowerUpType.Earthquake)
            {
                if (PlayerProgress.TryConsumeItem(PowerUpType.Earthquake))
                {
                    TriggerEarthquake();
                }
                SetPendingSkill(null);
                return;
            }

            // Thiên thạch & Tướng Thủ Vệ cần chạm vị trí trên bản đồ
            if (PendingTargetSkill == type)
            {
                SetPendingSkill(null); // Bấm lần 2 để hủy chọn
            }
            else
            {
                SetPendingSkill(type);
            }
        }

        public bool TryExecutePendingAt(Vector3 worldPos)
        {
            if (!PendingTargetSkill.HasValue) return false;
            PowerUpType skill = PendingTargetSkill.Value;

#if UNITY_EDITOR
            Debug.Log($"[PowerUp] Execute target: {skill} at {worldPos}; inventory={PlayerProgress.GetItemCount(skill)}; timeScale={Time.timeScale}.");
#endif

            if (!PlayerProgress.TryConsumeItem(skill))
            {
                SetPendingSkill(null);
                return false;
            }

            if (skill == PowerUpType.Meteor)
            {
                StartCoroutine(MeteorStrikeRoutine(worldPos));
            }
            else if (skill == PowerUpType.HeroGuard)
            {
                SpawnHeroGuard(worldPos);
            }

            SetPendingSkill(null);
            return true;
        }

        public void CancelPendingSkill()
        {
            if (PendingTargetSkill.HasValue)
            {
                SetPendingSkill(null);
            }
        }

        private void SetPendingSkill(PowerUpType? skill)
        {
            PendingTargetSkill = skill;
            OnPendingSkillChanged?.Invoke(skill);
        }

        // ── 1. ĐỘNG ĐẤT ──────────────────────────────────────────────────────

        private void TriggerEarthquake()
        {
            SoundManager.Instance?.PlayEarthquake();
            StartCoroutine(CameraShakeRoutine(0.6f, 0.25f));

            Camera cam = Camera.main;
            if (cam != null)
            {
                ElementVfx.SpawnPowerUpWave(cam.transform.position, cam.orthographicSize * 1.05f);
                ElementVfx.SpawnEarthquakeAcrossScreen(cam);
            }

            var snapshot = new List<Enemy>(Enemy.ActiveEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Enemy e = snapshot[i];
                if (e == null || !e.IsAlive) continue;

                ElementVfx.SpawnEarthCrack(e.transform.position);
                ElementVfx.SpawnImpactBurst(e.transform.position, ElementType.Earth, 1.0f, unscaledTime: true);
                e.TakeDamage(140f, ignoreArmor: true);
                if (e.IsAlive)
                {
                    e.ApplyStunOrArmorBreak(1f, 2.5f); // 100% choáng 2.5s + độc
                }
            }
        }

        private IEnumerator CameraShakeRoutine(float duration, float magnitude)
        {
            Camera cam = Camera.main;
            if (cam == null) yield break;
            Vector3 origin = cam.transform.position;
            float elapsed = 0f;
            while (elapsed < duration && cam != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * (magnitude * damp);
                cam.transform.position = new Vector3(origin.x + jitter.x, origin.y + jitter.y, origin.z);
                yield return null;
            }
            if (cam != null) cam.transform.position = origin;
        }

        // ── 2. THIÊN THẠCH ───────────────────────────────────────────────────

        private IEnumerator MeteorStrikeRoutine(Vector3 targetCenter)
        {
            for (int m = 0; m < 3; m++)
            {
                Vector3 dropPos = targetCenter + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.58f);
                StartCoroutine(SingleMeteorRoutine(dropPos));
                yield return new WaitForSecondsRealtime(0.22f);
            }
        }

        private IEnumerator SingleMeteorRoutine(Vector3 impactPos)
        {
            var meteorGo = new GameObject("MeteorProjectile");
            Vector3 startPos = impactPos + new Vector3(-1.8f, 4.4f, 0f);
            meteorGo.transform.position = startPos;

            var sr = meteorGo.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("PowerUps/meteor_projectile");
            if (sr.sprite == null) sr.sprite = CreateMeteorSprite();
            sr.sortingOrder = 90;
            sr.color = Color.white;
            meteorGo.transform.localScale = Vector3.one * 1.35f;

            const float fallTime = 0.52f;
            float t = 0f;
            float trailTimer = 0f;
            while (t < fallTime)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fallTime);
                meteorGo.transform.position = Vector3.Lerp(startPos, impactPos, k * k);
                meteorGo.transform.Rotate(0f, 0f, 300f * Time.unscaledDeltaTime);
                meteorGo.transform.localScale = Vector3.one * (1.35f + Mathf.Sin(t * 20f) * 0.025f);
                trailTimer -= Time.unscaledDeltaTime;
                if (trailTimer <= 0f)
                {
                    ElementVfx.SpawnMeteorTrail(meteorGo.transform.position);
                    trailTimer = 0.065f;
                }
                yield return null;
            }

            Destroy(meteorGo);

            SoundManager.Instance?.PlayMeteor();
            StartCoroutine(CameraShakeRoutine(0.25f, 0.14f));
            ElementVfx.SpawnMeteorImpact(impactPos);

            Collider2D[] hits = Physics2D.OverlapCircleAll(impactPos, 2.2f);
            foreach (var hit in hits)
            {
                if (hit.TryGetComponent<Enemy>(out var e) && e.IsAlive)
                {
                    e.TakeDamage(220f, ignoreArmor: true);
                    if (e.IsAlive) e.ApplyBurn(28f, 4f);
                }
            }
        }

        // ── 3. TƯỚNG THỦ VỆ ──────────────────────────────────────────────────

        private void SpawnHeroGuard(Vector3 pos)
        {
            SoundManager.Instance?.PlayHeroSummon();
            ElementVfx.SpawnHeroSummonEffect(pos);

            // Use a standalone runtime unit. Cloning a defender from a placed tower can
            // inherit tower/spot hierarchy and sorting, making the summon vanish when building.
            var heroObject = new GameObject("PowerUpGuardian");
            heroObject.transform.position = pos;
            var heroSprite = heroObject.AddComponent<SpriteRenderer>();
            heroSprite.sprite = CreateHeroBadgeSprite();
            heroSprite.sortingOrder = 39;
            KnightDefender hero = heroObject.AddComponent<KnightDefender>();

            hero.name = "HeroGuard_CatDog";
            hero.transform.localScale = Vector3.one * 0.82f;

            var heroSr = hero.GetComponentInChildren<SpriteRenderer>();
            if (heroSr != null) heroSr.color = new Color(1f, 0.94f, 0.65f, 1f); // Hào quang vàng

            var heroStats = new TowerTierStats
            {
                tierName = "Tướng Thủ Vệ",
                damage = 85f,
                fireRate = 1.6f,
                range = 2.6f,
                defenderCount = 1,
                // A summoned guardian is timed to last 25 seconds; ordinary wave
                // damage used to kill it much earlier, making it look like a spawn bug.
                defenderMaxHP = 1000000f,
                defenderArmor = 100000f,
                defenderRespawnTime = 999f,
                element = ElementType.Fire,
                elementPower = 14f,
                elementDuration = 2.5f
            };

            if (knightDogReference != null && knightDogReference.level3Branches.Count > 0)
            {
                heroStats.idleSprite = knightDogReference.level3Branches[0].idleSprite;
                heroStats.animatorOverride = knightDogReference.level3Branches[0].animatorOverride;
            }

            heroStats.idleSprite = null;
            heroStats.animatorOverride = null;
            hero.Initialize(null, heroStats, pos, null);
            var guardianVisual = hero.gameObject.AddComponent<PowerUpGuardianVisual>();
            guardianVisual.Initialize();
            Destroy(hero.gameObject, 25f); // Tồn tại 25 giây trợ chiến
        }

        private static Sprite meteorSprite;
        private static Sprite CreateMeteorSprite()
        {
            if (meteorSprite != null) return meteorSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    Color c = Color.clear;
                    if (d <= 1f)
                    {
                        c = d < 0.45f
                            ? new Color(1f, 0.92f, 0.4f, 1f)
                            : Color.Lerp(new Color(1f, 0.35f, 0.08f, 1f), new Color(0.45f, 0.08f, 0.02f, 0f), (d - 0.45f) / 0.55f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            meteorSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return meteorSprite;
        }

        private static Sprite heroFallbackSprite;
        private static Sprite CreateHeroBadgeSprite()
        {
            if (heroFallbackSprite != null) return heroFallbackSprite;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    tex.SetPixel(x, y, d <= 26f ? new Color(1f, 0.82f, 0.2f, 1f) : Color.clear);
                }
            tex.Apply();
            heroFallbackSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return heroFallbackSprite;
        }
    }
}
