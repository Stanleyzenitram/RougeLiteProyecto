using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    public enum TempUpgradeType
    {
        Damage = 0,
        AttackSpeed = 1,
        MaxHealth = 2,
        CritChance = 3,
        CritDamage = 4,
        Special = 5,
        MoveSpeed = 6,
        ExtraDash = 7,
        Lifesteal = 8,
        Regen = 9,
        PowerRadius = 10,
        Coins = 11
    }

    /// <summary>
    /// Definition of a temporary (per-run) upgrade. Data-only on purpose so the
    /// catalog can later be replaced by ScriptableObjects without touching UI.
    /// </summary>
    public sealed class TemporaryUpgrade
    {
        public readonly TempUpgradeType Type;
        public readonly string Name;
        public readonly string Description;
        public readonly string ColorHex;
        public readonly int MaxStacks;

        public TemporaryUpgrade(TempUpgradeType type, string name, string description,
            string colorHex, int maxStacks)
        {
            Type = type;
            Name = name;
            Description = description;
            ColorHex = colorHex;
            MaxStacks = Mathf.Max(1, maxStacks);
        }

        public Color Color => UIFactory.Hex(ColorHex);
    }

    public static class TemporaryUpgradeCatalog
    {
        public static readonly List<TemporaryUpgrade> All = new List<TemporaryUpgrade>
        {
            new TemporaryUpgrade(TempUpgradeType.Damage, "DANZA DE ACERO",
                "+15% de daño durante esta carrera.", "#E7C255", 5),
            new TemporaryUpgrade(TempUpgradeType.AttackSpeed, "CAFÉ DOBLE",
                "+12% de velocidad de ataque.", "#FFB066", 5),
            new TemporaryUpgrade(TempUpgradeType.MaxHealth, "APUNTES COMPLETOS",
                "+20% de vida máxima y cura un 20%.", "#E0485C", 4),
            new TemporaryUpgrade(TempUpgradeType.CritChance, "OJO CRÍTICO",
                "+8% de probabilidad de golpe crítico.", "#FF9F6A", 3),
            new TemporaryUpgrade(TempUpgradeType.CritDamage, "TESIS DEFINITIVA",
                "+25% de daño crítico.", "#FF7A78", 3),
            new TemporaryUpgrade(TempUpgradeType.Special, "PROYECTO FINAL",
                "+20% de daño de la habilidad especial.", "#B08CFF", 4),
            new TemporaryUpgrade(TempUpgradeType.MoveSpeed, "ZAPATILLAS NUEVAS",
                "+8% de velocidad de movimiento.", "#7DFFB2", 3),
            new TemporaryUpgrade(TempUpgradeType.ExtraDash, "IMPULSO EXTRA",
                "+1 carga de impulso (máximo 2).", "#7FC8FF", 2),
            new TemporaryUpgrade(TempUpgradeType.Lifesteal, "DEUDA TÉCNICA",
                "Recupera 6% del daño infligido.", "#54E0C0", 3),
            new TemporaryUpgrade(TempUpgradeType.Regen, "REGENERACIÓN",
                "Recupera 1.5 de vida por segundo.", "#7DFFB2", 3),
            new TemporaryUpgrade(TempUpgradeType.PowerRadius, "WI-FI DEL BLOQUE",
                "+20% de radio de la habilidad especial.", "#62E6FF", 3),
            new TemporaryUpgrade(TempUpgradeType.Coins, "BECA UNIVERSITARIA",
                "+20% de monedas obtenidas.", "#FFD45C", 3)
        };
    }
}
