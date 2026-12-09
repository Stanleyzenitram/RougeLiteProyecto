using UnityEngine;

namespace RogueLiteDemo
{
    public enum UpgradeType
    {
        Health = 0,
        Damage = 1,
        Defense = 2,
        Speed = 3,
        Dash = 4,
        Crit = 5,
        Special = 6
    }

    /// <summary>
    /// Permanent progression that survives between runs. Coins and upgrade
    /// levels are owned by SaveManager (JSON on disk); this class is the single
    /// source of truth for the derived values used by the player and the shop.
    /// </summary>
    public static class MetaProgress
    {
        public const int MaxLevel = 5;
        public const int UpgradeCount = 7;

        public const float BaseCost = 30f;
        public const float CostStep = 30f;

        private static readonly string[] Names =
        {
            "VITALIDAD",
            "ATAQUE",
            "DEFENSA",
            "VELOCIDAD",
            "IMPULSO",
            "CRÍTICO",
            "HABILIDAD"
        };

        private static readonly string[] Descriptions =
        {
            "+18 VIDA MÁXIMA POR NIVEL",
            "+12% DAÑO POR NIVEL",
            "+6% DAÑO REDUCIDO POR NIVEL",
            "+4.5% VELOCIDAD POR NIVEL",
            "-6% RECARGA DEL IMPULSO",
            "+3% PROBABILIDAD DE CRÍTICO",
            "+10% DAÑO DE HABILIDAD"
        };

        private static readonly string[] Colors =
        {
            "#E0485C",
            "#E7C255",
            "#7FC8FF",
            "#7DFFB2",
            "#B08CFF",
            "#FF9F6A",
            "#54E0C0"
        };

        private static bool loaded;
        private static int coins;
        private static readonly int[] levels = new int[UpgradeCount];

        public static string Name(UpgradeType type) => Names[(int)type];
        public static string Description(UpgradeType type) => Descriptions[(int)type];
        public static Color Color(UpgradeType type) => UIFactory.Hex(Colors[(int)type]);

        public static int Coins
        {
            get
            {
                EnsureLoaded();
                return coins;
            }
        }

        public static bool HasProgress => SaveManager.Data.HasProgress;

        // ------------------------------------------------------------ derived stats

        public static float MaxHealth => 100f + 18f * Level(UpgradeType.Health);
        public static float DamageMultiplier => 1f + 0.12f * Level(UpgradeType.Damage);
        public static float Defense => Mathf.Min(0.5f, 0.06f * Level(UpgradeType.Defense));
        public static float SpeedMultiplier => 1f + 0.045f * Level(UpgradeType.Speed);
        public static float DashRechargeMultiplier => 1f - 0.06f * Level(UpgradeType.Dash);
        public static float CritChance => Mathf.Min(0.35f, 0.05f + 0.03f * Level(UpgradeType.Crit));
        public static float CritDamage => 1.6f + 0.08f * Level(UpgradeType.Crit);
        public static float SpecialDamageMultiplier => 1f + 0.10f * Level(UpgradeType.Special);

        // ------------------------------------------------------------ upgrades

        public static int Level(UpgradeType type)
        {
            EnsureLoaded();
            return levels[(int)type];
        }

        public static bool IsMaxed(UpgradeType type)
        {
            return Level(type) >= MaxLevel;
        }

        public static int Cost(UpgradeType type)
        {
            int level = Level(type);
            return level >= MaxLevel ? -1 : Mathf.RoundToInt(BaseCost + level * CostStep);
        }

        public static bool CanBuy(UpgradeType type)
        {
            int cost = Cost(type);
            return cost >= 0 && Coins >= cost;
        }

        public static bool Buy(UpgradeType type)
        {
            if (!CanBuy(type))
                return false;

            coins -= Cost(type);
            levels[(int)type]++;
            Save();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0)
                return;

            EnsureLoaded();
            coins += amount;
            SaveManager.Data.totalCoinsEarned += amount;
            Save();
        }

        public static void ResetAll()
        {
            loaded = true;
            coins = 0;
            for (int i = 0; i < levels.Length; i++)
                levels[i] = 0;

            SaveManager.DeleteSave();

            // Remove the legacy keys so the old profile is not imported again.
            PlayerPrefs.DeleteKey("SAC.Coins");
            PlayerPrefs.DeleteKey("SAC.Upgrade.Health");
            PlayerPrefs.DeleteKey("SAC.Upgrade.Damage");
            PlayerPrefs.DeleteKey("SAC.Upgrade.Defense");
            PlayerPrefs.DeleteKey("SAC.Upgrade.Speed");
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------ lifetime stats

        public static void RecordRunStart()
        {
            EnsureLoaded();
            SaveManager.Data.runsPlayed++;
            SaveManager.Save();
        }

        public static void RecordRunEnd(bool victory, float time, int zoneReached,
            int kills, int bosses, int coinsEarned)
        {
            EnsureLoaded();
            SaveData data = SaveManager.Data;
            data.totalKills += Mathf.Max(0, kills);
            // Bosses are already counted one by one in RecordBossDefeated(), so
            // adding the run total here would double-count them.
            data.totalTime += Mathf.Max(0f, time);
            data.highestZone = Mathf.Max(data.highestZone, zoneReached);

            if (victory)
            {
                data.victories++;
                if (data.bestTime <= 0f || (time > 0f && time < data.bestTime))
                    data.bestTime = time;
            }

            SaveManager.Save();
        }

        public static void RecordBossDefeated()
        {
            EnsureLoaded();
            SaveManager.Data.bossesDefeated++;
            SaveManager.Save();
        }

        public static void RecordSettings(bool muted, float volume, bool shake)
        {
            EnsureLoaded();
            SaveManager.Data.masterMuted = muted;
            SaveManager.Data.masterVolume = Mathf.Clamp01(volume);
            SaveManager.Data.screenShake = shake;
            SaveManager.Save();
        }

        // ------------------------------------------------------------ persistence

        private static void EnsureLoaded()
        {
            if (loaded)
                return;

            loaded = true;
            SaveData data = SaveManager.Data;
            coins = Mathf.Max(0, data.coins);
            for (int i = 0; i < levels.Length; i++)
                levels[i] = Mathf.Clamp(data.UpgradeLevel(i), 0, MaxLevel);
        }

        public static void ReloadFromDisk()
        {
            loaded = false;
            SaveManager.Reload();
            EnsureLoaded();
        }

        private static void Save()
        {
            SaveData data = SaveManager.Data;
            data.coins = coins;
            for (int i = 0; i < levels.Length; i++)
                data.SetUpgradeLevel(i, levels[i]);
            SaveManager.Save();
        }
    }
}
