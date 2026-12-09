using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Tunable difficulty curve. Create an asset under a Resources folder named
    /// "DifficultySettings" to override the defaults without recompiling.
    /// </summary>
    [CreateAssetMenu(menuName = "Sobreviviendo a la Carrera/Difficulty Settings",
        fileName = "DifficultySettings")]
    public class DifficultySettings : ScriptableObject
    {
        [Header("Peso de cada factor")]
        public float zoneWeight = 0.12f;
        public float roomWeight = 0.05f;
        public float timeWeight = 0.004f;

        [Header("Multiplicadores máximos")]
        public float maxHealthMultiplier = 2.8f;
        public float maxDamageMultiplier = 2.2f;
        public float maxSpeedMultiplier = 1.35f;

        [Header("Enemigos")]
        public int maxExtraEnemies = 2;
        public float baseEliteChance = 0.04f;
        public float eliteChancePerZone = 0.03f;
        public float eliteChancePerRoom = 0.02f;
        public float maxEliteChance = 0.35f;
        public float eliteHealthMultiplier = 1.65f;
        public float eliteDamageMultiplier = 1.3f;
        public float eliteCoinMultiplier = 2f;

        [Header("Tiempo")]
        public float timeCapSeconds = 900f;

        private static DifficultySettings active;

        public static DifficultySettings Active
        {
            get
            {
                if (active != null)
                    return active;

                active = Resources.Load<DifficultySettings>("DifficultySettings");
                if (active == null)
                {
                    active = CreateInstance<DifficultySettings>();
                    active.name = "DifficultySettings (default)";
                }

                return active;
            }
        }
    }
}
