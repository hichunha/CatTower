using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    [Serializable]
    public class TowerTierStats
    {
        public string tierName = "Cấp 1";
        public ElementType element = ElementType.None;
        public int cost = 70;
        public int sellRefund = 45;

        [Header("Combat")]
        public float damage = 15f;
        public float range = 3.2f;
        public float fireRate = 1.0f;
        public bool canHitFlying = true;
        public float aoeRadius = 0f;
        public AttackMotionType attackMotion = AttackMotionType.Shoot;

        [Header("Elemental Effect (Level 3)")]
        [Tooltip("Fire: Burn DPS | Ice: Slow % (0.4 = 40%) | Earth: Poison/stun | Dark: Armor shred & stun chance")]
        public float elementPower = 0f;
        public float elementDuration = 2.5f;

        [Header("Barracks / KnightDog Only")]
        public int defenderCount = 1;
        public float defenderMaxHP = 180f;
        public float defenderArmor = 4f;
        public float defenderRespawnTime = 6f;

        [Header("Visuals & Animation")]
        public Sprite icon;
        public Sprite idleSprite;
        public Sprite projectileSprite;
        public Sprite skillSprite;
        public int variantIndex;
        public int projectileCount = 1;
        public RuntimeAnimatorController animatorOverride;
        // Barracks (KnightDog) tower building animation; separate from the spawned defender's animator.
        public RuntimeAnimatorController towerAnimatorOverride;
        public Projectile projectilePrefab;
    }

    [CreateAssetMenu(fileName = "NewTowerData", menuName = "CatDog TD/Tower Data")]
    public class TowerData : ScriptableObject
    {
        public TowerCategory category = TowerCategory.DogArcher;
        public string displayName = "Chó Cung Thủ";
        public bool isBarracksTower = false;
        [TextArea] public string description;

        [Header("Tier 1 & Tier 2")]
        public TowerTierStats level1 = new TowerTierStats { tierName = "Cấp 1", cost = 80, sellRefund = 50 };
        public TowerTierStats level2 = new TowerTierStats { tierName = "Cấp 2", cost = 110, sellRefund = 120 };

        [Header("Tier 3 Elemental Branches (Fire, Ice, Earth or Dark)")]
        public List<TowerTierStats> level3Branches = new List<TowerTierStats>
        {
            new TowerTierStats { tierName = "Lửa", element = ElementType.Fire, cost = 160, sellRefund = 220, elementPower = 12f, elementDuration = 3f, aoeRadius = 1.1f },
            new TowerTierStats { tierName = "Băng", element = ElementType.Ice, cost = 150, sellRefund = 210, elementPower = 0.45f, elementDuration = 2.5f },
            new TowerTierStats { tierName = "Đất", element = ElementType.Earth, cost = 170, sellRefund = 230, elementPower = 0.35f, elementDuration = 1.2f, aoeRadius = 1.3f }
        };

        [Header("Tier 4 Archer Styles")]
        public List<TowerTierStats> level4Variants = new List<TowerTierStats>();

        public TowerTierStats GetLevel3Branch(ElementType element)
        {
            foreach (var branch in level3Branches)
            {
                if (branch.element == element) return branch;
            }
            return level3Branches.Count > 0 ? level3Branches[0] : level2;
        }

        public TowerTierStats GetLevel4Variant(ElementType element, int variantIndex)
        {
            foreach (var variant in level4Variants)
            {
                if (variant.element == element && variant.variantIndex == variantIndex)
                    return variant;
            }
            return null;
        }
    }
}
