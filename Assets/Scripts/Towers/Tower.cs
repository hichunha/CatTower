using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Tower runtime controller for the four tower lines, including CatArcher's fourth-tier styles.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Tower : MonoBehaviour
    {
        private static readonly int AnimAttackTrigger = Animator.StringToHash("Attack");
        private static readonly int AnimAttackType = Animator.StringToHash("AttackType");
        private const int SellSmokeFrameCount = 32;
        private const float SellSmokeFramesPerSecond = 30f;
        private static Sprite[] sellSmokeFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSellSmokeFrames()
        {
            sellSmokeFrames = null;
        }

        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform firePoint;
        [SerializeField] private LineRenderer rangeCircle;
        private SpriteRenderer rangeFill;
        [SerializeField] private GameObject slashEffectPrefab;
        [SerializeField] private KnightDefender knightDefenderPrefab;

        [Header("Targeting")]
        [SerializeField] private TargetPriority targetPriority = TargetPriority.First;
        [SerializeField] private bool flipSpriteTowardTarget = true;
        [SerializeField] private float fallbackFireDelay = 0.12f;

        public TowerData Data { get; private set; }
        public int CurrentLevel { get; private set; } = 1;
        public TowerTierStats CurrentStats { get; private set; }
        public TowerSpot OwnerSpot { get; private set; }
        public int TotalInvestedGold { get; private set; }

        private float attackCooldown;
        private Enemy currentTarget;
        private Enemy pendingFireTarget;
        private bool waitingForAnimEvent;
        private bool isSelling;

        // Barracks / KnightDog defenders
        private readonly List<KnightDefender> activeDefenders = new List<KnightDefender>();
        private Vector3 rallyPoint;
        private bool hasCustomRallyPoint;
        private SpriteRenderer rallyFlagRenderer;
        private static Sprite cachedFlagSprite;
        private ArcherTowerVisual archerVisual;
        private SpriteRenderer depthRenderer;
        private const float RangeDisplayScale = 0.97f;
        private static Sprite rangeFillSprite;

        public bool IsBarracksTower => Data != null && Data.isBarracksTower;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (firePoint == null) firePoint = transform;

            // Đảm bảo tháp luôn vẽ TRÊN quái (đất 15 / bay 25) để quái không đè lên tháp.
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 28;

            if (rangeCircle != null)
            {
                rangeCircle.enabled = false;
                rangeCircle.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
                rangeCircle.sortingOrder = -10; // Map order: keep every enemy sprite in front of the range.
                rangeCircle.widthMultiplier = 0.6f; // Prefab curve is 0.05, giving a 0.03 world-space line.
                rangeCircle.startColor = new Color(0.30f, 1f, 0.38f, 0.68f);
                rangeCircle.endColor = new Color(0.30f, 1f, 0.38f, 0.68f);
                rangeCircle.numCornerVertices = 2;
                rangeCircle.numCapVertices = 2;
            }

            CreateRangeFill();
        }

        private void OnDestroy()
        {
            if (OwnerSpot != null && OwnerSpot.CurrentTower == this)
                OwnerSpot.ClearTower();
        }

        public void SetKnightDefenderPrefab(KnightDefender prefab)
        {
            knightDefenderPrefab = prefab;
        }

        public virtual void Initialize(TowerData data, TowerSpot spot)
        {
            Data = data;
            OwnerSpot = spot;
            CurrentLevel = 1;
            TotalInvestedGold = data.level1.cost;
            ApplyStats(data.level1);
            if (data.category != TowerCategory.DogArcher)
            {
                CreateGroundShadow(spot);
                CreateDepthExtrusion();
            }
            PlayTierUpEffect();
            SoundManager.Instance?.PlayBuild();

            if (data.category == TowerCategory.DogArcher)
            {
                if (spriteRenderer != null) spriteRenderer.enabled = false;
                if (firePoint == null || firePoint == transform)
                {
                    var firePointObject = new GameObject("CatArcherFirePoint");
                    firePointObject.transform.SetParent(transform, false);
                    firePoint = firePointObject.transform;
                }
                var visualGo = new GameObject("ArcherVisual");
                visualGo.transform.SetParent(transform, false);
                archerVisual = visualGo.AddComponent<ArcherTowerVisual>();
                archerVisual.Build(
                    spot != null ? spot.BuildCircleDiameter : 0.9f,
                    spot != null ? spot.TowerArtScale : 1f,
                    spot != null ? spot.TowerVisualOffset : Vector2.zero);
                ApplyArcherTier(CurrentStats);
            }
        }

        private void CreateGroundShadow(TowerSpot spot)
        {
            if (spot == null) return;

            Sprite shadowSprite = ArcherTowerVisual.SharedGroundShadowSprite;
            if (shadowSprite == null) return;

            float diameter = spot.BuildCircleDiameter;
            var shadowObject = new GameObject("TowerGroundShadow");
            shadowObject.transform.SetParent(transform, false);
            Vector3 localBase = transform.InverseTransformPoint(spot.TowerVisualBasePosition);
            shadowObject.transform.localPosition = new Vector3(
                localBase.x + diameter * 0.06f,
                localBase.y - diameter * 0.03f,
                0f);
            shadowObject.transform.localScale = new Vector3(
                diameter * 1.2f / shadowSprite.bounds.size.x,
                diameter * 0.42f / shadowSprite.bounds.size.y,
                1f);

            var renderer = shadowObject.AddComponent<SpriteRenderer>();
            renderer.sprite = shadowSprite;
            renderer.color = new Color(0.12f, 0.1f, 0.08f, 0.42f);
            renderer.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            // Bóng nằm trên mặt đất (dưới quái 15) nên quái đi qua che bóng là đúng.
            renderer.sortingOrder = 5;
        }

        // Tạo bản sao tối màu của tháp, lệch xuống dưới, để tạo cảm giác 3D (chiều dày).
        private void CreateDepthExtrusion()
        {
            if (spriteRenderer == null || depthRenderer != null) return;

            var depthObject = new GameObject("TowerDepth");
            depthObject.transform.SetParent(transform, false);
            depthObject.transform.localPosition = new Vector3(0.09f, -0.16f, 0f);
            depthRenderer = depthObject.AddComponent<SpriteRenderer>();
            depthRenderer.color = new Color(0.16f, 0.14f, 0.13f, 0.8f);
            depthRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            depthRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        }

        private void LateUpdate()
        {
            if (depthRenderer == null || spriteRenderer == null) return;
            depthRenderer.sprite = spriteRenderer.sprite;
            depthRenderer.flipX = spriteRenderer.flipX;
            depthRenderer.enabled = spriteRenderer.enabled;
        }

        private void PlayTierUpEffect()
        {
            if (gameObject.activeInHierarchy)
                ElementVfx.SpawnTowerTierUpEffect(transform.position);
        }

        protected virtual void ApplyStats(TowerTierStats stats)
        {
            CurrentStats = stats;
            bool dogArcherTower = Data != null && Data.category == TowerCategory.DogArcher;
            bool staticBarracksTower = Data != null && Data.category == TowerCategory.KnightDog;

            if (spriteRenderer != null)
            {
                Sprite towerSprite = stats.idleSprite != null ? stats.idleSprite : stats.icon;
                if (towerSprite != null) spriteRenderer.sprite = towerSprite;
                // Archer art is drawn by ArcherTowerVisual; all other tower categories
                // use the prefab's main SpriteRenderer for their artwork.
                spriteRenderer.enabled = !dogArcherTower;
            }

            if (animator != null)
            {
                if (staticBarracksTower)
                {
                    // Tháp KnightDog có animation riêng (towerAnimatorOverride); nếu không có thì đứng yên.
                    bool hasTowerAnim = stats.towerAnimatorOverride != null;
                    animator.enabled = hasTowerAnim;
                    animator.runtimeAnimatorController = hasTowerAnim ? stats.towerAnimatorOverride : null;
                }
                else
                {
                    animator.enabled = !dogArcherTower;
                    animator.runtimeAnimatorController = dogArcherTower ? null : stats.animatorOverride;
                }
            }
            ApplyArcherTier(stats);

            UpdateRangeVisual();

            if (Data != null && Data.isBarracksTower)
            {
                SyncBarracksDefenders();
            }
        }

        private void ApplyArcherTier(TowerTierStats stats)
        {
            if (archerVisual == null) return;
            archerVisual.SetTier(stats, CurrentLevel);
            if (firePoint != null)
                firePoint.localPosition = new Vector3(archerVisual.FirePointX, archerVisual.FirePointHeight, 0f);
        }

        private void SyncBarracksDefenders()
        {
            if (!hasCustomRallyPoint)
            {
                rallyPoint = PathManager.Instance != null
                    ? PathManager.Instance.GetNearestGroundPoint(transform.position, CurrentStats.range)
                    : transform.position + Vector3.down * 0.8f;
            }

            // Update existing defenders
            for (int i = activeDefenders.Count - 1; i >= 0; i--)
            {
                if (activeDefenders[i] == null || !activeDefenders[i].IsAlive)
                {
                    activeDefenders.RemoveAt(i);
                    continue;
                }
                Vector3 slotOffset = GetDefenderSlotOffset(i, CurrentStats.defenderCount);
                activeDefenders[i].RefreshStats(CurrentStats, rallyPoint + slotOffset);
            }

            // Spawn missing defenders
            int needed = Mathf.Max(1, CurrentStats.defenderCount) - activeDefenders.Count;
            for (int i = 0; i < needed; i++)
            {
                SpawnDefender(activeDefenders.Count);
            }
        }

        private void SpawnDefender(int slotIndex)
        {
            if (knightDefenderPrefab == null || CurrentStats == null) return;
            Vector3 spawnTarget = rallyPoint + GetDefenderSlotOffset(slotIndex, CurrentStats.defenderCount);
            KnightDefender def = Instantiate(knightDefenderPrefab, transform.position, Quaternion.identity);
            def.Initialize(this, CurrentStats, spawnTarget, OnDefenderDied);
            activeDefenders.Add(def);
        }

        private void OnDefenderDied(KnightDefender dead)
        {
            activeDefenders.Remove(dead);
            if (gameObject.activeInHierarchy && Data != null && Data.isBarracksTower)
            {
                StartCoroutine(RespawnDefenderRoutine());
            }
        }

        private IEnumerator RespawnDefenderRoutine()
        {
            float delay = CurrentStats != null ? Mathf.Max(1f, CurrentStats.defenderRespawnTime) : 6f;
            yield return new WaitForSeconds(delay);
            if (this != null && CurrentStats != null && activeDefenders.Count < CurrentStats.defenderCount)
            {
                SpawnDefender(activeDefenders.Count);
            }
        }

        private static Vector3 GetDefenderSlotOffset(int index, int total)
        {
            if (total <= 1) return Vector3.zero;
            float spacing = 0.55f;
            float x = (index - (total - 1) * 0.5f) * spacing;
            return new Vector3(x, 0f, 0f);
        }

        private void Update()
        {
            if (isSelling || CurrentStats == null) return;
            if (Data != null && Data.isBarracksTower)
            {
                if (rallyFlagRenderer != null && rallyFlagRenderer.enabled && AllDefendersAtRallyPoint())
                {
                    UpdateRallyFlagVisual(false);
                }
                return;
            }

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Victory ||
                 GameManager.Instance.CurrentState == GameState.Defeat))
            {
                return;
            }

            attackCooldown -= Time.deltaTime;

            if (currentTarget == null || !IsValidTarget(currentTarget))
            {
                currentTarget = FindTarget();
            }

            if (currentTarget != null)
            {
                FaceTarget(currentTarget.transform.position);

                if (attackCooldown <= 0f)
                {
                    StartAttack(currentTarget);
                    attackCooldown = 1f / Mathf.Max(0.1f, CurrentStats.fireRate);
                }
            }
            else
            {
                archerVisual?.ClearTarget();
                if (Data != null && Data.category == TowerCategory.DogArcher &&
                    PathManager.Instance != null &&
                    PathManager.Instance.TryGetNearestSpawnPoint(transform.position, out Vector3 enemyGate))
                {
                    FaceDirection(enemyGate);
                }
            }
        }

        private bool IsValidTarget(Enemy enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;
            if (enemy.IsFlying && !CurrentStats.canHitFlying) return false;
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            return dist <= CurrentStats.range;
        }

        protected virtual Enemy FindTarget()
        {
            IReadOnlyList<Enemy> enemies = Enemy.ActiveEnemies;
            Enemy best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!IsValidTarget(e)) continue;

                float score = 0f;
                switch (targetPriority)
                {
                    case TargetPriority.First:
                        score = -e.RemainingPathDistance;
                        break;
                    case TargetPriority.Closest:
                        score = -Vector2.Distance(transform.position, e.transform.position);
                        break;
                    case TargetPriority.Strongest:
                        score = e.CurrentHP;
                        break;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }

            return best;
        }

        private void FaceTarget(Vector3 targetPos)
        {
            Face(targetPos, true);
        }

        private void FaceDirection(Vector3 targetPos)
        {
            Face(targetPos, false);
        }

        private void Face(Vector3 targetPos, bool hasCombatTarget)
        {
            float dx = targetPos.x - transform.position.x;
            if (Data != null && Data.category == TowerCategory.DogArcher)
            {
                if (hasCombatTarget) archerVisual?.FaceTarget(dx);
                else archerVisual?.FaceDirection(dx);
                if (firePoint != null && firePoint != transform && Mathf.Abs(dx) > 0.05f)
                {
                    Vector3 fireLocalPosition = firePoint.localPosition;
                    fireLocalPosition.x = Mathf.Abs(fireLocalPosition.x) * (dx < 0f ? -1f : 1f);
                    firePoint.localPosition = fireLocalPosition;
                }
            }
            if (!flipSpriteTowardTarget || spriteRenderer == null) return;
            if (Mathf.Abs(dx) > 0.05f)
            {
                spriteRenderer.flipX = dx < 0f;
            }
        }

        private void StartAttack(Enemy target)
        {
            pendingFireTarget = target;

            if (Data != null && Data.category == TowerCategory.DogArcher &&
                CurrentStats.attackMotion == AttackMotionType.Shoot && archerVisual != null)
            {
                archerVisual.PlayShoot();
                waitingForAnimEvent = true;
                CancelInvoke(nameof(FallbackReleaseAttack));
                Invoke(nameof(FallbackReleaseAttack), ArcherTowerVisual.ReleaseDelay);
                return;
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetInteger(AnimAttackType, (int)CurrentStats.attackMotion);
                animator.SetTrigger(AnimAttackTrigger);

                waitingForAnimEvent = true;
                CancelInvoke(nameof(FallbackReleaseAttack));
                Invoke(nameof(FallbackReleaseAttack), fallbackFireDelay);
            }
            else
            {
                ExecuteAttackEffect(target);
            }
        }

        /// <summary>
        /// Hook as an Animation Event on the exact release frame, or rely on automatic fallbackFireDelay.
        /// </summary>
        public void OnAttackAnimationRelease()
        {
            if (!waitingForAnimEvent) return;
            waitingForAnimEvent = false;
            CancelInvoke(nameof(FallbackReleaseAttack));
            ExecuteAttackEffect(pendingFireTarget);
        }

        private void FallbackReleaseAttack()
        {
            if (!waitingForAnimEvent) return;
            waitingForAnimEvent = false;
            ExecuteAttackEffect(pendingFireTarget);
        }

        protected virtual void ExecuteAttackEffect(Enemy target)
        {
            if (target == null || !target.IsAlive)
            {
                target = FindTarget();
                if (target == null) return;
            }

            if (CurrentStats.attackMotion == AttackMotionType.Slash && CurrentStats.projectilePrefab == null)
            {
                SoundManager.Instance?.PlaySlash();
                PerformMeleeSlash(target);
                return;
            }

            if (CurrentStats.attackMotion == AttackMotionType.Throw)
                SoundManager.Instance?.PlayThrowStone();
            else if (CurrentStats.projectilePrefab != null && CurrentStats.projectilePrefab.name.Contains("Orb"))
                SoundManager.Instance?.PlayShootMage();
            else
                SoundManager.Instance?.PlayShootArrow();

            if (CurrentStats.projectilePrefab != null)
            {
                var shotTargets = new List<Enemy> { target };
                int shotCount = Data != null && Data.category == TowerCategory.DogArcher
                    ? Mathf.Max(1, CurrentStats.projectileCount) : 1;
                IReadOnlyList<Enemy> enemies = Enemy.ActiveEnemies;
                while (shotTargets.Count < shotCount)
                {
                    Enemy next = null;
                    float nearest = float.MaxValue;
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        Enemy candidate = enemies[i];
                        if (!IsValidTarget(candidate) || shotTargets.Contains(candidate)) continue;
                        float distance = Vector2.Distance(transform.position, candidate.transform.position);
                        if (distance < nearest) { nearest = distance; next = candidate; }
                    }
                    if (next == null) break;
                    shotTargets.Add(next);
                }

                foreach (Enemy shotTarget in shotTargets)
                    FireProjectileAt(shotTarget);
            }
            else
            {
                ApplyHit(target);
            }
        }

        private void FireProjectileAt(Enemy target)
        {
            Projectile proj = Instantiate(CurrentStats.projectilePrefab, firePoint.position, Quaternion.identity);
            bool useIceArcherArt = archerVisual != null &&
                CurrentLevel >= 3 &&
                CurrentStats.element == ElementType.Ice;
            bool useLavaArcherArt = archerVisual != null &&
                CurrentLevel >= 3 &&
                CurrentStats.element == ElementType.Fire;
            bool useDarkArcherArt = archerVisual != null &&
                CurrentLevel >= 3 &&
                CurrentStats.element == ElementType.Dark;
            Sprite projectileSprite = useIceArcherArt
                ? ArcherTowerVisual.IceArrowSprite
                : useLavaArcherArt
                    ? ArcherTowerVisual.LavaArrowSprite
                    : useDarkArcherArt ? ArcherTowerVisual.DarkArrowSprite : CurrentStats.projectileSprite;
            Sprite impactSprite = useIceArcherArt
                ? (CurrentStats.aoeRadius >= 1f
                    ? ArcherTowerVisual.IceLargeImpactSprite
                    : ArcherTowerVisual.IceSmallImpactSprite)
                : useLavaArcherArt
                    ? (CurrentStats.aoeRadius >= 1f
                        ? ArcherTowerVisual.LavaLargeImpactSprite
                        : ArcherTowerVisual.LavaSmallImpactSprite)
                    : useDarkArcherArt
                        ? null
                    : CurrentStats.skillSprite;
            Sprite[] projectileFrames = useIceArcherArt
                ? ArcherTowerVisual.IceArrowFrames
                : useLavaArcherArt
                    ? ArcherTowerVisual.LavaArrowFrames
                    : useDarkArcherArt ? ArcherTowerVisual.DarkArrowFrames : null;
            Sprite[] impactFrames = useIceArcherArt
                ? ArcherTowerVisual.IceImpactFrames
                : useLavaArcherArt
                    ? ArcherTowerVisual.LavaImpactFrames
                    : null;
            proj.InitForEnemy(
                target,
                CurrentStats.damage,
                CurrentStats.aoeRadius,
                CurrentStats.element,
                CurrentStats.elementPower,
                CurrentStats.elementDuration,
                CurrentStats.attackMotion,
                projectileSprite,
                impactSprite,
                projectileFrames,
                impactFrames
            );
        }

        private void PerformMeleeSlash(Enemy primaryTarget)
        {
            if (slashEffectPrefab != null)
            {
                Destroy(Instantiate(slashEffectPrefab, primaryTarget.transform.position, Quaternion.identity), 1f);
            }

            if (CurrentStats.aoeRadius > 0.05f)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(primaryTarget.transform.position, CurrentStats.aoeRadius);
                foreach (var hit in hits)
                {
                    if (hit.TryGetComponent<Enemy>(out var e) && e.IsAlive)
                    {
                        ApplyHit(e);
                    }
                }
            }
            else
            {
                ApplyHit(primaryTarget);
            }
        }

        protected virtual void ApplyHit(Enemy e)
        {
            e.TakeDamage(CurrentStats.damage);
            if (CurrentStats.element != ElementType.None)
            {
                ElementVfx.SpawnImpactBurst(e.transform.position, CurrentStats.element, 0.6f);
            }
            if (CurrentStats.element == ElementType.Fire) e.ApplyBurn(CurrentStats.elementPower, CurrentStats.elementDuration);
            else if (CurrentStats.element == ElementType.Ice) e.ApplySlow(CurrentStats.elementPower, CurrentStats.elementDuration);
            else if (CurrentStats.element == ElementType.Earth) e.ApplyStunOrArmorBreak(CurrentStats.elementPower, CurrentStats.elementDuration);
            else if (CurrentStats.element == ElementType.Dark) e.ApplyDarkMark(CurrentStats.elementPower, CurrentStats.elementDuration);
        }

        public bool CanUpgradeToLevel2() => CurrentLevel == 1 && Data != null;
        public bool CanUpgradeToLevel3() => CurrentLevel == 2 && Data != null && Data.level3Branches.Count > 0;
        public bool CanUpgradeToLevel4() => CurrentLevel == 3 && Data != null && Data.level4Variants.Count > 0;

        public bool TryUpgradeToLevel2()
        {
            if (!CanUpgradeToLevel2() || GameManager.Instance == null) return false;
            if (!GameManager.Instance.SpendGold(Data.level2.cost)) return false;

            CurrentLevel = 2;
            TotalInvestedGold += Data.level2.cost;
            ApplyStats(Data.level2);
            PlayTierUpEffect();
            SoundManager.Instance?.PlayUpgrade();
            return true;
        }

        public bool TryUpgradeToLevel3(ElementType element)
        {
            if (!CanUpgradeToLevel3() || GameManager.Instance == null) return false;
            TowerTierStats branch = Data.GetLevel3Branch(element);
            if (branch == null) return false;
            if (!GameManager.Instance.SpendGold(branch.cost)) return false;

            CurrentLevel = 3;
            TotalInvestedGold += branch.cost;
            ApplyStats(branch);
            PlayTierUpEffect();
            SoundManager.Instance?.PlayUpgrade();
            return true;
        }

        public bool TryUpgradeToLevel4(int variantIndex)
        {
            if (!CanUpgradeToLevel4() || GameManager.Instance == null) return false;
            TowerTierStats variant = Data.GetLevel4Variant(CurrentStats.element, variantIndex);
            if (variant == null || !GameManager.Instance.SpendGold(variant.cost)) return false;

            CurrentLevel = 4;
            TotalInvestedGold += variant.cost;
            ApplyStats(variant);
            PlayTierUpEffect();
            SoundManager.Instance?.PlayUpgrade();
            return true;
        }

        public int GetSellValue()
        {
            return CurrentStats != null && CurrentStats.sellRefund > 0
                ? CurrentStats.sellRefund
                : Mathf.RoundToInt(TotalInvestedGold * 0.7f);
        }

        public void Sell()
        {
            if (isSelling) return;
            isSelling = true;

            for (int i = activeDefenders.Count - 1; i >= 0; i--)
            {
                if (activeDefenders[i] != null) Destroy(activeDefenders[i].gameObject);
            }
            activeDefenders.Clear();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGold(GetSellValue());
            }

            if (animator != null) animator.enabled = false;
            if (archerVisual != null) archerVisual.enabled = false;
            if (rangeCircle != null) rangeCircle.enabled = false;
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            SoundManager.Instance?.PlaySell();
            StartCoroutine(SellAnimationRoutine());
        }

        private IEnumerator SellAnimationRoutine()
        {
            Sprite[] smokeFrames = GetSellSmokeFrames();
            if (smokeFrames == null)
            {
                if (OwnerSpot != null) OwnerSpot.ClearTower();
                Destroy(gameObject);
                yield break;
            }

            const float coverDuration = 0.56f;
            float smokeDuration = smokeFrames.Length / SellSmokeFramesPerSecond;
            Vector3 startPosition = transform.localPosition;
            Quaternion startRotation = transform.localRotation;
            float padDiameter = OwnerSpot != null ? OwnerSpot.BuildCircleDiameter : 0.9f;
            SpriteRenderer[] towerRenderers = GetComponentsInChildren<SpriteRenderer>(true);

            var smokeObject = new GameObject("TowerSellSmoke");
            smokeObject.transform.SetParent(transform, false);
            var smokeRenderer = smokeObject.AddComponent<SpriteRenderer>();
            smokeRenderer.sprite = smokeFrames[0];
            smokeRenderer.color = new Color(1f, 1f, 1f, 0.84f);
            smokeRenderer.sortingOrder = 40;
            smokeObject.transform.localScale = new Vector3(
                padDiameter * 2.3f / Mathf.Max(0.01f, smokeFrames[0].bounds.size.x),
                padDiameter * 2.2f / Mathf.Max(0.01f, smokeFrames[0].bounds.size.y),
                1f);

            float elapsed = 0f;
            bool hidden = false;
            while (elapsed < smokeDuration)
            {
                elapsed = Mathf.Min(smokeDuration, elapsed + Time.unscaledDeltaTime);
                float coverProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / coverDuration));
                int frame = Mathf.Min(
                    Mathf.FloorToInt(elapsed * SellSmokeFramesPerSecond),
                    smokeFrames.Length - 1);
                smokeRenderer.sprite = smokeFrames[frame];
                smokeObject.transform.localPosition = new Vector3(
                    0f,
                    padDiameter * Mathf.Lerp(-0.2f, 0.12f, coverProgress),
                    -0.01f);
                smokeObject.transform.localScale = new Vector3(
                    padDiameter * Mathf.Lerp(0.65f, 2.3f, coverProgress) / Mathf.Max(0.01f, smokeFrames[frame].bounds.size.x),
                    padDiameter * Mathf.Lerp(0.65f, 2.2f, coverProgress) / Mathf.Max(0.01f, smokeFrames[frame].bounds.size.y),
                    1f);

                if (elapsed < coverDuration)
                {
                    float shakeProgress = elapsed / coverDuration;
                    float shake = Mathf.Lerp(0.012f, 0.05f, shakeProgress) * (1f - shakeProgress * 0.62f);
                    transform.localPosition = startPosition + new Vector3(
                        Mathf.Sin(elapsed * 83f) * shake,
                        Mathf.Sin(elapsed * 117f + 0.7f) * shake * 0.45f,
                        0f);
                    transform.localRotation = startRotation *
                        Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 91f) * 2.2f * (1f - shakeProgress * 0.5f));
                }
                else if (!hidden)
                {
                    transform.localPosition = startPosition;
                    transform.localRotation = startRotation;
                    for (int i = 0; i < towerRenderers.Length; i++)
                    {
                        if (towerRenderers[i] != null)
                            towerRenderers[i].enabled = false;
                    }
                    hidden = true;
                }
                yield return null;
            }

            Destroy(smokeObject);
            if (OwnerSpot != null)
                OwnerSpot.ClearTower();
            Destroy(gameObject);
        }

        private static Sprite[] GetSellSmokeFrames()
        {
            if (sellSmokeFrames == null || sellSmokeFrames.Length != SellSmokeFrameCount)
                sellSmokeFrames = new Sprite[SellSmokeFrameCount];

            for (int i = 0; i < sellSmokeFrames.Length; i++)
            {
                if (sellSmokeFrames[i] != null) continue;

                Texture2D texture = Resources.Load<Texture2D>($"Effects/SmokeDust/smoke_{i:D2}");
                if (texture == null)
                {
                    Debug.LogError($"[Tower] Missing sell smoke frame: Effects/SmokeDust/smoke_{i:D2}");
                    return null;
                }

                sellSmokeFrames[i] = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }

            return sellSmokeFrames;
        }

        public bool IsPointInRange(Vector3 worldPos)
        {
            if (CurrentStats == null) return false;
            return Vector2.Distance(transform.position, worldPos) <= CurrentStats.range + 0.15f;
        }

        public bool SetRallyPoint(Vector3 worldPos)
        {
            if (!IsBarracksTower || CurrentStats == null) return false;

            Vector2 offset = (Vector2)(worldPos - transform.position);
            offset = Vector2.ClampMagnitude(offset, CurrentStats.range);
            rallyPoint = transform.position + new Vector3(offset.x, offset.y, 0f);
            hasCustomRallyPoint = true;

            for (int i = activeDefenders.Count - 1; i >= 0; i--)
            {
                if (activeDefenders[i] == null || !activeDefenders[i].IsAlive)
                {
                    activeDefenders.RemoveAt(i);
                    continue;
                }
                Vector3 slotOffset = GetDefenderSlotOffset(i, CurrentStats.defenderCount);
                activeDefenders[i].SetRallyPoint(rallyPoint + slotOffset, forceMove: true);
            }

            UpdateRallyFlagVisual(true);
            return true;
        }

        public void ShowRange(bool visible)
        {
            if (rangeCircle != null)
            {
                rangeCircle.enabled = visible;
                if (visible) UpdateRangeVisual();
            }
            if (rangeFill != null) rangeFill.enabled = visible;
            UpdateRallyFlagVisual(visible && IsBarracksTower);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRangeFillSprite()
        {
            rangeFillSprite = null;
        }

        private void CreateRangeFill()
        {
            if (rangeCircle == null) return;

            var fillObject = new GameObject("RangeFill");
            fillObject.transform.SetParent(transform, false);
            fillObject.transform.localPosition = Vector3.zero;
            rangeFill = fillObject.AddComponent<SpriteRenderer>();
            rangeFill.sprite = GetRangeFillSprite();
            rangeFill.color = new Color(0.48f, 1f, 0.56f, 0.42f);
            rangeFill.sortingLayerID = rangeCircle.sortingLayerID;
            rangeFill.sortingOrder = rangeCircle.sortingOrder;
            rangeFill.enabled = false;
        }

        private static Sprite GetRangeFillSprite()
        {
            if (rangeFillSprite != null) return rangeFillSprite;

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TowerRangeFill",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            // Reach the sprite edge so the fill meets the outline instead of leaving a clear gap.
            float radius = size * 0.5f;
            float edgeFade = size * 0.015f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01((radius - distance) / edgeFade);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * 0.45f));
                }
            }

            texture.Apply();
            rangeFillSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            rangeFillSprite.name = "TowerRangeFill";
            return rangeFillSprite;
        }

        private bool AllDefendersAtRallyPoint()
        {
            if (activeDefenders.Count == 0) return false;
            for (int i = 0; i < activeDefenders.Count; i++)
            {
                var d = activeDefenders[i];
                if (d != null && d.IsAlive && !d.IsAtRallyPoint) return false;
            }
            return true;
        }

        private void UpdateRallyFlagVisual(bool visible)
        {
            if (!visible)
            {
                if (rallyFlagRenderer != null) rallyFlagRenderer.enabled = false;
                return;
            }

            if (rallyFlagRenderer == null)
            {
                var flagGo = new GameObject("RallyFlag");
                flagGo.transform.SetParent(transform, false);
                rallyFlagRenderer = flagGo.AddComponent<SpriteRenderer>();
                rallyFlagRenderer.sprite = GetOrCreateFlagSprite();
                rallyFlagRenderer.sortingOrder = 40;
            }

            rallyFlagRenderer.enabled = true;
            rallyFlagRenderer.transform.position = rallyPoint;
        }

        private static Sprite GetOrCreateFlagSprite()
        {
            if (cachedFlagSprite != null) return cachedFlagSprite;
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = Color.clear;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Bóng đổ oval dưới chân cờ (tâm x=18, y=9)
            for (int y = 4; y <= 14; y++)
            {
                for (int x = 8; x <= 28; x++)
                {
                    float dx = (x - 18f) / 10f;
                    float dy = (y - 9f) / 4.5f;
                    float d = dx * dx + dy * dy;
                    if (d <= 1f) tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0.35f * (1f - d)));
                }
            }

            // Cột cờ viền nâu + lõi vàng sáng (x = 16..19, y = 9..54)
            Color poleDark = new Color(0.32f, 0.18f, 0.06f, 1f);
            Color poleLight = new Color(0.95f, 0.78f, 0.32f, 1f);
            for (int y = 9; y <= 53; y++)
            {
                tex.SetPixel(16, y, poleDark);
                tex.SetPixel(17, y, poleLight);
                tex.SetPixel(18, y, poleLight);
                tex.SetPixel(19, y, poleDark);
            }

            // Quả cầu vàng đỉnh cột cờ (tâm 17.5, 55, r=3.5)
            for (int y = 51; y <= 59; y++)
                for (int x = 14; x <= 22; x++)
                    if ((x - 17.5f) * (x - 17.5f) + (y - 55f) * (y - 55f) <= 11f)
                        tex.SetPixel(x, y, new Color(1f, 0.88f, 0.25f, 1f));

            // Lá cờ đuôi nheo gợn sóng màu đỏ rực + viền vàng/nâu (x = 20..56, y = 29..52)
            Color flagBorder = new Color(0.45f, 0.06f, 0.06f, 1f);
            Color flagRed = new Color(0.92f, 0.18f, 0.16f, 1f);
            Color flagHighlight = new Color(1f, 0.42f, 0.28f, 1f);
            Color flagGold = new Color(1f, 0.86f, 0.2f, 1f);

            for (int x = 20; x <= 55; x++)
            {
                float u = (x - 20f) / 35f; // 0..1
                float wave = Mathf.Sin(u * Mathf.PI * 1.6f) * 2.2f;
                int topY = Mathf.RoundToInt(52f - u * 4f + wave);
                int botY = Mathf.RoundToInt(30f + u * 3f + wave);
                int midY = (topY + botY) / 2;

                // Đuôi nheo hình chữ V ở cuối lá cờ
                if (x > 46 && Mathf.Abs((topY + botY) * 0.5f - midY) < (x - 46) * 0.8f) { }
                for (int y = botY; y <= topY; y++)
                {
                    if (x > 47 && Mathf.Abs(y - midY) < (x - 47) * 1.0f) continue; // cắt khuyết đuôi nheo

                    bool isBorder = y == botY || y == topY || x == 20 || x == 55;
                    Color c = isBorder ? flagBorder : (y > midY + 3 ? flagHighlight : flagRed);

                    // Biểu tượng chữ thập vàng ở giữa lá cờ (x ~ 31..35, y ~ midY)
                    if (!isBorder && ((x >= 30 && x <= 36 && Mathf.Abs(y - midY) <= 1) ||
                                      (y >= midY - 4 && y <= midY + 4 && Mathf.Abs(x - 33) <= 1)))
                    {
                        c = flagGold;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedFlagSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(18f / w, 9f / h), 64f);
            return cachedFlagSprite;
        }

        private void UpdateRangeVisual()
        {
            if (rangeCircle == null || CurrentStats == null) return;
            const int segments = 64;
            rangeCircle.useWorldSpace = false;
            rangeCircle.loop = true;
            rangeCircle.positionCount = segments;

            float r = CurrentStats.range * RangeDisplayScale;
            if (rangeFill != null)
                rangeFill.transform.localScale = Vector3.one * (r * 2f);
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                rangeCircle.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
            }
        }
    }
}
