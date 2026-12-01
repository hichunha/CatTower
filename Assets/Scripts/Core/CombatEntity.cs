using UnityEngine;
using UnityEngine.UI;

namespace CatDogTD
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float rawDamage, bool ignoreArmor = false, bool playHitAnim = true);
    }

    /// <summary>
    /// Base OOP class for all living combat units (Enemies, KnightDefenders, Bosses).
    /// Handles shared HP, armor mitigation, health bar UI, and virtual lifecycle hooks.
    /// </summary>
    public abstract class CombatEntity : MonoBehaviour, IDamageable
    {
        [Header("Base Combat References")]
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Animator animator;
        [SerializeField] protected Image hpFillImage;
        [SerializeField] protected GameObject hpBarRoot;

        public float MaxHP { get; protected set; }
        public float CurrentHP { get; protected set; }
        public bool IsAlive { get; protected set; } = true;

        protected Color baseColor = Color.white;

        protected virtual void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        protected void InitHealth(float maxHp)
        {
            MaxHP = Mathf.Max(1f, maxHp);
            CurrentHP = MaxHP;
            IsAlive = true;
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            UpdateHealthBar();
        }

        public virtual void TakeDamage(float rawDamage, bool ignoreArmor = false, bool playHitAnim = true)
        {
            if (!IsAlive) return;

            float armor = ignoreArmor ? 0f : GetEffectiveArmor();
            float finalDamage = Mathf.Max(1f, rawDamage - armor);
            CurrentHP = Mathf.Max(0f, CurrentHP - finalDamage);
            if (hpBarRoot != null) hpBarRoot.SetActive(true);
            UpdateHealthBar();

            if (playHitAnim)
                SoundManager.Instance?.PlayEnemyHit();

            if (CurrentHP <= 0f)
            {
                Die();
                return;
            }

            OnDamaged(finalDamage, playHitAnim);
        }

        protected virtual float GetEffectiveArmor() => 0f;

        protected virtual void OnDamaged(float finalDamage, bool playHitAnim) { }

        protected virtual void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;
            SoundManager.Instance?.PlayEnemyDeath();
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
        }

        protected virtual void UpdateHealthBar()
        {
            if (hpFillImage == null) return;
            hpFillImage.fillAmount = Mathf.Clamp01(CurrentHP / Mathf.Max(1f, MaxHP));
        }
    }
}
