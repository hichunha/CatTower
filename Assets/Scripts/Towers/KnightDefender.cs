using System;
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
        private Enemy blockedEnemy;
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
                spriteRenderer.sortingOrder = 16;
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
                ReleaseBlockedEnemy();
                manualMoveTimer = 1.25f;
            }
        }

        private void Update()
        {
            if (!IsAlive || stats == null) return;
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

            if (blockedEnemy == null || !blockedEnemy.IsAlive || Vector2.Distance(rallyPoint, blockedEnemy.transform.position) > aggroRadius * 1.4f)
            {
                ReleaseBlockedEnemy();
                blockedEnemy = FindGroundEnemyToBlock();
                if (blockedEnemy != null)
                {
                    blockedEnemy.AssignBlocker(this);
                }
            }

            if (blockedEnemy != null)
            {
                Vector3 fightPos = blockedEnemy.transform.position + Vector3.left * 0.45f;
                float dist = Vector2.Distance(transform.position, blockedEnemy.transform.position);

                if (dist > engageRange)
                {
                    transform.position = Vector3.MoveTowards(transform.position, fightPos, moveSpeed * Time.deltaTime);
                }

                FaceTarget(blockedEnemy.transform.position);

                if (dist <= engageRange + 0.2f && attackCooldown <= 0f)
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

        private Enemy FindGroundEnemyToBlock()
        {
            var enemies = Enemy.ActiveEnemies;
            Enemy best = null;
            float bestDist = aggroRadius;

            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (e == null || !e.IsAlive || e.IsFlying) continue;
                if (e.CurrentBlocker != null && e.CurrentBlocker != this) continue;

                float d = Vector2.Distance(rallyPoint, e.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }

            return best;
        }

        private void PerformSlash(Enemy target)
        {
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
            ReleaseBlockedEnemy();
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

        private void ReleaseBlockedEnemy()
        {
            if (blockedEnemy != null)
            {
                blockedEnemy.ClearBlocker(this);
                blockedEnemy = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseBlockedEnemy();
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
