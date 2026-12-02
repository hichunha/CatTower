using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    /// <summary>
    /// Melee defender spawned by KnightDog barracks towers.
    /// Blocks ground mice on the road, slashes them, plays Hit/Death animations, and respawns.
    /// </summary>
    public class KnightDefender : MonoBehaviour
    {
        private const int MaxBlockedEnemies = 5;
        private const float FlyingAggroRadius = 4.5f;
        private static readonly int AnimAttackTrigger = Animator.StringToHash("Attack");
        private static readonly int AnimHitTrigger = Animator.StringToHash("Hit");
        private static readonly int AnimDieTrigger = Animator.StringToHash("Die");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Image hpFillImage;
        [SerializeField] private GameObject hpBarRoot;
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float engageRange = 0.75f;
        [SerializeField] private float aggroRadius = 2.5f;
        [SerializeField] private float hitAnimCooldown = 0.35f;

        public bool IsAlive { get; private set; } = true;
        public bool IsAtRallyPoint => Vector2.Distance(transform.position, rallyPoint) <= 0.25f;

        private Tower ownerTower;
        private TowerTierStats stats;
        private Vector3 rallyPoint;
        private float currentHP;
        private float attackCooldown;
        private float lastHitAnimTime = -10f;
        private readonly List<Enemy> blockedEnemies = new List<Enemy>(MaxBlockedEnemies);
        private readonly Dictionary<Enemy, int> blockedEnemySlots = new Dictionary<Enemy, int>(MaxBlockedEnemies);
        private readonly List<Enemy> flyingAttackers = new List<Enemy>(MaxBlockedEnemies);
        private Action<KnightDefender> onDiedCallback;
        private float manualMoveTimer;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void Initialize(Tower owner, TowerTierStats tierStats, Vector3 rallyPos, Action<KnightDefender> onDied)
        {
            ownerTower = owner;
            stats = tierStats;
            rallyPoint = rallyPos;
            onDiedCallback = onDied;
            currentHP = Mathf.Max(20f, tierStats.defenderMaxHP);
            IsAlive = true;

            if (spriteRenderer != null)
            {
                if (tierStats.idleSprite != null) spriteRenderer.sprite = tierStats.idleSprite;
                UpdateSpriteSortingOrder();
            }

            if (animator != null && tierStats.animatorOverride != null)
            {
                animator.runtimeAnimatorController = tierStats.animatorOverride;
            }

            UpdateHealthBar();
        }

        public void RefreshStats(TowerTierStats tierStats, Vector3 rallyPos)
        {
            stats = tierStats;
            rallyPoint = rallyPos;
            currentHP = Mathf.Max(20f, tierStats.defenderMaxHP);

            if (spriteRenderer != null && tierStats.idleSprite != null)
                spriteRenderer.sprite = tierStats.idleSprite;

            if (animator != null && tierStats.animatorOverride != null)
                animator.runtimeAnimatorController = tierStats.animatorOverride;

            UpdateHealthBar();
        }

        public void SetRallyPoint(Vector3 newRallyPos, bool forceMove = false)
        {
            rallyPoint = newRallyPos;
            if (forceMove)
            {
                ReleaseBlockedEnemies();
                manualMoveTimer = 1.25f;
            }
        }

        private void Update()
        {
            if (!IsAlive || stats == null) return;
            UpdateSpriteSortingOrder();
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentState == GameState.Victory ||
                 GameManager.Instance.CurrentState == GameState.Defeat))
            {
                return;
            }

            attackCooldown -= Time.deltaTime;

            if (manualMoveTimer > 0f)
            {
                manualMoveTimer -= Time.deltaTime;
                if (Vector2.Distance(transform.position, rallyPoint) > 0.1f)
                {
                    FaceTarget(rallyPoint);
                    transform.position = Vector3.MoveTowards(transform.position, rallyPoint, moveSpeed * 1.25f * Time.deltaTime);
                    return;
                }
                manualMoveTimer = 0f;
            }

            UpdateFlyingAttackers();
            RemoveInvalidBlockedEnemies();
            while (blockedEnemies.Count < MaxBlockedEnemies)
            {
                Enemy enemy = FindEnemyToBlock();
                if (enemy == null) break;
                blockedEnemies.Add(enemy);
                blockedEnemySlots[enemy] = FindFreeEnemySlot();
                enemy.AssignBlocker(this);
            }

            Enemy blockedEnemy = blockedEnemies.Count > 0 ? blockedEnemies[0] : null;
            if (blockedEnemy != null)
            {
                bool targetFlying = blockedEnemy.Data != null && blockedEnemy.Data.isFlying;

                Enemy moveTarget = blockedEnemy;

                float dist = Vector2.Distance(transform.position, blockedEnemy.transform.position);
                // Quái bay: xét khoảng cách NGANG để knight luôn chém tới dù chênh Y.
                float atkDist = targetFlying
                    ? Mathf.Abs(blockedEnemy.transform.position.x - transform.position.x)
                    : dist;

                if (moveTarget != null)
                {
                    float moveAtkDist = Mathf.Abs(moveTarget.transform.position.x - transform.position.x);
                    if (moveTarget.IsFlying)
                    {
                        if (moveAtkDist > engageRange)
                        {
                            float direction = moveTarget.transform.position.x > transform.position.x ? 1f : -1f;
                            Vector3 fightPos = new Vector3(
                                moveTarget.transform.position.x - direction * engageRange * 0.75f,
                                rallyPoint.y,
                                transform.position.z);
                            transform.position = Vector3.MoveTowards(
                                transform.position, fightPos, moveSpeed * Time.deltaTime);
                        }
                    }
                    else
                    {
                        Vector3 fightPos = moveTarget.transform.position + Vector3.left * 0.45f;
                        float moveDist = Vector2.Distance(transform.position, moveTarget.transform.position);
                        float moveStop = moveTarget.Data != null
                            ? Mathf.Min(engageRange, moveTarget.EffectiveAttackRange)
                            : engageRange;
                        if (moveDist > moveStop && moveAtkDist > engageRange)
                        {
                            transform.position = Vector3.MoveTowards(transform.position, fightPos, moveSpeed * Time.deltaTime);
                        }
                    }
                }

                FaceTarget(blockedEnemy.transform.position);

                if (atkDist <= engageRange + 0.2f && attackCooldown <= 0f)
                {
                    PerformSlash(blockedEnemy);
                    attackCooldown = 1f / Mathf.Max(0.2f, stats.fireRate);
                }
            }
            else
            {
                if (Vector2.Distance(transform.position, rallyPoint) > 0.08f)
                {
                    FaceTarget(rallyPoint);
                    transform.position = Vector3.MoveTowards(transform.position, rallyPoint, moveSpeed * Time.deltaTime);
                }
                else
                {
                    // Slowly regenerate HP while resting
                    currentHP = Mathf.Min(stats.defenderMaxHP, currentHP + 8f * Time.deltaTime);
                    UpdateHealthBar();
                }
            }
        }

        public Vector3 GetEnemyAttackPosition(Enemy enemy)
        {
            int slot = enemy != null && blockedEnemySlots.TryGetValue(enemy, out int assignedSlot)
                ? assignedSlot
                : 0;
            float angle = Mathf.PI * 2f * slot / MaxBlockedEnemies;
            float attackRange = enemy != null && enemy.Data != null ? enemy.EffectiveAttackRange : 0.45f;
            float maxRadius = enemy != null && enemy.Data != null &&
                enemy.Data.attackMotion != AttackMotionType.Slash
                ? Mathf.Max(0.05f, engageRange - 0.1f)
                : 0.72f;
            float radius = Mathf.Min(maxRadius, Mathf.Max(0.55f, attackRange * 1.2f));
            return transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
        }

        private int FindFreeEnemySlot()
        {
            for (int slot = 0; slot < MaxBlockedEnemies; slot++)
            {
                bool occupied = false;
                foreach (int assigned in blockedEnemySlots.Values)
                {
                    if (assigned != slot) continue;
                    occupied = true;
                    break;
                }
                if (!occupied) return slot;
            }
            return 0;
        }

        private void UpdateSpriteSortingOrder()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingOrder = 16 + Mathf.RoundToInt(-transform.position.y * 10f);
        }

        private void RemoveInvalidBlockedEnemies()
        {
            for (int i = blockedEnemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = blockedEnemies[i];
                if (enemy != null && !enemy.IsFlying && enemy.IsAlive && enemy.CurrentBlocker == this &&
                    GetTargetDistance(rallyPoint, enemy) <= GetAggroRadius(enemy) * 1.4f)
                {
                    continue;
                }

                if (enemy != null) enemy.ClearBlocker(this);
                if (enemy != null) blockedEnemySlots.Remove(enemy);
                blockedEnemies.RemoveAt(i);
            }
        }

        private void UpdateFlyingAttackers()
        {
            for (int i = flyingAttackers.Count - 1; i >= 0; i--)
            {
                Enemy enemy = flyingAttackers[i];
                if (enemy != null && enemy.IsFlying && enemy.IsAlive && enemy.CurrentBlocker == this &&
                    GetTargetDistance(rallyPoint, enemy) <= FlyingAggroRadius * 1.4f)
                    continue;

                if (enemy != null) enemy.ClearBlocker(this);
                flyingAttackers.RemoveAt(i);
            }

            var enemies = Enemy.ActiveEnemies;
            for (int i = 0; i < enemies.Count && flyingAttackers.Count < MaxBlockedEnemies; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || !enemy.IsFlying || flyingAttackers.Contains(enemy))
                    continue;
                if (enemy.CurrentBlocker != null && enemy.CurrentBlocker != this)
                    continue;
                if (GetTargetDistance(rallyPoint, enemy) > FlyingAggroRadius)
                    continue;

                // Register the defender as the flyer's target without adding it to
                // the defender's ground-enemy attack list.
                flyingAttackers.Add(enemy);
                enemy.AssignBlocker(this);
            }
        }

        private Enemy FindEnemyToBlock()
        {
            var enemies = Enemy.ActiveEnemies;
            Enemy best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (e == null || !e.IsAlive || blockedEnemies.Contains(e)) continue;
                // Knight defenders only engage ground enemies; flyers are handled by towers.
                if (e.IsFlying) continue;
                if (e.CurrentBlocker != null && e.CurrentBlocker != this) continue;

                // Ranged enemies must keep walking until this defender is within firing range.
                // This is especially important for flyers, whose aggro radius is wider than
                // their horizontal attack range.
                if (e.Data != null && e.Data.attackMotion != AttackMotionType.Slash &&
                    GetTargetDistance(transform.position, e) > e.EffectiveAttackRange)
                    continue;

                float d = GetTargetDistance(rallyPoint, e);
                if (d <= GetAggroRadius(e) && d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }

            return best;
        }

        // Quái bay ở lane cao: chỉ xét khoảng cách ngang để knight còn bắt được.
        private static float GetTargetDistance(Vector3 from, Enemy target)
        {
            if (target != null && target.IsFlying)
                return Mathf.Abs(target.transform.position.x - from.x);
            return Vector2.Distance(from, target.transform.position);
        }

        private float GetAggroRadius(Enemy enemy)
        {
            return enemy.IsFlying ? Mathf.Max(aggroRadius, FlyingAggroRadius) : aggroRadius;
        }

        private void PerformSlash(Enemy target)
        {
            if (target == null || target.IsFlying || !target.IsAlive) return;

            SoundManager.Instance?.PlaySlash();
            GetComponent<PowerUpGuardianVisual>()?.PlayAttack();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(AnimAttackTrigger);
            }

            target.TakeDamage(stats.damage);

            if (stats.element != ElementType.None)
            {
                ElementVfx.SpawnImpactBurst(target.transform.position, stats.element, 0.6f);
            }

            if (stats.element == ElementType.Fire) target.ApplyBurn(stats.elementPower, stats.elementDuration);
            else if (stats.element == ElementType.Ice) target.ApplySlow(stats.elementPower, stats.elementDuration);
            else if (stats.element == ElementType.Earth) target.ApplyStunOrArmorBreak(stats.elementPower, stats.elementDuration);
        }

        public void TakeDamage(float rawDamage)
        {
            if (!IsAlive || stats == null) return;
            SoundManager.Instance?.PlayUnitHit();
            GetComponent<PowerUpGuardianVisual>()?.PlayHit();

            float dmg = Mathf.Max(1f, rawDamage - stats.defenderArmor);
            currentHP -= dmg;
            UpdateHealthBar();

            if (currentHP <= 0f)
            {
                Die();
                return;
            }

            if (animator != null && animator.runtimeAnimatorController != null && Time.time - lastHitAnimTime >= hitAnimCooldown)
            {
                lastHitAnimTime = Time.time;
                animator.SetTrigger(AnimHitTrigger);
            }
        }

        private void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;
            ReleaseBlockedEnemies();
            if (hpBarRoot != null) hpBarRoot.SetActive(false);

            onDiedCallback?.Invoke(this);
            SoundManager.Instance?.PlayEnemyDeath();

            var guardianVisual = GetComponent<PowerUpGuardianVisual>();
            if (guardianVisual != null)
            {
                guardianVisual.PlayDeath();
                Destroy(gameObject, 0.6f);
                return;
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(AnimDieTrigger);
                Destroy(gameObject, 0.7f);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void ReleaseBlockedEnemies()
        {
            foreach (Enemy enemy in blockedEnemies)
            {
                if (enemy != null) enemy.ClearBlocker(this);
            }
            blockedEnemies.Clear();
            blockedEnemySlots.Clear();

            foreach (Enemy enemy in flyingAttackers)
            {
                if (enemy != null) enemy.ClearBlocker(this);
            }
            flyingAttackers.Clear();
        }

        private void OnDestroy()
        {
            ReleaseBlockedEnemies();
        }

        private void FaceTarget(Vector3 pos)
        {
            float dx = pos.x - transform.position.x;
            if (Mathf.Abs(dx) <= 0.03f) return;
            bool faceLeft = dx < 0f;
            if (spriteRenderer != null) spriteRenderer.flipX = faceLeft;
            GetComponent<PowerUpGuardianVisual>()?.SetFacing(faceLeft);
        }

        private void UpdateHealthBar()
        {
            if (hpFillImage == null || stats == null) return;
            hpFillImage.fillAmount = Mathf.Clamp01(currentHP / Mathf.Max(1f, stats.defenderMaxHP));
        }
    }
}
