using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// A coin dropped by an enemy. It floats in place, spins, and flies toward
    /// the player once they are close. After a short delay it homes in anyway
    /// (and it is force-collected before transitions) so a coin can never be
    /// destroyed uncollected. The profile is only credited when the pickup
    /// reaches the player, which keeps the reward unique and visible.
    /// </summary>
    public class CoinPickup : MonoBehaviour
    {
        private const float MagnetRadius = 3.2f;
        private const float HomingDelay = 0.35f;
        private const float ForceCollectAge = 1.6f;
        private const float PickupRadius = 0.5f;
        private const float StartSpeed = 12f;
        private const float MaxSpeed = 28f;

        private GameManager game;
        private int amount;
        private float age;
        private float speed = StartSpeed;
        private float spinSeed;
        private bool collected;
        private Transform visual;

        public static void Spawn(GameManager game, Vector3 position, int amount, Material material)
        {
            if (game == null || amount <= 0)
                return;

            GameObject go = new GameObject("CoinPickup");
            go.transform.SetParent(game.FxRoot, false);
            go.transform.position = position;

            CoinPickup pickup = go.AddComponent<CoinPickup>();
            pickup.Init(game, amount, material);
        }

        private void Init(GameManager owner, int value, Material material)
        {
            game = owner;
            amount = value;
            spinSeed = Random.value * 6f;

            GameObject coin = Geo.Primitive("Visual", transform, PrimitiveType.Cylinder, material,
                Vector3.zero, new Vector3(0.22f, 0.05f, 0.22f), new Vector3(90f, 0f, 0f));
            visual = coin.transform;
        }

        private void Update()
        {
            if (collected)
                return;

            if (game == null)
            {
                Destroy(gameObject);
                return;
            }

            age += Time.deltaTime;

            if (visual != null)
            {
                float bob = Mathf.Sin((age + spinSeed) * 6f) * 0.08f;
                visual.localPosition = new Vector3(0f, bob, 0f);
            }

            transform.Rotate(0f, 240f * Time.deltaTime, 0f, Space.World);

            PlayerController player = game.Player;

            // The player died or the run ended: credit the coin instead of
            // letting the effect cleanup delete it.
            if (player == null || player.IsDead ||
                game.Phase == RunPhase.Dead || game.Phase == RunPhase.Victory)
            {
                Collect();
                return;
            }

            Vector3 goal = player.transform.position + Vector3.up * 0.9f;
            float distance = Vector3.Distance(transform.position, goal);
            bool attracted = distance <= MagnetRadius || age >= HomingDelay;

            if (attracted)
            {
                speed = Mathf.Min(MaxSpeed, speed + 30f * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, goal,
                    speed * Time.deltaTime);

                if (Vector3.Distance(transform.position, goal) <= PickupRadius)
                {
                    Collect();
                    return;
                }
            }

            if (age >= ForceCollectAge)
                Collect();
        }

        private void Collect()
        {
            if (collected)
                return;

            collected = true;

            if (game != null)
                game.CollectCoin(amount, transform.position);

            Destroy(gameObject);
        }
    }
}
