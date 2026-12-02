using UnityEngine;

namespace CatDogTD
{
    public enum BossSkillType
    {
        RatKingRally,
        ArcaneBlast,
        PlagueBurst,
        SteelCharge
    }

    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "CatDog TD/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public string enemyName = "Chuột Bộ Binh";
        public bool isFlying = false;

        [Header("Stats")]
        public float maxHP = 100f;
        public float moveSpeed = 1.8f;
        public float armor = 0f;
        public int goldReward = 15;

        [Header("Base Siege / Attack Behaviour")]
        [Tooltip("False = stops at attackRange from Base and loops its attack animation; True = deals damage once and despawns. Also sets range for attacking KnightDefenders.")]
        public bool despawnOnReachBase = false;
        public int damageToBase = 1;
        public AttackMotionType attackMotion = AttackMotionType.Slash;
        public float attackRange = 0.8f;
        public float attackInterval = 1.4f;
        public Projectile enemyProjectilePrefab;
        public bool showProjectileWhenAttackingBlocker;
        public bool randomizeMeleeAttackAnimation;
        [Tooltip("Projectile origin in unscaled sprite-local units; mirrored when the enemy flips.")]
        public Vector2 projectileSpawnOffset;

        [Header("Visuals & SVG Animation")]
        public Sprite defaultSprite;
        public RuntimeAnimatorController animatorController;
        public float visualScale = 1f;
        [Header("Boss")]
        public bool isBoss;
        public int bossOrder;
        public BossSkillType bossSkill;
        public float bossSkillInterval = 8f;
        [Tooltip("True nếu sprite gốc vẽ quay mặt sang TRÁI; false nếu vẽ quay mặt sang PHẢI.")]
        public bool defaultFacingLeft = true;
    }
}
