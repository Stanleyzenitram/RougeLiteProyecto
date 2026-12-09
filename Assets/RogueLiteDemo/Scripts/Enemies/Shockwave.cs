using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Expanding ground ring used by the melee professors. It damages the
    /// player only while the front of the ring passes through them.
    /// </summary>
    public class Shockwave : MonoBehaviour
    {
        private GameManager game;
        private PlayerController player;
        private Vector3 center;
        private float radius;
        private float maxRadius;
        private float speed;
        private float damage;
        private bool hit;

        public static void Spawn(Vector3 center, float maxRadius, float speed, float damage, Color color)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.Player == null)
                return;

            GameObject go = new GameObject("Shockwave");
            go.transform.SetParent(game.FxRoot != null ? game.FxRoot : game.transform, true);
            go.transform.position = new Vector3(center.x, 0.05f, center.z);

            Shockwave wave = go.AddComponent<Shockwave>();
            wave.game = game;
            wave.player = game.Player;
            wave.center = new Vector3(center.x, 0f, center.z);
            wave.maxRadius = maxRadius;
            wave.speed = speed;
            wave.damage = damage;

            GameFx.Ring(wave.center, 0.4f, maxRadius, color, maxRadius / speed, 0.22f);
            GameFx.Burst(wave.center + Vector3.up * 0.25f, color, 20, 4f, 0.1f, 0.45f, 0.2f, 0.4f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float previous = radius;
            radius += speed * dt;

            if (!hit && player != null && !player.IsDead)
            {
                Vector3 position = player.transform.position;
                float distance = new Vector2(position.x - center.x, position.z - center.z).magnitude;
                if (distance >= previous - 0.55f && distance <= radius + 0.55f)
                {
                    hit = true;
                    if (!player.IsInvulnerable)
                        player.TakeDamage(damage, center);
                }
            }

            if (radius >= maxRadius)
                Destroy(gameObject);
        }
    }
}
