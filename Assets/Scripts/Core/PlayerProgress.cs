using System;
using UnityEngine;

namespace CatDogTD
{
    public enum PowerUpType
    {
        Earthquake = 0,
        Meteor = 1,
        HeroGuard = 2
    }

    /// <summary>
    /// Persistent player progression (Coins + Shop PowerUp inventory) stored in PlayerPrefs.
    /// </summary>
    public static class PlayerProgress
    {
        private const string KeyCoins = "CatDogTD_Coins";
        private const string KeyInit = "CatDogTD_Initialized";
        private const string KeyCoinDefaultMigration = "CatDogTD_CoinDefault_v2";
        private const string KeyItemPrefix = "CatDogTD_Item_";
        private const int DefaultCoins = 10000;

        public static event Action OnProgressChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeEvents()
        {
            OnProgressChanged = null;
        }

        static PlayerProgress()
        {
            EnsureInitialized();
        }

        private static void EnsureInitialized()
        {
            if (PlayerPrefs.GetInt(KeyInit, 0) == 0)
            {
                PlayerPrefs.SetInt(KeyInit, 1);
                PlayerPrefs.SetInt(KeyCoins, DefaultCoins); // Default Shop balance
                PlayerPrefs.SetInt(KeyItemPrefix + (int)PowerUpType.Earthquake, 1);
                PlayerPrefs.SetInt(KeyItemPrefix + (int)PowerUpType.Meteor, 1);
                PlayerPrefs.SetInt(KeyItemPrefix + (int)PowerUpType.HeroGuard, 1);
                PlayerPrefs.Save();
            }

            // Set the requested Shop starter balance once for existing and new profiles.
            if (PlayerPrefs.GetInt(KeyCoinDefaultMigration, 0) == 0)
            {
                PlayerPrefs.SetInt(KeyCoins, DefaultCoins);
                PlayerPrefs.SetInt(KeyCoinDefaultMigration, 1);
                PlayerPrefs.Save();
            }
        }

        public static int Coins
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(KeyCoins, DefaultCoins); }
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            EnsureInitialized();
            PlayerPrefs.SetInt(KeyCoins, Coins + amount);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        public static int GetItemCount(PowerUpType type)
        {
            EnsureInitialized();
            return Mathf.Max(0, PlayerPrefs.GetInt(KeyItemPrefix + (int)type, 0));
        }

        public static bool BuyItem(PowerUpType type)
        {
            int cost = GetCost(type);
            if (Coins < cost) return false;

            PlayerPrefs.SetInt(KeyCoins, Coins - cost);
            PlayerPrefs.SetInt(KeyItemPrefix + (int)type, GetItemCount(type) + 1);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return true;
        }

        public static bool TryConsumeItem(PowerUpType type)
        {
            int count = GetItemCount(type);
            if (count <= 0) return false;

            PlayerPrefs.SetInt(KeyItemPrefix + (int)type, count - 1);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            return true;
        }

        public static string GetDisplayName(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Earthquake: return "Động Đất";
                case PowerUpType.Meteor:     return "Thiên Thạch";
                case PowerUpType.HeroGuard:  return "Tướng Thủ Vệ";
                default:                     return type.ToString();
            }
        }

        public static string GetDescription(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Earthquake:
                    return "Rung chuyển toàn bản đồ, gây 140 sát thương và làm choáng mọi quái trong 2.5 giây.";
                case PowerUpType.Meteor:
                    return "Gọi 3 thiên thạch lửa rơi xuống vùng chọn, nổ sát thương cực lớn & đốt cháy quái.";
                case PowerUpType.HeroGuard:
                    return "Triệu hồi Tướng Thủ Vệ CatDog (1200 HP) chặn & chém lan quái trong 25 giây.";
                default:
                    return "";
            }
        }

        public static int GetCost(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Earthquake: return 40;
                case PowerUpType.Meteor:     return 60;
                case PowerUpType.HeroGuard:  return 75;
                default:                     return 50;
            }
        }

        public static Color GetThemeColor(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Earthquake: return new Color(0.76f, 0.48f, 0.22f, 1f);
                case PowerUpType.Meteor:     return new Color(0.92f, 0.28f, 0.14f, 1f);
                case PowerUpType.HeroGuard:  return new Color(0.22f, 0.62f, 0.94f, 1f);
                default:                     return Color.white;
            }
        }
    }
}
