using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Global run difficulty curve. It never mutates an enemy that is already
    /// fighting: spawn code asks for the current multipliers when creating one.
    /// </summary>
    public static class DifficultyManager
    {
        public static float RunTime { get; private set; }
        public static int ZoneIndex { get; private set; }
        public static int RoomIndex { get; private set; }
        public static int RoomsPerZone { get; private set; } = 3;

        public static void ResetRun()
        {
            RunTime = 0f;
            ZoneIndex = 0;
            RoomIndex = 0;
            RoomsPerZone = 3;
        }

        public static void Tick(float deltaTime)
        {
            RunTime += Mathf.Max(0f, deltaTime);
        }

        public static void SetContext(int zoneIndex, int roomIndex, int roomsPerZone)
        {
            ZoneIndex = Mathf.Max(0, zoneIndex);
            RoomIndex = Mathf.Max(0, roomIndex);
            RoomsPerZone = Mathf.Max(1, roomsPerZone);
        }

        private static DifficultySettings Settings => DifficultySettings.Active;
        private static float TimeFactor => Mathf.Clamp01(RunTime / Mathf.Max(30f, Settings.timeCapSeconds));

        public static float EnemyHealthMultiplier => Mathf.Clamp(
            1f + Settings.zoneWeight * ZoneIndex +
            Settings.roomWeight * RoomIndex +
            Settings.timeWeight * RunTime * 60f,
            1f, Settings.maxHealthMultiplier);

        public static float EnemyDamageMultiplier => Mathf.Clamp(
            1f + 0.08f * ZoneIndex + 0.03f * RoomIndex + 0.15f * TimeFactor,
            1f, Settings.maxDamageMultiplier);

        public static float EnemySpeedMultiplier => Mathf.Clamp(
            1f + 0.02f * ZoneIndex + 0.01f * RoomIndex + 0.05f * TimeFactor,
            1f, Settings.maxSpeedMultiplier);

        public static int ExtraEnemies => Mathf.Clamp(
            ZoneIndex / 2 + (RoomIndex >= RoomsPerZone - 1 ? 1 : 0) + (TimeFactor > 0.6f ? 1 : 0),
            0, Settings.maxExtraEnemies);

        public static float EliteChance => Mathf.Clamp(
            Settings.baseEliteChance +
            Settings.eliteChancePerZone * ZoneIndex +
            Settings.eliteChancePerRoom * RoomIndex +
            0.1f * TimeFactor,
            0f, Settings.maxEliteChance);

        public static float EliteHealthMultiplier => Settings.eliteHealthMultiplier;
        public static float EliteDamageMultiplier => Settings.eliteDamageMultiplier;
        public static float EliteCoinMultiplier => Settings.eliteCoinMultiplier;

        /// <summary>0..1 value used by the HUD to show how tense the run is.</summary>
        public static float ThreatNormalized => Mathf.Clamp01(
            (EnemyHealthMultiplier - 1f) / Mathf.Max(0.01f, Settings.maxHealthMultiplier - 1f));
    }
}
