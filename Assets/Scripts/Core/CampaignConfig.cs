using UnityEngine;

namespace CatDogTD
{
    public enum MapRegion
    {
        SunnyKingdom = 0,     // Màn 1 - 10: Rừng Xanh Tươi Sáng
        CursedSwamp = 1,      // Màn 11 - 20: Đầm Lầy Sương Tím
        HauntedCrypt = 2,     // Màn 21 - 30: Rừng Trăng & Cổ Mộ
        RatDemonRealm = 3     // Màn 31 - 40: Vương Quốc Ác Quỷ Loài Chuột
    }

    public struct CampaignLevelInfo
    {
        public int levelNumber;        // 1..40
        public string levelTitle;
        public MapRegion region;
        public string templateScene;   // CampaignLevel01..CampaignLevel40
        public float enemyHpScale;
        public float enemySpeedScale;
        public float enemyDamageScale;
        public float enemyCountScale;
        public float enemySpawnRateScale;
        public float enemyAttackIntervalScale;
        public float enemyAttackRangeScale;
        public float bossHpMultiplier;
        public int bonusStartGold;
        public int rewardCoins;
        public bool isBossStage;
    }

    /// <summary>
    /// OOP Campaign manager mapping 40 playable stages across 4 progressive regions
    /// (Sunny Kingdom -> Cursed Swamp -> Haunted Crypt -> Rat Demon Citadel).
    /// </summary>
    public static class CampaignConfig
    {
        public const int TotalLevels = 40;
        private const string KeyClearedPrefix = "CatDogTD_Cleared_";

        public static int SelectedLevel { get; set; } = 1;

        /// <summary>
        /// Suy ra màn hiện tại từ tên scene (Level5 / CampaignLevel05).
        /// Gọi sớm (Awake) để GameManager/HUD dùng đúng màn thay vì mặc định 1.
        /// </summary>
        public static void DetectLevelFromScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.StartsWith("CampaignLevel", System.StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(sceneName.Substring(13), out int n))
                    SelectedLevel = Mathf.Clamp(n, 1, TotalLevels);
            }
            else if (sceneName.StartsWith("Level", System.StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(sceneName.Substring(5), out int n))
                    SelectedLevel = Mathf.Clamp(n, 1, TotalLevels);
            }
        }

        public static CampaignLevelInfo GetLevelInfo(int levelNumber)
        {
            int idx = Mathf.Clamp(levelNumber, 1, TotalLevels);
            MapRegion region;

            if (idx <= 10)
            {
                region = MapRegion.SunnyKingdom;
            }
            else if (idx <= 20)
            {
                region = MapRegion.CursedSwamp;
            }
            else if (idx <= 30)
            {
                region = MapRegion.HauntedCrypt;
            }
            else region = MapRegion.RatDemonRealm;

            bool isBoss = idx % 5 == 0;
            float progress = (idx - 1f) / (TotalLevels - 1f);
            // Campaign WaveData already contains authored per-level group counts and HP
            // multipliers. Runtime scaling adds a gentler stat curve without multiplying
            // those authored enemy counts a second time.
            float hpScale = 1f + progress * 0.70f + (isBoss ? 0.08f : 0f);
            float speedScale = 1f + progress * 0.12f;
            float damageScale = 1f + progress * 0.35f + (isBoss ? 0.08f : 0f);
            const float countScale = 1f;
            float spawnRateScale = 1f + progress * 0.12f;
            float attackIntervalScale = 1f - progress * 0.10f;
            float attackRangeScale = 1f + progress * 0.10f;
            float bossHpScale = isBoss ? 1.10f + (idx / 5 - 1) * 0.04f : 1f;
            int startGold = 240 + (idx - 1) * 5;
            int coins = 100 + idx * 7 + (isBoss ? 50 + (idx / 5) * 15 : 0);

            return new CampaignLevelInfo
            {
                levelNumber = idx,
                levelTitle = $"Màn {idx}: {GetRegionName(region)}",
                region = region,
                templateScene = $"CampaignLevel{idx:D2}",
                enemyHpScale = hpScale,
                enemySpeedScale = speedScale,
                enemyDamageScale = damageScale,
                enemyCountScale = countScale,
                enemySpawnRateScale = spawnRateScale,
                enemyAttackIntervalScale = attackIntervalScale,
                enemyAttackRangeScale = attackRangeScale,
                bossHpMultiplier = bossHpScale,
                bonusStartGold = startGold,
                rewardCoins = coins,
                isBossStage = isBoss
            };
        }

        public static string GetRegionName(MapRegion region)
        {
            switch (region)
            {
                case MapRegion.SunnyKingdom:  return "Vương quốc Xanh";
                case MapRegion.CursedSwamp:   return "Đầm lầy bị nguyền";
                case MapRegion.HauntedCrypt:  return "Nghĩa địa ma ám";
                case MapRegion.RatDemonRealm: return "Vương quốc Chuột";
                default:                      return "Chiến trường";
            }
        }

        public static Color GetRegionColor(MapRegion region)
        {
            switch (region)
            {
                case MapRegion.SunnyKingdom:  return new Color(0.24f, 0.72f, 0.28f, 1f);
                case MapRegion.CursedSwamp:   return new Color(0.18f, 0.56f, 0.52f, 1f);
                case MapRegion.HauntedCrypt:  return new Color(0.45f, 0.26f, 0.62f, 1f);
                case MapRegion.RatDemonRealm: return new Color(0.75f, 0.14f, 0.22f, 1f);
                default:                      return Color.white;
            }
        }

        public static bool IsLevelCleared(int levelNumber)
        {
            return PlayerPrefs.GetInt(KeyClearedPrefix + levelNumber, 0) == 1;
        }

        public static void MarkLevelCleared(int levelNumber)
        {
            PlayerPrefs.SetInt(KeyClearedPrefix + levelNumber, 1);
            PlayerPrefs.Save();
        }

        public static void StartCampaignLevel(int levelNumber)
        {
            SelectedLevel = Mathf.Clamp(levelNumber, 1, TotalLevels);
            var info = GetLevelInfo(SelectedLevel);
            LoadingScreen.LoadScene(info.templateScene);
        }
    }
}
