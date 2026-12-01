using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>
    /// Mouse enemy controller supporting Ground/Flying lanes, Burn/Slow/Stun status effects,
    /// KnightDefender combat blocking, and Walk / Attack / Hit / Die animations.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Enemy : CombatEntity
    {
        private const float StageMovementSpeedScale = 0.8f;
        // Giữ quái gần đường đi chính khi giao chiến với KnightDefender.
        private const float MaxPathLeash = 0.6f;
        // Nếu sprite quái mặc định nhìn sang PHẢI, set false. Mặc định true (nhìn sang trái).
        [Header("Sprite Direction")]
        [SerializeField] private bool defaultFacingLeft = true;
        private static readonly List<Enemy> activeEnemies = new List<Enemy>();
        public static IReadOnlyList<Enemy> ActiveEnemies => activeEnemies;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            activeEnemies.Clear();
        }

        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
        private static readonly int AnimAttackState = Animator.StringToHash("Attack");
        private static readonly int AnimAttackTrigger = Animator.StringToHash("Attack");
        private static readonly int AnimAttackType = Animator.StringToHash("AttackType");
        private static readonly int AnimThrustState = Animator.StringToHash("Thrust");
        private static readonly int AnimHitTrigger = Animator.StringToHash("Hit");
        private static readonly int AnimDieTrigger = Animator.StringToHash("Die");

        [Header("Enemy References")]
        [SerializeField] private Transform attackOrigin;

        public EnemyData Data { get; private set; }
        public bool IsFlying => Data != null && Data.isFlying;
        public float RemainingPathDistance { get; private set; }
        public KnightDefender CurrentBlocker { get; private set; }
        private float campaignSpeedScale = 1f;
        private float campaignDamageScale = 1f;
        private float campaignArmorScale = 1f;
        private int scaledGoldReward;
        private float bossSkillCooldown;
        private float bossSpeedMultiplier = 1f;
        private float bossArmorBonus = 1f;
        private float bossBuffTimer;
        private float currentBossSkillInterval;
        private int ScaledBaseDamage => Data != null
            ? Mathf.Max(1, Mathf.RoundToInt(Data.damageToBase * campaignDamageScale))
            : 1;

        private IReadOnlyList<Vector3> pathPoints;
        private int waypointIndex;
        private Vector3 baseTargetPos;
        private bool isAttackingBase;
        private float attackCooldown;
        private float fallbackAttackDelay = 0.2f;
        private bool waitingForAttackEvent;
        private float lastHitAnimTime = -10f;
        private const float HitAnimThrottle = 0.35f;

        // Status effects
        private float burnDps;
        private float burnTimer;
        private float poisonDps;
        private float poisonTimer;
        private float slowMultiplier = 1f;
        private float slowTimer;
        private float darkTimer;
        private float stunTimer;
        private float armorBreakPercent;
        private float armorBreakTimer;
        private float vfxTickTimer;
        private GameObject stunStarsGo;

        protected override void Awake()
        {
            base.Awake();
            if (attackOrigin == null) attackOrigin = transform;
        }

        private void OnEnable()
        {
            if (!activeEnemies.Contains(this))
                activeEnemies.Add(this);
        }

        private void OnDisable()
        {
            activeEnemies.Remove(this);
        }

        public virtual void Initialize(EnemyData data, PathManager.Lane lane, float hpMultiplier = 1f)
        {
            darkTimer = 0f;
            Data = data;
            defaultFacingLeft = data.defaultFacingLeft;
            var campaignLevel = CampaignConfig.GetLevelInfo(CampaignConfig.SelectedLevel);
            campaignSpeedScale = campaignLevel.enemySpeedScale;
            campaignDamageScale = campaignLevel.enemyDamageScale;
            campaignArmorScale = 1f + (campaignLevel.levelNumber - 1) * 0.01f;
            scaledGoldReward = Mathf.Max(1, Mathf.RoundToInt(data.goldReward * (1f + (campaignLevel.levelNumber - 1) * 0.008f)));
            currentBossSkillInterval = Mathf.Max(4f, data.bossSkillInterval * (1f - (campaignLevel.levelNumber - 1) * 0.0035f));
            bossSkillCooldown = data.isBoss ? Mathf.Max(1.5f, currentBossSkillInterval * 0.25f) : 0f;
            InitHealth(data.maxHP * hpMultiplier);

            if (spriteRenderer != null)
            {
                if (data.defaultSprite != null) spriteRenderer.sprite = data.defaultSprite;
                spriteRenderer.sortingOrder = data.isFlying ? 25 : 15;
            }

            if (animator != null && data.animatorController != null)
            {
                animator.runtimeAnimatorController = data.animatorController;
            }

            transform.localScale = Vector3.one * Mathf.Max(0.1f, data.visualScale);

            pathPoints = lane != null ? lane.GetPoints() : null;
            waypointIndex = 0;

            if (pathPoints != null && pathPoints.Count > 0)
            {
                transform.position = pathPoints[0];
                baseTargetPos = pathPoints[pathPoints.Count - 1];
                RemainingPathDistance = lane.GetTotalLength();
            }

            UpdateHealthBar();
        }

        public void AssignBlocker(KnightDefender blocker)
        {
            CurrentBlocker = blocker;
        }

        public void ClearBlocker(KnightDefender blocker)
        {
            if (CurrentBlocker == blocker)
                CurrentBlocker = null;
        }

        private void Update()
        {
            if (!IsAlive || Data == null) return;
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Victory ||
                 GameManager.Instance.CurrentState == GameState.Defeat))
            {
                return;
            }

            UpdateStatusEffects();

            if (Data.isBoss)
            {
                UpdateBossSkill();
                if (bossBuffTimer > 0f)
                {
                    bossBuffTimer -= Time.deltaTime;
                    if (bossBuffTimer <= 0f)
                    {
                        bossSpeedMultiplier = 1f;
                        bossArmorBonus = 1f;
                    }
                }
            }

            if (stunTimer > 0f)
            {
                SetMovingAnim(false);
                return;
            }

            if (CurrentBlocker != null && CurrentBlocker.IsAlive)
            {
                UpdateBlockerCombat();
                return;
            }
            CurrentBlocker = null;

            if (isAttackingBase)
            {
                UpdateBaseAttack();
            }
            else
            {
                MoveAlongPath();
            }
        }

        private void UpdateStatusEffects()
        {
            if (burnTimer > 0f)
            {
                burnTimer -= Time.deltaTime;
                TakeDamage(burnDps * Time.deltaTime, ignoreArmor: true, playHitAnim: false);
                if (!IsAlive) return;
            }

            if (poisonTimer > 0f)
            {
                poisonTimer -= Time.deltaTime;
                TakeDamage(poisonDps * Time.deltaTime, ignoreArmor: true, playHitAnim: false);
                if (!IsAlive) return;
            }

            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowMultiplier = 1f;
            }

            if (darkTimer > 0f)
                darkTimer -= Time.deltaTime;

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                if (stunStarsGo == null) stunStarsGo = ElementVfx.CreateStunStars(transform);
                stunStarsGo.SetActive(true);
                ElementVfx.AnimateStunStars(stunStarsGo, Time.time);
            }
            else if (stunStarsGo != null && stunStarsGo.activeSelf)
            {
                stunStarsGo.SetActive(false);
            }

            if (armorBreakTimer > 0f)
            {
                armorBreakTimer -= Time.deltaTime;
                if (armorBreakTimer <= 0f) armorBreakPercent = 0f;
            }

            // Periodic elemental particles (fire embers, ice glints, poison bubbles)
            if (burnTimer > 0f || poisonTimer > 0f || slowTimer > 0f || darkTimer > 0f)
            {
                vfxTickTimer -= Time.deltaTime;
                if (vfxTickTimer <= 0f)
                {
                    vfxTickTimer = 0.35f;
                    if (burnTimer > 0f) ElementVfx.SpawnStatusTick(transform.position, ElementType.Fire);
                    if (poisonTimer > 0f) ElementVfx.SpawnStatusTick(transform.position, ElementType.Earth);
                    if (slowTimer > 0f) ElementVfx.SpawnStatusTick(transform.position, ElementType.Ice);
                    if (darkTimer > 0f) ElementVfx.SpawnStatusTick(transform.position, ElementType.Dark);
                }
            }

            if (spriteRenderer != null)
            {
                if (stunTimer > 0f) spriteRenderer.color = new Color(0.92f, 0.84f, 0.52f, 1f);
                else if (poisonTimer > 0f) spriteRenderer.color = new Color(0.55f, 1f, 0.52f, 1f);
                else if (darkTimer > 0f) spriteRenderer.color = new Color(0.76f, 0.55f, 0.94f, 1f);
                else if (slowTimer > 0f) spriteRenderer.color = new Color(0.5f, 0.85f, 1f, 1f);
                else if (burnTimer > 0f) spriteRenderer.color = new Color(1f, 0.55f, 0.35f, 1f);
                else spriteRenderer.color = baseColor;
            }
        }

        private void UpdateBlockerCombat()
        {
            if (spriteRenderer != null && CurrentBlocker != null &&
                Mathf.Abs(CurrentBlocker.transform.position.x - transform.position.x) > 0.02f)
            {
                bool blockerOnRight = CurrentBlocker.transform.position.x > transform.position.x;
                spriteRenderer.flipX = defaultFacingLeft ? blockerOnRight : !blockerOnRight;
            }

            // Quái bay luôn áp sát knight khi bị block (không treo ở tầm bắn trên cao).
            bool isRangedAttacker = Data.attackMotion != AttackMotionType.Slash && !IsFlying;
            if (isRangedAttacker)
            {
                if (Vector2.Distance(transform.position, CurrentBlocker.transform.position) > Data.attackRange)
                {
                    SetMovingAnim(false);
                    return;
                }
            }
            else
            {
                Vector3 attackPosition = CurrentBlocker.GetEnemyAttackPosition(this);
                if (Vector2.Distance(transform.position, attackPosition) > 0.08f)
                {
                    SetMovingAnim(true);
                    float speed = Data.moveSpeed * campaignSpeedScale * bossSpeedMultiplier * slowMultiplier * StageMovementSpeedScale;
                    transform.position = Vector3.MoveTowards(transform.position, attackPosition, speed * Time.deltaTime);
                    ClampNearPath();
                    return;
                }
            }

            SetMovingAnim(false);
            attackCooldown -= Time.deltaTime;
            if (attackCooldown <= 0f)
            {
                PlayAttackSound();
                if (animator != null && animator.runtimeAnimatorController != null)
                    PlayAttackAnimation();

                if (Data.showProjectileWhenAttackingBlocker && Data.enemyProjectilePrefab != null)
                {
                    Projectile projectile = Instantiate(
                        Data.enemyProjectilePrefab, attackOrigin.position, Quaternion.identity);
                    projectile.InitVisualOnly(CurrentBlocker.transform.position, Data.attackMotion);
                }

                float defenderDamage = Mathf.Max(8f, ScaledBaseDamage * 12f);
                CurrentBlocker.TakeDamage(defenderDamage);
                attackCooldown = Mathf.Max(0.4f, Data.attackInterval);
            }

            ClampNearPath();
        }

        // Không cho quái rời quá xa đường đi chính (tính theo đoạn gần nhất trên path).
        private void ClampNearPath()
        {
            // Quái bay cần bay xuống áp sát knight → không leash về lane bay trên cao.
            if (IsFlying) return;
            if (pathPoints == null || pathPoints.Count < 2) return;

            Vector3 nearest = pathPoints[0];
            float bestSqr = float.MaxValue;
            for (int i = 0; i < pathPoints.Count - 1; i++)
            {
                Vector3 a = pathPoints[i];
                Vector3 b = pathPoints[i + 1];
                Vector3 ab = b - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.0001f
                    ? Mathf.Clamp01(Vector3.Dot(transform.position - a, ab) / lenSqr)
                    : 0f;
                Vector3 proj = a + ab * t;
                float dsqr = (transform.position - proj).sqrMagnitude;
                if (dsqr < bestSqr)
                {
                    bestSqr = dsqr;
                    nearest = proj;
                }
            }

            if (bestSqr > MaxPathLeash * MaxPathLeash)
            {
                Vector3 dir = (transform.position - nearest).normalized;
                transform.position = nearest + dir * MaxPathLeash;
            }
        }

        private void MoveAlongPath()
        {
            if (pathPoints == null || pathPoints.Count == 0) return;

            if (!Data.despawnOnReachBase && Vector3.Distance(transform.position, baseTargetPos) <= Data.attackRange)
            {
                EnterBaseAttackMode();
                return;
            }

            if (waypointIndex >= pathPoints.Count)
            {
                HandleReachedEnd();
                return;
            }

            SetMovingAnim(true);

            Vector3 target = pathPoints[waypointIndex];
            float speed = Data.moveSpeed * campaignSpeedScale * bossSpeedMultiplier * slowMultiplier * StageMovementSpeedScale;
            float step = speed * Time.deltaTime;

            Vector3 prevPos = transform.position;
            transform.position = Vector3.MoveTowards(prevPos, target, step);

            float moved = Vector3.Distance(prevPos, transform.position);
            RemainingPathDistance = Mathf.Max(0f, RemainingPathDistance - moved);

            if (spriteRenderer != null && Mathf.Abs(target.x - prevPos.x) > 0.02f)
            {
                // defaultFacingLeft=true  → sprite mặc định nhìn trái → khi đi phải cần flip
                // defaultFacingLeft=false → sprite mặc định nhìn phải → khi đi trái mới flip
                bool movingRight = target.x > prevPos.x;
                spriteRenderer.flipX = defaultFacingLeft ? movingRight : !movingRight;
            }

            if (Vector3.Distance(transform.position, target) <= 0.05f)
            {
                waypointIndex++;
                if (waypointIndex >= pathPoints.Count)
                {
                    HandleReachedEnd();
                }
            }
        }

        private void HandleReachedEnd()
        {
            if (Data.despawnOnReachBase)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.DamageBase(ScaledBaseDamage);
                }
                IsAlive = false;
                Destroy(gameObject);
            }
            else
            {
                EnterBaseAttackMode();
            }
        }

        private void EnterBaseAttackMode()
        {
            isAttackingBase = true;
            RemainingPathDistance = 0f;
            SetMovingAnim(false);
            attackCooldown = 0.1f;
        }

        private void UpdateBaseAttack()
        {
            if (spriteRenderer != null && Mathf.Abs(baseTargetPos.x - transform.position.x) > 0.02f)
            {
                bool targetOnRight = baseTargetPos.x > transform.position.x;
                spriteRenderer.flipX = defaultFacingLeft ? targetOnRight : !targetOnRight;
            }

            attackCooldown -= Time.deltaTime;
            if (attackCooldown <= 0f)
            {
                TriggerBaseAttack();
                attackCooldown = Mathf.Max(0.3f, Data.attackInterval);
            }
        }

        private void TriggerBaseAttack()
        {
            PlayAttackSound();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                PlayAttackAnimation();

                waitingForAttackEvent = true;
                CancelInvoke(nameof(FallbackDealBaseDamage));
                Invoke(nameof(FallbackDealBaseDamage), fallbackAttackDelay);
            }
            else
            {
                ExecuteBaseAttack();
            }
        }

        private void PlayAttackAnimation()
        {
            if (IsAttackAnimationActive())
                return;

            bool useThrust = Data.randomizeMeleeAttackAnimation &&
                Random.value < 0.5f &&
                animator.HasState(0, AnimThrustState);

            animator.SetInteger(AnimAttackType, (int)Data.attackMotion);
            int attackState = useThrust ? AnimThrustState : AnimAttackState;
            if (animator.HasState(0, attackState))
            {
                animator.Play(attackState, 0, 0f);
                return;
            }

            animator.SetTrigger(AnimAttackTrigger);
        }

        private bool IsAttackAnimationActive()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return false;

            AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
            if (IsAttackState(currentState))
                return true;

            return animator.IsInTransition(0) &&
                IsAttackState(animator.GetNextAnimatorStateInfo(0));
        }

        private static bool IsAttackState(AnimatorStateInfo state)
        {
            return state.shortNameHash == AnimAttackState ||
                state.shortNameHash == AnimThrustState;
        }

        public void OnEnemyAttackAnimationRelease()
        {
            if (!waitingForAttackEvent || !IsAlive) return;
            waitingForAttackEvent = false;
            CancelInvoke(nameof(FallbackDealBaseDamage));
            ExecuteBaseAttack();
        }

        private void FallbackDealBaseDamage()
        {
            if (!waitingForAttackEvent || !IsAlive) return;
            waitingForAttackEvent = false;
            ExecuteBaseAttack();
        }

        private void ExecuteBaseAttack()
        {
            if ((Data.attackMotion == AttackMotionType.Shoot || Data.attackMotion == AttackMotionType.Throw)
                && Data.enemyProjectilePrefab != null)
            {
                Projectile proj = Instantiate(Data.enemyProjectilePrefab, attackOrigin.position, Quaternion.identity);
                proj.InitForBase(baseTargetPos, ScaledBaseDamage, Data.attackMotion);
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.DamageBase(ScaledBaseDamage);
            }
        }

        private void PlayAttackSound()
        {
            if (Data == null) return;
            switch (Data.attackMotion)
            {
                case AttackMotionType.Slash:
                    SoundManager.Instance?.PlaySlash();
                    break;
                case AttackMotionType.Throw:
                    SoundManager.Instance?.PlayThrowStone();
                    break;
                case AttackMotionType.Shoot:
                    if (Data.enemyProjectilePrefab != null && Data.enemyProjectilePrefab.name.Contains("Orb"))
                        SoundManager.Instance?.PlayShootMage();
                    else
                        SoundManager.Instance?.PlayShootArrow();
                    break;
            }
        }

        protected override float GetEffectiveArmor()
        {
            return Data != null ? Data.armor * campaignArmorScale * bossArmorBonus * (1f - armorBreakPercent) : 0f;
        }

        protected override void OnDamaged(float finalDamage, bool playHitAnim)
        {
            // Boss impact sheets contain a standalone flash effect, not character frames.
            // Playing that clip on the boss SpriteRenderer replaces the boss sprite with a burst,
            // making it look like the boss repeatedly vanishes and flashes when attacked.
            if ((Data == null || !Data.isBoss) &&
                playHitAnim &&
                animator != null &&
                animator.runtimeAnimatorController != null &&
                !IsAttackAnimationActive() &&
                Time.time - lastHitAnimTime >= HitAnimThrottle)
            {
                lastHitAnimTime = Time.time;
                animator.SetTrigger(AnimHitTrigger);
            }
        }

        public void ApplyBurn(float dps, float duration)
        {
            burnDps = Mathf.Max(burnDps, dps);
            burnTimer = Mathf.Max(burnTimer, duration);
        }

        public void ApplySlow(float slowPercent, float duration)
        {
            float clamped = Mathf.Clamp(slowPercent, 0.05f, 0.85f);
            slowMultiplier = Mathf.Min(slowMultiplier, 1f - clamped);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyStunOrArmorBreak(float power, float duration)
        {
            float clampedPower = Mathf.Clamp01(power);
            armorBreakPercent = Mathf.Max(armorBreakPercent, clampedPower);
            armorBreakTimer = Mathf.Max(armorBreakTimer, duration * 2f);

            // Đất: gây choáng + gây độc theo thời gian
            float dps = Mathf.Max(8f, clampedPower * 28f);
            poisonDps = Mathf.Max(poisonDps, dps);
            poisonTimer = Mathf.Max(poisonTimer, Mathf.Max(3f, duration * 2.5f));

            if (Random.value <= clampedPower)
            {
                stunTimer = Mathf.Max(stunTimer, duration);
            }
        }

        public void ApplyDarkMark(float power, float duration)
        {
            float clampedPower = Mathf.Clamp01(power);
            armorBreakPercent = Mathf.Max(armorBreakPercent, clampedPower);
            armorBreakTimer = Mathf.Max(armorBreakTimer, duration * 2f);
            darkTimer = Mathf.Max(darkTimer, Mathf.Max(0.35f, duration * 2f));

            if (Random.value <= clampedPower)
                stunTimer = Mathf.Max(stunTimer, duration);
        }

        protected override void Die()
        {
            if (!IsAlive) return;
            base.Die();

            CurrentBlocker = null;
            if (stunStarsGo != null) stunStarsGo.SetActive(false);
            activeEnemies.Remove(this);

            if (GameManager.Instance != null && Data != null)
            {
                GameManager.Instance.AddGold(scaledGoldReward);
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(AnimDieTrigger);
                Destroy(gameObject, Data != null && Data.isBoss ? 0.95f : 0.7f);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void UpdateBossSkill()
        {
            bossSkillCooldown -= Time.deltaTime;
            if (bossSkillCooldown > 0f) return;

            bossSkillCooldown = Mathf.Max(3f, currentBossSkillInterval);
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetTrigger("Skill");

            switch (Data.bossSkill)
            {
                case BossSkillType.RatKingRally:
                    foreach (Enemy enemy in activeEnemies)
                    {
                        if (enemy != null && enemy.IsAlive && enemy.Data != null && !enemy.Data.isBoss)
                            enemy.ApplyBossRally(2.5f, 1.35f);
                    }
                    ApplyBossRally(2.5f, 1.35f);
                    break;
                case BossSkillType.ArcaneBlast:
                    StartCoroutine(DealBossSkillDamage(0.5f, Mathf.Max(1, ScaledBaseDamage * 2), 1));
                    break;
                case BossSkillType.PlagueBurst:
                    StartCoroutine(DealBossSkillDamage(0.7f, Mathf.Max(1, ScaledBaseDamage), 2));
                    break;
                case BossSkillType.SteelCharge:
                    bossSpeedMultiplier = 1.7f;
                    bossArmorBonus = 2f;
                    bossBuffTimer = 2.5f;
                    break;
            }
        }

        private void ApplyBossRally(float duration, float speedMultiplier)
        {
            bossSpeedMultiplier = Mathf.Max(bossSpeedMultiplier, speedMultiplier);
            bossBuffTimer = Mathf.Max(bossBuffTimer, duration);
        }

        private System.Collections.IEnumerator DealBossSkillDamage(float delay, int damagePerTick, int ticks)
        {
            yield return new WaitForSeconds(delay);
            for (int tick = 0; tick < ticks && IsAlive; tick++)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.DamageBase(damagePerTick);
                if (tick + 1 < ticks)
                    yield return new WaitForSeconds(0.9f);
            }
        }

        private void SetMovingAnim(bool moving)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(AnimIsMoving, moving);
            }
        }
    }
}
