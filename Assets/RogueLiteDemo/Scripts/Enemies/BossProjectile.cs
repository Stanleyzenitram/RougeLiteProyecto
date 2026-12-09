using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Slow glowing projectile used by the ranged professor bosses.
    /// </summary>
    public class BossProjectile : MonoBehaviour
    {
        private GameManager game;
        private PlayerController player;
        private Material material;
        private Vector3 direction;
        private float speed;
        private float damage;
        private float life = 5f;
        private float spin;

        public static BossProjectile Spawn(Vector3 position, Vector3 direction, float speed,
            float damage, Color color)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.Mat == null)
                return null;

            GameObject go = new GameObject("BossProjectile");
            go.transform.SetParent(game.FxRoot != null ? game.FxRoot : game.transform, true);
            go.transform.position = position;

            BossProjectile projectile = go.AddComponent<BossProjectile>();
            projectile.Initialize(game, position, direction, speed, damage, color);
            return projectile;
        }

        private void Initialize(GameManager owner, Vector3 position, Vector3 direction, float speed,
            float damage, Color color)
        {
            game = owner;
            player = owner.Player;
            this.direction = new Vector3(direction.x, 0f, direction.z).normalized;
            this.speed = speed;
            this.damage = damage;

            material = owner.Mat.GlowInstance(owner.Mat.WhiteGlow, color, 3.4f, 1f);

            GameObject core = Geo.Primitive("Core", transform, PrimitiveType.Sphere, material,
                position, new Vector3(0.3f, 0.3f, 0.3f));
            core.transform.localPosition = Vector3.zero;

            Geo.MeshObject("Halo", transform, Geo.OctahedronMesh(1f), material,
                Vector3.zero, new Vector3(0.46f, 0.46f, 0.46f));

            GameObject lightGo = new GameObject("Light");
            lightGo.transform.SetParent(transform, false);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.6f;
            light.range = 3.4f;
            light.shadows = LightShadows.None;

            GameFx.Burst(position, color, 10, 2.4f, 0.07f, 0.3f, 0.1f, 0.4f);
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
            spin += dt * 320f;
            transform.rotation = Quaternion.Euler(spin, spin * 0.7f, 0f);

            if (player != null && !player.IsDead)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude < 1.1f * 1.1f)
                {
                    if (!player.IsInvulnerable)
                        player.TakeDamage(damage, transform.position);

                    GameFx.HitSpark(transform.position, UIFactory.Hex("#FFB066"), false);
                    Destroy(gameObject);
                    return;
                }
            }

            if (new Vector2(transform.position.x, transform.position.z).sqrMagnitude >
                (GameManager.ArenaRadius + 1.5f) * (GameManager.ArenaRadius + 1.5f))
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
