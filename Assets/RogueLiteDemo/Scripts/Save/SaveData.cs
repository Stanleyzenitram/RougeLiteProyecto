using System;

namespace RogueLiteDemo
{
    /// <summary>
    /// Serializable player profile. Only primitive data lives here: no
    /// GameObjects, no scene references, so it is safe to write to JSON.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int coins;
        public int[] upgradeLevels = new int[7];

        // Lifetime statistics.
        public int runsPlayed;
        public int victories;
        public int bossesDefeated;
        public int totalKills;
        public float bestTime;
        public float totalTime;
        public int totalCoinsEarned;
        public int highestZone;

        // Player configuration.
        public bool masterMuted;
        public float masterVolume = 1f;
        public bool screenShake = true;

        public bool HasProgress =>
            coins > 0 || runsPlayed > 0 || victories > 0 || bossesDefeated > 0 ||
            AnyUpgrade();

        public bool AnyUpgrade()
        {
            if (upgradeLevels == null)
                return false;

            for (int i = 0; i < upgradeLevels.Length; i++)
            {
                if (upgradeLevels[i] > 0)
                    return true;
            }

            return false;
        }

        public int UpgradeLevel(int index)
        {
            if (upgradeLevels == null || index < 0 || index >= upgradeLevels.Length)
                return 0;

            return upgradeLevels[index];
        }

        public void SetUpgradeLevel(int index, int value)
        {
            if (index < 0 || index >= upgradeLevels.Length)
                return;

            upgradeLevels[index] = value;
        }

        public void Normalize()
        {
            if (version <= 0)
                version = CurrentVersion;

            coins = Math.Max(0, coins);

            if (upgradeLevels == null || upgradeLevels.Length != 7)
            {
                int[] resized = new int[7];
                if (upgradeLevels != null)
                {
                    for (int i = 0; i < resized.Length && i < upgradeLevels.Length; i++)
                        resized[i] = upgradeLevels[i];
                }

                upgradeLevels = resized;
            }

            for (int i = 0; i < upgradeLevels.Length; i++)
                upgradeLevels[i] = UnityEngine.Mathf.Clamp(upgradeLevels[i], 0, 5);

            runsPlayed = Math.Max(0, runsPlayed);
            victories = Math.Max(0, victories);
            bossesDefeated = Math.Max(0, bossesDefeated);
            totalKills = Math.Max(0, totalKills);
            totalCoinsEarned = Math.Max(0, totalCoinsEarned);
            highestZone = Math.Max(0, highestZone);
            bestTime = Math.Max(0f, bestTime);
            totalTime = Math.Max(0f, totalTime);
            masterVolume = UnityEngine.Mathf.Clamp01(masterVolume);
        }
    }
}
