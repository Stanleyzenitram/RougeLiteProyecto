using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Telegraphed ground hazard used by professors: syntax errors, flowcharts,
    /// network interference. It flashes before hurting the player once.
    /// </summary>
    public class BossZone : MonoBehaviour
    {
        private PlayerController player;
        private GameManager game;
        private Vector3 center;
        private float radius;
        private float delay;
        private float damage;
        private float timer;
        private bool exploded;
        private Material material;
        private Transform disc;
        private Color color;

        public static void Spawn(Vector3 center, float radius, float delay,
            float damage, Color color)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.Mat == null)
                return;

            GameObject go = new GameObject("BossZone");
            go.transform.SetParent(game.FxRoot != null ? game.FxRoot : game.transform, true);
            go.transform.position = new Vector3(center.x, 0.04f, center.z);

            BossZone zone = go.AddComponent<BossZone>();
            zone.Initialize(game, center, radius, delay, damage, color);
        }

        private void Initialize(GameManager owner, Vector3 position, float zoneRadius,
            float zoneDelay, float zoneDamage, Color zoneColor)
        {
            game = owner;
            player = owner.Player;
            center = new Vector3(position.x, 0f, position.z);
            radius = Mathf.Max(1f, zoneRadius);
            delay = Mathf.Max(0.2f, zoneDelay);
            damage = zoneDamage;
            color = zoneColor;

            material = owner.Mat.GlowInstance(owner.Mat.WhiteGlow, color, 1.8f, 0.4f);
            disc = Geo.MeshObject("Disc", transform, Geo.CircleMesh(radius, 40), material,
                new Vector3(0f, 0.01f, 0f), Vector3.one).transform;

            Geo.MeshObject("Ring", transform, Geo.RingMesh(radius * 0.92f, radius, 48), material,
                new Vector3(0f, 0.02f, 0f), Vector3.one);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            timer += dt;
            float t = Mathf.Clamp01(timer / delay);

            if (material != null)
            {
                float pulse = 0.25f + t * 0.55f + Mathf.Sin(Time.unscaledTime * 18f) * 0.08f;
                material.SetFloat("_Alpha", pulse);
            }

            if (disc != null)
            {
                float scale = Mathf.Lerp(0.35f, 1f, t);
                disc.localScale = new Vector3(scale, 1f, scale);
            }

            if (!exploded && timer >= delay)
            {
                exploded = true;
                Explode();
            }

            if (timer >= delay + 0.35f)
                Destroy(gameObject);
        }

        private void Explode()
        {
            GameFx.Ring(center, 0.4f, radius + 1.2f, color, 0.35f, 0.18f);
            GameFx.Burst(center + Vector3.up * 0.4f, color, 18, 6f, 0.1f, 0.5f, 0.2f, 0.4f);

            if (player == null || player.IsDead || player.IsInvulnerable)
                return;

            Vector3 position = player.transform.position;
            float distance = new Vector2(position.x - center.x, position.z - center.z).magnitude;
            if (distance <= radius + 0.55f)
                player.TakeDamage(damage, center);

            if (game != null && game.CameraRig != null)
                game.CameraRig.AddTrauma(0.18f);
        }
    }
}
