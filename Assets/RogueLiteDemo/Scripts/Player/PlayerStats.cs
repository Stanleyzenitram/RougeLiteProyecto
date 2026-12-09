using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Single formula table for the player. Combat, UI and the shop all read
    /// from here so permanent upgrades and temporary upgrades never duplicate
    /// values in different scripts.
    /// </summary>
    public static class PlayerStats
    {
        public static float MaxHealth => MetaProgress.MaxHealth * RunModifiers.MaxHealthMultiplier;

        public static float DamageMultiplier =>
            MetaProgress.DamageMultiplier * RunModifiers.DamageMultiplier;

        public static float Defense => Mathf.Min(0.7f, MetaProgress.Defense);

        public static float MoveSpeedMultiplier =>
            MetaProgress.SpeedMultiplier * RunModifiers.MoveSpeedMultiplier;

        public static float AttackSpeedMultiplier => RunModifiers.AttackSpeedMultiplier;

        public static float CritChance => Mathf.Min(0.75f, MetaProgress.CritChance + RunModifiers.CritChanceBonus);

        public static float CritDamage => MetaProgress.CritDamage + RunModifiers.CritDamageBonus;

        public static float SpecialDamageMultiplier =>
            MetaProgress.SpecialDamageMultiplier * RunModifiers.SpecialMultiplier;

        public static float DashRechargeMultiplier => MetaProgress.DashRechargeMultiplier;

        public static int MaxDashCharges => 2 + RunModifiers.ExtraDashCharges;

        public static float Lifesteal => RunModifiers.Lifesteal;
        public static float RegenPerSecond => RunModifiers.RegenPerSecond;
        public static float PowerRadiusMultiplier => RunModifiers.PowerRadiusMultiplier;
        public static float CoinMultiplier => RunModifiers.CoinMultiplier;

        /// <summary>Rolls a critical hit and returns the final damage.</summary>
        public static float RollDamage(float baseDamage, out bool critical)
        {
            critical = Random.value < CritChance;
            return critical ? baseDamage * CritDamage : baseDamage;
        }

        public static float ApplyDefense(float incoming)
        {
            return Mathf.Max(1f, incoming * (1f - Defense));
        }
    }
}
