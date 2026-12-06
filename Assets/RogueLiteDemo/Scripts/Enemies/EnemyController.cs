using UnityEngine;

namespace RogueLiteDemo
{
    public enum EnemyState
    {
        Spawning,
        Chase,
        Windup,
        Lunge,
        Recover,
        Stagger,
        Dead
    }

    /// <summary>
    /// One readable enemy archetype: orbits the player, telegraphs a lunge,
    /// then commits. Light attacks stagger it; the Zeus power stuns it.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        public EnemyState State { get; private set; }
        public float StateTime { get; private set; }
        public float StateDuration { get; private set; }
        public float WindupProgress => State == EnemyState.Windup
            ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, StateDuration))
            : 0f;
        public float SpawnProgress => State == EnemyState.Spawning
            ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, StateDuration))
            : 1f;
        public Vector3 PlanarVelocity => new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        public Vector3 LungeDirection => lungeDirection;
        public Health Health { get; private set; }
        public EnemyVisuals Visuals { get; private set; }
        public GameManager Game { get; private set; }
        public int Wave { get; private set; }

        private const float SpawnDuration = 0.9f;
        private const float WindupDuration = 0.62f;
        private const float LungeDuration = 0.24f;
        private const float RecoverDuration = 0.62f;
        private const float LungeSpeed = 16.5f;

        private PlayerController player;
        private Vector3 currentVelocity;
        private Vector3 knockVelocity;
        private Vector3 lungeDirection;
        private float attackCooldown;
        private float orbitTimer;
        private float orbitDirection = 1f;
        private float ghostTimer;
        private bool hitThisLunge;
        private float damage;
        private float moveSpeed;
        private float turnSpeed = 430f;

        public void Initialize(GameManager owner, int wave)
        {
            Game = owner;
            Wave = wave;
            player = owner.Player;

            Health = gameObject.AddComponent<Health>();
            Health.Setup(170f + 45f * (wave - 1));

            damage = Mathf.Min(26f, 14f + (wave - 1) * 1.6f);
            moveSpeed = Mathf.Min(6.4f, 4.1f + (wave - 1) * 0.12f);

            Visuals = EnemyVisuals.Build(transform, owner.Mat);
            Visuals.Bind(this);

            attackCooldown = 1.35f;
            orbitDirection = Random.value < 0.5f ? -1f : 1f;
            SetState(EnemyState.Spawning, SpawnDuration);

            GameFx.SpawnPortal(transform.position);
            Game.Audio.Play(Sfx.Spawn, 0.55f);
        }

        private void Update()
        {
            if (Game == null || Health == null)
                return;

            float dt = Time.deltaTime;
            StateTime += dt;

            if (State == EnemyState.Dead)
                return;

            if (Game.IsGameOver)
            {
                currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 20f * dt);
                knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 22f * dt);
                transform.position = ClampToArena(transform.position + knockVelocity * dt);
                return;
            }

            if (player == null || player.IsDead)
            {
                currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 20f * dt);
                return;
            }

            switch (State)
            {
                case EnemyState.Spawning:
                    TickSpawning(dt);
                    break;
                case EnemyState.Chase:
                    TickChase(dt);
                    break;
                case EnemyState.Windup:
                    TickWindup(dt);
                    break;
                case EnemyState.Lunge:
                    TickLunge(dt);
                    break;
                case EnemyState.Recover:
                    TickRecover(dt);
                    break;
                case EnemyState.Stagger:
                    TickStagger(dt);
                    break;
            }

            transform.position += knockVelocity * dt;
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 24f * dt);
            transform.position = ClampToArena(transform.position);
        }

        private void TickSpawning(float dt)
        {
            currentVelocity = Vector3.zero;
            FaceDirection(player.transform.position - transform.position, turnSpeed * 0.45f * dt);
            if (StateTime >= StateDuration)
            {
                Visuals.HideSpawnRing();
                SetState(EnemyState.Chase, 0f);
                attackCooldown = 0.6f;
            }
        }

        private void TickChase(float dt)
        {
            attackCooldown -= dt;
            orbitTimer += dt;
            if (orbitTimer > 2.2f)
            {
                orbitTimer = 0f;
                if (Random.value < 0.35f)
                    orbitDirection *= -1f;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 toward = distance > 0.01f ? toPlayer / distance : transform.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * orbitDirection;

            Vector3 desired = Vector3.zero;
            if (distance > 4.6f)
            {
                desired = toward * moveSpeed;
            }
            else if (distance < 2.5f)
            {
                desired = -toward * (moveSpeed * 0.75f) + tangent * (moveSpeed * 0.3f);
            }
            else
            {
                desired = tangent * (moveSpeed * 0.55f) + toward * ((distance - 3.4f) * 0.7f);
            }

            currentVelocity = Vector3.MoveTowards(currentVelocity, desired, 22f * dt);
            transform.position += currentVelocity * dt;
            FaceDirection(toPlayer, turnSpeed * dt);

            if (attackCooldown <= 0f && distance < 6.2f && distance > 1.4f)
            {
                SetState(EnemyState.Windup, WindupDuration);
                currentVelocity *= 0.2f;
                Game.Audio.Play(Sfx.Slash, 0.28f, 0.02f);
            }
        }

        private void TickWindup(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 30f * dt);
            transform.position += currentVelocity * dt;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;

            if (StateTime < StateDuration * 0.58f)
                FaceDirection(toPlayer, turnSpeed * dt);

            if (StateTime >= StateDuration)
            {
                lungeDirection = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
                lungeDirection.y = 0f;
                hitThisLunge = false;
                ghostTimer = 0f;
                SetState(EnemyState.Lunge, LungeDuration);
                Game.Audio.Play(Sfx.Dash, 0.65f, 0.03f);
                GameFx.TelegraphBurst(transform.position + lungeDirection * 1.2f, lungeDirection);
            }
        }

        private void TickLunge(float dt)
        {
            transform.position += lungeDirection * (LungeSpeed * dt);
            FaceDirection(lungeDirection, 2000f * dt);

            ghostTimer -= dt;
            if (ghostTimer <= 0f)
            {
                ghostTimer = 0.035f;
                GameFx.Afterimage(transform.position, transform.rotation, UIFactory.Hex("#7A48C8"), true);
            }

            if (!hitThisLunge)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude < 1.25f)
                {
                    hitThisLunge = true;
                    if (!player.IsInvulnerable)
                    {
                        player.TakeDamage(damage, transform.position);
                        GameFx.HitSpark(player.transform.position + Vector3.up * 1.2f,
                            UIFactory.Hex("#FF6B72"), false);
                    }
                }
            }

            if (StateTime >= StateDuration)
            {
                SetState(EnemyState.Recover, RecoverDuration);
                currentVelocity = lungeDirection * 2f;
                GameFx.DashEnd(transform.position, lungeDirection);
            }
        }

        private void TickRecover(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 18f * dt);
            transform.position += currentVelocity * dt;
            FaceDirection(player.transform.position - transform.position, turnSpeed * 0.5f * dt);

            if (StateTime >= StateDuration)
            {
                SetState(EnemyState.Chase, 0f);
                attackCooldown = Mathf.Max(0.9f, 1.9f - Wave * 0.06f);
            }
        }

        private void TickStagger(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 30f * dt);
            if (StateTime >= StateDuration)
            {
                SetState(EnemyState.Chase, 0f);
                attackCooldown = Mathf.Max(0.8f, 1.3f - Wave * 0.03f);
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 knockDirection,
            float knockForce, float stun, bool heavy)
        {
            if (State == EnemyState.Dead || Health == null)
                return;

            float actual = Health.Damage(amount);
            if (actual <= 0f)
                return;

            Visuals.Flash(heavy ? 1f : 0.85f);
            Game.Audio.Play(heavy ? Sfx.HeavyHit : Sfx.Hit, heavy ? 0.7f : 0.45f);

            knockDirection.y = 0f;
            if (knockDirection.sqrMagnitude < 0.01f)
                knockDirection = transform.forward;
            knockVelocity += knockDirection.normalized * knockForce;

            if (Health.IsDead)
            {
                Die();
                return;
            }

            SetState(EnemyState.Stagger, Mathf.Max(0.1f, stun));
            currentVelocity *= 0.25f;
        }

        private void Die()
        {
            if (State == EnemyState.Dead)
                return;

            State = EnemyState.Dead;
            StateTime = 0f;
            Visuals.Die();

            GameFx.EnemyShatter(transform.position + Vector3.up * 1.15f, Game.Mat);
            Game.Audio.Play(Sfx.EnemyDeath, 0.9f);
            Game.CameraRig.AddTrauma(0.45f);
            Game.CameraRig.PunchFov(2.2f);

            Game.OnEnemyKilled(this);
            Destroy(gameObject, 0.2f);
        }

        private void SetState(EnemyState state, float duration)
        {
            State = state;
            StateDuration = duration;
            StateTime = 0f;
        }

        private void FaceDirection(Vector3 direction, float maxRadians)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, maxRadians);
        }

        private static Vector3 ClampToArena(Vector3 position)
        {
            Vector2 flat = new Vector2(position.x, position.z);
            float radius = GameManager.ArenaRadius + 0.2f;
            if (flat.sqrMagnitude > radius * radius)
                flat = flat.normalized * radius;
            return new Vector3(flat.x, 0f, flat.y);
        }
    }
}
