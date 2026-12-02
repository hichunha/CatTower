using System.Collections;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Handles Shoot (straight/homing), Throw (parabolic arc + AoE), and enemy projectiles.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private const float FlightSpeedScale = 0.75f;
        [Header("Movement")]
        [SerializeField] private float speed = 10f;
        [SerializeField] private float arcHeight = 1.6f;
        [SerializeField] private float hitRadius = 0.25f;
        [SerializeField] private float maxLifetime = 4f;

        [Header("Visuals")]
        [SerializeField] private bool rotateTowardVelocity = true;
        [SerializeField] private GameObject impactVfxPrefab;
        [SerializeField] private Sprite[] defaultFlightFrames;

        private Enemy targetEnemy;
        private Vector3 startPos;
        private Vector3 targetPos;
        private float damage;
        private float aoeRadius;
        private ElementType element;
        private float elementPower;
        private float elementDuration;
        private Sprite skillSprite;
        private SpriteRenderer projectileRenderer;
        private Sprite[] flightFrames;
        private Sprite[] impactFrames;
        private AttackMotionType motionType;
        private bool targetsBase;
        private bool detonated;

        private float flightDuration;
        private float elapsed;
        private float animationTime;
        private const float FlightAnimationFps = 18f;
        private const float ImpactAnimationFps = 18f;
        private bool initialized;

        private float EffectiveSpeed => Mathf.Max(1f, speed * FlightSpeedScale);

        public void InitForEnemy(
            Enemy target,
            float dmg,
            float splashRadius,
            ElementType elem,
            float elemPower,
            float elemDuration,
            AttackMotionType motion,
            Sprite projectileSprite = null,
            Sprite skillEffectSprite = null,
            Sprite[] projectileFrames = null,
            Sprite[] impactAnimationFrames = null)
        {
            targetEnemy = target;
            startPos = transform.position;
            targetPos = target != null ? target.transform.position : startPos + Vector3.right;
            damage = dmg;
            aoeRadius = splashRadius;
            element = elem;
            elementPower = elemPower;
            elementDuration = elemDuration;
            skillSprite = skillEffectSprite;
            flightFrames = projectileFrames != null && projectileFrames.Length > 0
                ? projectileFrames
                : defaultFlightFrames;
            impactFrames = impactAnimationFrames;
            projectileRenderer = GetComponentInChildren<SpriteRenderer>();
            animationTime = 0f;
            detonated = false;
            motionType = motion;
            targetsBase = false;

            float dist = Mathf.Max(0.5f, Vector3.Distance(startPos, targetPos));
            flightDuration = dist / EffectiveSpeed;
            elapsed = 0f;
            initialized = true;

            if (elem != ElementType.None)
            {
                if (projectileRenderer != null)
                {
                    if (projectileSprite != null)
                    {
                        projectileRenderer.sprite = projectileSprite;
                        projectileRenderer.color = Color.white;
                    }
                    else projectileRenderer.color = Color.Lerp(Color.white, ElementVfx.GetElementColor(elem), 0.75f);
                }
            }
            else if (projectileSprite != null)
            {
                if (projectileRenderer != null) projectileRenderer.sprite = projectileSprite;
            }

            if (projectileRenderer != null && flightFrames != null && flightFrames.Length > 0)
                projectileRenderer.sprite = flightFrames[0];

            Destroy(gameObject, maxLifetime);
        }

        public void InitForBase(Vector3 baseTargetPos, int dmg, AttackMotionType motion)
        {
            targetEnemy = null;
            startPos = transform.position;
            targetPos = baseTargetPos;
            damage = dmg;
            aoeRadius = 0f;
            element = ElementType.None;
            motionType = motion;
            targetsBase = true;
            projectileRenderer = GetComponentInChildren<SpriteRenderer>();
            flightFrames = defaultFlightFrames;
            animationTime = 0f;
            if (projectileRenderer != null && flightFrames != null && flightFrames.Length > 0)
                projectileRenderer.sprite = flightFrames[0];

            float dist = Mathf.Max(0.5f, Vector3.Distance(startPos, targetPos));
            flightDuration = dist / EffectiveSpeed;
            elapsed = 0f;
            initialized = true;
            Destroy(gameObject, maxLifetime);
        }

        public void InitVisualOnly(Vector3 destination, AttackMotionType motion)
        {
            targetEnemy = null;
            startPos = transform.position;
            targetPos = destination;
            damage = 0f;
            aoeRadius = 0f;
            element = ElementType.None;
            elementPower = 0f;
            elementDuration = 0f;
            skillSprite = null;
            flightFrames = null;
            impactFrames = null;
            projectileRenderer = GetComponentInChildren<SpriteRenderer>();
            animationTime = 0f;
            detonated = false;
            motionType = motion;
            targetsBase = false;

            float dist = Mathf.Max(0.5f, Vector3.Distance(startPos, targetPos));
            flightDuration = dist / EffectiveSpeed;
            elapsed = 0f;
            initialized = true;
            Destroy(gameObject, maxLifetime);
        }

        private void Update()
        {
            if (!initialized || detonated) return;

            AnimateFlightSprite();

            if (!targetsBase && targetEnemy != null && targetEnemy.IsAlive)
            {
                targetPos = targetEnemy.transform.position;
            }

            if (motionType == AttackMotionType.Throw)
            {
                UpdateParabolicArc();
            }
            else
            {
                UpdateDirectFlight();
            }
        }

        private void UpdateDirectFlight()
        {
            Vector3 dir = targetPos - transform.position;
            float step = EffectiveSpeed * Time.deltaTime;

            if (dir.magnitude <= hitRadius || dir.magnitude <= step)
            {
                transform.position = targetPos;
                Detonate();
                return;
            }

            Vector3 velocity = dir.normalized * EffectiveSpeed;
            transform.position += velocity * Time.deltaTime;

            if (rotateTowardVelocity && velocity.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void UpdateParabolicArc()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, flightDuration));

            Vector3 linear = Vector3.Lerp(startPos, targetPos, t);
            float arcOffset = 4f * arcHeight * t * (1f - t);
            Vector3 nextPos = new Vector3(linear.x, linear.y + arcOffset, linear.z);

            Vector3 velocity = nextPos - transform.position;
            transform.position = nextPos;

            if (rotateTowardVelocity && velocity.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (t >= 1f)
            {
                Detonate();
            }
        }

        private void Detonate()
        {
            if (detonated) return;
            detonated = true;

            if (targetsBase)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.DamageBase(Mathf.RoundToInt(damage));
                }
            }
            else if (aoeRadius > 0.05f)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
                foreach (var hit in hits)
                {
                    if (hit.TryGetComponent<Enemy>(out var enemy) && enemy.IsAlive)
                    {
                        ApplyDamageAndElement(enemy);
                    }
                }
            }
            else if (targetEnemy != null && targetEnemy.IsAlive)
            {
                ApplyDamageAndElement(targetEnemy);
            }

            if (impactVfxPrefab != null)
            {
                Destroy(Instantiate(impactVfxPrefab, transform.position, Quaternion.identity), 1.5f);
            }
            else if (!targetsBase && element != ElementType.None)
            {
                ElementVfx.SpawnImpactBurst(transform.position, element, Mathf.Max(0.6f, aoeRadius));
                if (skillSprite != null)
                    ElementVfx.SpawnSpriteImpact(transform.position, skillSprite, Mathf.Max(0.6f, aoeRadius));
            }

            if (!targetsBase && impactFrames != null && impactFrames.Length > 0 && projectileRenderer != null)
                StartCoroutine(PlayImpactAnimation());
            else
                Destroy(gameObject);
        }

        private void AnimateFlightSprite()
        {
            if (projectileRenderer == null || flightFrames == null || flightFrames.Length == 0) return;

            animationTime += Time.deltaTime;
            int frame = Mathf.FloorToInt(animationTime * FlightAnimationFps) % flightFrames.Length;
            if (flightFrames[frame] != null)
                projectileRenderer.sprite = flightFrames[frame];
        }

        private IEnumerator PlayImpactAnimation()
        {
            for (int i = 0; i < impactFrames.Length; i++)
            {
                if (projectileRenderer != null && impactFrames[i] != null)
                    projectileRenderer.sprite = impactFrames[i];
                yield return new WaitForSeconds(1f / ImpactAnimationFps);
            }

            Destroy(gameObject);
        }

        private void ApplyDamageAndElement(Enemy enemy)
        {
            enemy.TakeDamage(damage);

            switch (element)
            {
                case ElementType.Fire:
                    enemy.ApplyBurn(elementPower, elementDuration);
                    break;
                case ElementType.Ice:
                    enemy.ApplySlow(elementPower, elementDuration);
                    break;
                case ElementType.Earth:
                    enemy.ApplyStunOrArmorBreak(elementPower, elementDuration);
                    break;
                case ElementType.Dark:
                    enemy.ApplyDarkMark(elementPower, elementDuration);
                    break;
            }
        }
    }
}
