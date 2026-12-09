using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Run-only upgrades. They are reset when a run ends, unlike MetaProgress.
    /// All gameplay formulas read from here through PlayerStats.
    /// </summary>
    public static class RunModifiers
    {
        private static readonly Dictionary<TempUpgradeType, int> stacks =
            new Dictionary<TempUpgradeType, int>();

        public static void Reset()
        {
            stacks.Clear();
        }

        public static int Stacks(TempUpgradeType type)
        {
            return stacks.TryGetValue(type, out int value) ? value : 0;
        }

        public static bool CanStack(TemporaryUpgrade upgrade)
        {
            return upgrade != null && Stacks(upgrade.Type) < upgrade.MaxStacks;
        }

        public static void Apply(TemporaryUpgrade upgrade)
        {
            if (!CanStack(upgrade))
                return;

            stacks[upgrade.Type] = Stacks(upgrade.Type) + 1;
        }

        // ------------------------------------------------------------ derived

        public static float DamageMultiplier => 1f + 0.15f * Stacks(TempUpgradeType.Damage);
        public static float AttackSpeedMultiplier => 1f + 0.12f * Stacks(TempUpgradeType.AttackSpeed);
        public static float MaxHealthMultiplier => 1f + 0.20f * Stacks(TempUpgradeType.MaxHealth);
        public static float CritChanceBonus => 0.08f * Stacks(TempUpgradeType.CritChance);
        public static float CritDamageBonus => 0.25f * Stacks(TempUpgradeType.CritDamage);
        public static float SpecialMultiplier => 1f + 0.20f * Stacks(TempUpgradeType.Special);
        public static float MoveSpeedMultiplier => 1f + 0.08f * Stacks(TempUpgradeType.MoveSpeed);
        public static int ExtraDashCharges => Stacks(TempUpgradeType.ExtraDash);
        public static float Lifesteal => 0.06f * Stacks(TempUpgradeType.Lifesteal);
        public static float RegenPerSecond => 1.5f * Stacks(TempUpgradeType.Regen);
        public static float PowerRadiusMultiplier => 1f + 0.20f * Stacks(TempUpgradeType.PowerRadius);
        public static float CoinMultiplier => 1f + 0.20f * Stacks(TempUpgradeType.Coins);

        public static List<TemporaryUpgrade> RollOffers(int count)
        {
            List<TemporaryUpgrade> pool = new List<TemporaryUpgrade>();
            for (int i = 0; i < TemporaryUpgradeCatalog.All.Count; i++)
            {
                TemporaryUpgrade upgrade = TemporaryUpgradeCatalog.All[i];
                if (CanStack(upgrade))
                    pool.Add(upgrade);
            }

            List<TemporaryUpgrade> offers = new List<TemporaryUpgrade>();
            int target = Mathf.Min(count, pool.Count);
            for (int i = 0; i < target; i++)
            {
                int pick = Random.Range(0, pool.Count);
                offers.Add(pool[pick]);
                pool.RemoveAt(pick);
            }

            return offers;
        }
    }
}
