using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Minimal health container shared by the player and enemies.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public float Max { get; private set; } = 100f;
        public float Current { get; private set; } = 100f;
        public bool IsDead => Current <= 0.0001f;
        public float Normalized => Max <= 0f ? 0f : Current / Max;

        public void Setup(float max)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
        }

        public float Damage(float amount)
        {
            if (IsDead)
                return 0f;

            float before = Current;
            Current = Mathf.Max(0f, Current - Mathf.Max(0f, amount));
            return before - Current;
        }

        public void Heal(float amount)
        {
            if (IsDead)
                return;
            Current = Mathf.Min(Max, Current + Mathf.Max(0f, amount));
        }

        public void Kill()
        {
            Current = 0f;
        }
    }
}
