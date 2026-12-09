using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Projectile thrown by ranged student errors. Slight visual difference from
    /// boss projectiles: a rotating code block instead of an orb.
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        private PlayerController player;
        private Material material;
        private Vector3 direction;
        private float speed;
        private float damage;
        private float life = 6f;
        private float spin;
        private float radius = 0.38f;

        public static void Spawn(Vector3 position, Vector3 direction, float speed,
            float damage, Color color)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.Mat == null)
                return;

            GameObject go = new GameObject("EnemyProjectile");
            go.transform.SetParent(game.FxRoot != null ? game.FxRoot : game.transform, true);
            go.transform.position = position;

            EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
            projectile.Initialize(game, direction, speed, damage, color);
        }

        private void Initialize(GameManager game, Vector3 direction, float speed,
            float damage, Color color)
        {
            player = game.Player;
            this.direction = new Vector3(direction.x, 0f, direction.z).normalized;
            this.speed = speed;
            this.damage = damage;
            material = game.Mat.GlowInstance(game.Mat.WhiteGlow, color, 3f, 1f);

            GameObject cube = Geo.Primitive("Glyph", transform, PrimitiveType.Cube, material,
                Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f));
            cube.transform.localPosition = Vector3.zero;

            Geo.MeshObject("Edge", transform, Geo.OctahedronMesh(1f), material,
                Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f));

            GameObject lightGo = new GameObject("Light");
            lightGo.transform.SetParent(transform, false);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.2f;
            light.range = 3f;
            light.shadows = LightShadows.None;

            GameFx.Burst(transform.position, color, 6, 2f, 0.06f, 0.25f, 0.08f, 0.3f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += direction * (speed * dt);
            spin += dt * 280f;
            transform.rotation = Quaternion.Euler(spin, spin * 0.8f, spin * 0.4f);

            if (player != null && !player.IsDead)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude < (radius + 0.75f) * (radius + 0.75f))
                {
                    if (!player.IsInvulnerable)
                        player.TakeDamage(damage, transform.position);

                    GameFx.HitSpark(transform.position, UIFactory.Hex("#FFB066"), false);
                    Destroy(gameObject);
                    return;
                }
            }

            if (new Vector2(transform.position.x, transform.position.z).sqrMagnitude >
                (GameManager.ArenaRadius + 2f) * (GameManager.ArenaRadius + 2f))
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (material != null)
                DemoAssets.Release(material);
        }
    }
}
