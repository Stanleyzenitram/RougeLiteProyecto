using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    public enum BossAbility
    {
        CodeBarrage = 0,
        GroundShockwave = 1,
        SummonMinions = 2,
        DangerZones = 3,
        PacketStorm = 4,
        LagSpike = 5
    }

    /// <summary>
    /// One stop of the run. Intermediate zones are shuffled every run; the
    /// anfiteatro (final exam) always stays last. Boss abilities are themed after
    /// the subjects each professor teaches.
    /// </summary>
    public sealed class ZoneDefinition
    {
        public readonly string Name;
        public readonly string ShortName;
        public readonly string BossName;
        public readonly string Subject;
        public readonly string AttackName;
        public readonly BossAbility[] Abilities;
        public readonly bool IsFinal;
        public readonly int ThemeId;
        public readonly Color Accent;
        public readonly Color Ambient;
        public readonly Color Fog;
        public readonly float BossHealth;
        public readonly float BossDamage;
        public readonly bool WaitForPreviousSummons;
        private readonly string[] abilityLabels;

        private ZoneDefinition(
            string name,
            string shortName,
            string bossName,
            string subject,
            string attackName,
            BossAbility[] abilities,
            bool isFinal,
            int themeId,
            string accent,
            string ambient,
            string fog,
            float bossHealth,
            float bossDamage, bool waitForPreviousSummons = false,
            string[] abilityLabels = null)
        {
            Name = name;
            ShortName = shortName;
            BossName = bossName;
            Subject = subject;
            AttackName = attackName;
            Abilities = abilities;
            IsFinal = isFinal;
            ThemeId = themeId;
            Accent = Hex(accent);
            Ambient = Hex(ambient);
            Fog = Hex(fog);
            BossHealth = bossHealth;
            BossDamage = bossDamage;
            WaitForPreviousSummons = waitForPreviousSummons;
            this.abilityLabels = abilityLabels;
        }

        public static readonly ZoneDefinition[] All =
        {
            new ZoneDefinition(
                "AULAS DE PROYECTOS", "PROYECTOS",
                "FAUSTO", "PROGRAMACIÓN II", "BUCLE INFINITO",
                new[] { BossAbility.CodeBarrage, BossAbility.DangerZones },
                false, 0,
                "#B08CFF", "#2B2340", "#100A1C",
                520f, 16f),

            new ZoneDefinition(
                "LABORATORIO DE REDES Y TELECOMUNICACIONES", "REDES",
                "GIOBERTY", "REDES Y CIBERSEGURIDAD", "PING MASIVO",
                new[] { BossAbility.PacketStorm, BossAbility.LagSpike },
                false, 1,
                "#54E0C0", "#17323A", "#071318",
                560f, 17f, abilityLabels: new[] { "PING MASIVO", "PAQUETES PERDIDOS" }),

            new ZoneDefinition(
                "EDIFICIO DE INGENIERÍA", "INGENIERÍA",
                "SANTANA", "INGENIERÍA DE SOFTWARE", "DIAGRAMA DE FLUJO",
                new[] { BossAbility.SummonMinions, BossAbility.GroundShockwave, BossAbility.DangerZones },
                false, 2,
                "#7DFFB2", "#1E3A2C", "#08180F",
                600f, 18f),

            new ZoneDefinition(
                "LABORATORIO DE PROGRAMACIÓN", "PROGRAMACIÓN",
                "IVÁN", "ESTRUCTURA DE DATOS", "BLOQUE DE CÓDIGO",
                new[] { BossAbility.CodeBarrage, BossAbility.SummonMinions, BossAbility.DangerZones },
                false, 3,
                "#FFD45C", "#2B2340", "#100A1C",
                640f, 19f, waitForPreviousSummons: true),

            new ZoneDefinition(
                "ANFITEATRO", "ANFITEATRO",
                "PROFESOR INVITADO", "SEMINARIO FINAL", "DEFENSA FINAL",
                new[] { BossAbility.GroundShockwave, BossAbility.CodeBarrage, BossAbility.SummonMinions },
                true, 4,
                "#FF9F6A", "#3A2026", "#180A0E",
                760f, 22f)
        };

        public static List<ZoneDefinition> CreateRunOrder()
        {
            return BuildRunOrder(max => Random.Range(0, max));
        }

        /// <summary>
        /// Deterministic version used by the run itself. The same seed always
        /// produces the same intermediate zone order, with the anfiteatro last.
        /// </summary>
        public static List<ZoneDefinition> CreateRunOrder(int seed)
        {
            System.Random random = new System.Random(seed);
            return BuildRunOrder(max => random.Next(max));
        }

        private static List<ZoneDefinition> BuildRunOrder(System.Func<int, int> nextIndex)
        {
            List<ZoneDefinition> order = new List<ZoneDefinition>();
            List<ZoneDefinition> intermediate = new List<ZoneDefinition>();

            for (int i = 0; i < All.Length; i++)
            {
                if (!All[i].IsFinal)
                    intermediate.Add(All[i]);
            }

            for (int i = intermediate.Count - 1; i > 0; i--)
            {
                int j = nextIndex(i + 1);
                ZoneDefinition swap = intermediate[i];
                intermediate[i] = intermediate[j];
                intermediate[j] = swap;
            }

            order.AddRange(intermediate);

            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].IsFinal)
                    order.Add(All[i]);
            }

            return order;
        }

        public string AbilityLabel(BossAbility ability)
        {
            int index = System.Array.IndexOf(Abilities, ability);
            if (index >= 0 && abilityLabels != null && index < abilityLabels.Length)
                return abilityLabels[index];
            return AbilityName(ability);
        }

        public static string AbilityName(BossAbility ability)
        {
            switch (ability)
            {
                case BossAbility.CodeBarrage: return "LLUVIA DE CÓDIGO";
                case BossAbility.GroundShockwave: return "ONDA DE PRESIÓN";
                case BossAbility.SummonMinions: return "INVOCACIÓN";
                case BossAbility.DangerZones: return "ZONAS DE ERROR";
                case BossAbility.PacketStorm: return "TORMENTA DE PAQUETES";
                case BossAbility.LagSpike: return "PAQUETES PERDIDOS";
                default: return "ATAQUE";
            }
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
        }
    }
}
