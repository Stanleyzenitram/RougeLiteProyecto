using UnityEngine;

namespace RogueLiteDemo
{
    public enum EnemyArchetype
    {
        EstudianteAgotado = 0,
        ErrorCompilacion = 1,
        VirusInformatico = 2,
        Firewall = 3,
        ProyectoAtrasado = 4
    }

    /// <summary>
    /// Data-driven enemy archetype. The default catalog is created at runtime so
    /// the demo keeps working without assets; the editor menu can also generate
    /// .asset files with the same values.
    /// </summary>
    [CreateAssetMenu(menuName = "Sobreviviendo a la Carrera/Enemy Definition",
        fileName = "EnemyDefinition")]
    public class EnemyDefinition : ScriptableObject
    {
        public EnemyArchetype archetype;
        public string displayName = "ESPECTRO";

        [Header("Estadísticas base")]
        public float baseHealth = 110f;
        public float baseDamage = 9f;
        public float moveSpeed = 4f;
        public float turnSpeed = 430f;
        public float attackCooldown = 1.35f;
        public float attackRange = 6.2f;
        public float preferredDistance = 3.4f;

        [Header("Comportamiento")]
        public bool ranged;
        public bool heavy;
        public bool tank;
        public bool erratic;
        public int projectileCount = 1;
        public float projectileSpeed = 13f;
        public float projectileDamageScale = 0.75f;

        [Header("Aspecto")]
        public float bodyScale = 1f;
        public string accentHex = "#FF6A1A";
        public string coreHex = "#FF4A00";
        public int coinReward = 2;

        public Color Accent => UIFactory.Hex(accentHex);
        public Color Core => UIFactory.Hex(coreHex);

        private static EnemyDefinition[] defaults;

        public static EnemyDefinition[] Defaults
        {
            get
            {
                if (defaults != null)
                    return defaults;

                defaults = new[]
                {
                    Create(EnemyArchetype.EstudianteAgotado, "ESPECTRO ERRANTE",
                        110f, 9f, 4.0f, 1.35f, 6.2f, 3.4f,
                        false, false, false, false, 2, 1f, "#FF6A1A", "#FF4A00", 2),

                    Create(EnemyArchetype.ErrorCompilacion, "ERROR DE COMPILACIÓN",
                        90f, 7f, 3.6f, 2.0f, 11f, 8.5f,
                        true, false, false, false, 2, 0.9f, "#FFB066", "#FF7A22", 3),

                    Create(EnemyArchetype.VirusInformatico, "VIRUS INFORMÁTICO",
                        75f, 8f, 6.2f, 1.0f, 5.2f, 2.0f,
                        false, false, false, true, 2, 0.8f, "#7DFFB2", "#38E08C", 3),

                    Create(EnemyArchetype.Firewall, "FIREWALL",
                        220f, 12f, 2.8f, 2.0f, 5.4f, 2.8f,
                        false, false, true, false, 3, 1.25f, "#7FC8FF", "#3D9BFF", 4),

                    Create(EnemyArchetype.ProyectoAtrasado, "PROYECTO ATRASADO",
                        180f, 14f, 2.4f, 2.6f, 6.5f, 3.6f,
                        false, true, false, false, 3, 1.35f, "#B08CFF", "#9A63FF", 5)
                };

                return defaults;
            }
        }

        private static EnemyDefinition Create(EnemyArchetype archetype, string name,
            float health, float damage, float speed, float cooldown, float range,
            float preferred, bool ranged, bool heavy, bool tank, bool erratic,
            int coins, float scale, string accent, string core, int projectiles)
        {
            EnemyDefinition definition = CreateInstance<EnemyDefinition>();
            definition.name = archetype.ToString();
            definition.archetype = archetype;
            definition.displayName = name;
            definition.baseHealth = health;
            definition.baseDamage = damage;
            definition.moveSpeed = speed;
            definition.attackCooldown = cooldown;
            definition.attackRange = range;
            definition.preferredDistance = preferred;
            definition.ranged = ranged;
            definition.heavy = heavy;
            definition.tank = tank;
            definition.erratic = erratic;
            definition.coinReward = coins;
            definition.bodyScale = scale;
            definition.accentHex = accent;
            definition.coreHex = core;
            definition.projectileCount = projectiles;
            return definition;
        }

        public static EnemyDefinition Get(EnemyArchetype archetype)
        {
            EnemyDefinition[] all = Defaults;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].archetype == archetype)
                    return all[i];
            }

            return all[0];
        }

        /// <summary>Biased pick: earlier zones favor melee, later zones favor specialists.</summary>
        public static EnemyDefinition Pick(int zoneIndex)
        {
            float roll = Random.value;
            EnemyArchetype archetype;

            if (zoneIndex <= 0)
                archetype = roll < 0.62f ? EnemyArchetype.EstudianteAgotado : EnemyArchetype.ErrorCompilacion;
            else if (zoneIndex == 1)
                archetype = roll < 0.38f ? EnemyArchetype.EstudianteAgotado
                    : roll < 0.66f ? EnemyArchetype.ErrorCompilacion
                    : EnemyArchetype.VirusInformatico;
            else if (zoneIndex == 2)
                archetype = roll < 0.24f ? EnemyArchetype.EstudianteAgotado
                    : roll < 0.46f ? EnemyArchetype.ErrorCompilacion
                    : roll < 0.68f ? EnemyArchetype.VirusInformatico
                    : roll < 0.86f ? EnemyArchetype.Firewall
                    : EnemyArchetype.ProyectoAtrasado;
            else
                archetype = roll < 0.14f ? EnemyArchetype.EstudianteAgotado
                    : roll < 0.32f ? EnemyArchetype.ErrorCompilacion
                    : roll < 0.52f ? EnemyArchetype.VirusInformatico
                    : roll < 0.76f ? EnemyArchetype.Firewall
                    : EnemyArchetype.ProyectoAtrasado;

            return Get(archetype);
        }
    }
}
