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
    /// Modular enemy driven by an EnemyDefinition. The state machine is shared
    /// by all five archetypes; the definition decides whether it lunges, shoots,
    /// tanks or slams the ground.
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
        public EnemyDefinition Definition { get; private set; }
        public EnemyArchetype Archetype => Definition != null ? Definition.archetype : EnemyArchetype.EstudianteAgotado;
        public bool IsElite { get; private set; }
        public int CoinReward { get; private set; }
        public int Wave { get; private set; }
        public int ZoneIndex { get; private set; }
        public int ZoneKillIndex { get; private set; }

        private const float SpawnDuration = 0.9f;
        private const float LungeDuration = 0.24f;
        private const float RecoverDuration = 0.62f;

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
        private float windupDuration = 0.62f;
        private bool firedThisWindup;

        public void Initialize(GameManager owner, int wave, int zoneIndex = 0, int zoneKillIndex = 0)
        {
            Initialize(owner, EnemyDefinition.Pick(zoneIndex), wave, zoneIndex, zoneKillIndex, false);
        }

        public void Initialize(GameManager owner, EnemyDefinition definition, int wave,
            int zoneIndex = 0, int zoneKillIndex = 0, bool elite = false)
        {
            Game = owner;
            Definition = definition != null ? definition : EnemyDefinition.Get(EnemyArchetype.EstudianteAgotado);
            Wave = wave;
            ZoneIndex = Mathf.Max(0, zoneIndex);
            ZoneKillIndex = Mathf.Max(0, zoneKillIndex);
            IsElite = elite;
            player = owner.Player;
            turnSpeed = Definition.turnSpeed;

            Health = gameObject.AddComponent<Health>();
            float health = Definition.baseHealth * DifficultyManager.EnemyHealthMultiplier;
            if (elite)
                health *= DifficultyManager.EliteHealthMultiplier;
            Health.Setup(health);

            damage = Definition.baseDamage * DifficultyManager.EnemyDamageMultiplier;
            if (elite)
                damage *= DifficultyManager.EliteDamageMultiplier;
            damage = Mathf.Min(40f, damage);

            moveSpeed = Definition.moveSpeed * DifficultyManager.EnemySpeedMultiplier;
            windupDuration = Definition.heavy ? 1.0f : (Definition.ranged ? 0.7f : 0.62f);

            float coinScale = elite ? DifficultyManager.EliteCoinMultiplier : 1f;
            CoinReward = Mathf.Max(1, Mathf.RoundToInt(Definition.coinReward * coinScale));

            Visuals = EnemyVisuals.Build(transform, owner.Mat, Definition, elite);
            Visuals.Bind(this);

            attackCooldown = Definition.ranged ? 1.1f : 1.35f;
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

            if (Game.IsGameOver || Game.IsMenuPhase)
            {
                currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 20f * dt);
                knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 22f * dt);
                transform.position = ClampPosition(transform.position + knockVelocity * dt);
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
            transform.position = ClampPosition(transform.position);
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
            float flipWindow = Definition.erratic ? 0.65f : 2.2f;
            if (orbitTimer > flipWindow)
            {
                orbitTimer = 0f;
                if (Random.value < (Definition.erratic ? 0.7f : 0.35f))
                    orbitDirection *= -1f;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 toward = distance > 0.01f ? toPlayer / distance : transform.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * orbitDirection;
            float preferred = Definition.preferredDistance;
            bool ranged = Definition.ranged;

            Vector3 desired;
            if (distance > preferred + (ranged ? 2.2f : 1.2f))
            {
                desired = toward * moveSpeed;
            }
            else if (distance < preferred - (ranged ? 1.8f : 0.9f))
            {
                desired = -toward * (moveSpeed * (ranged ? 0.9f : 0.75f)) +
                          tangent * (moveSpeed * 0.35f);
            }
            else
            {
                desired = tangent * (moveSpeed * (ranged ? 0.55f : 0.5f)) +
                          toward * ((distance - preferred) * 0.6f);
            }

            if (Definition.erratic && Random.value < 0.02f)
                desired += Random.insideUnitSphere * moveSpeed * 0.4f;

            currentVelocity = Vector3.MoveTowards(currentVelocity, desired, 22f * dt);
            transform.position += currentVelocity * dt;
            FaceDirection(toPlayer, turnSpeed * dt);

            bool inRange = distance < (ranged ? Definition.attackRange : 6.2f) && distance > 1.2f;
            if (attackCooldown <= 0f && inRange)
            {
                SetState(EnemyState.Windup, windupDuration);
                currentVelocity *= 0.2f;
                firedThisWindup = false;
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

            if (StateTime >= StateDuration && !firedThisWindup)
            {
                firedThisWindup = true;
                lungeDirection = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
                lungeDirection.y = 0f;

                if (Definition.ranged)
                {
                    FireProjectiles(lungeDirection);
                    SetState(EnemyState.Recover, 0.5f);
                }
                else if (Definition.heavy)
                {
                    Slam();
                    SetState(EnemyState.Recover, 0.9f);
                }
                else
                {
                    hitThisLunge = false;
                    ghostTimer = 0f;
                    SetState(EnemyState.Lunge, LungeDuration * (Definition.erratic ? 0.75f : 1f));
                    Game.Audio.Play(Sfx.Dash, 0.65f, 0.03f);
                    GameFx.TelegraphBurst(transform.position + lungeDirection * 1.2f, lungeDirection);
                }
            }
        }

        private void FireProjectiles(Vector3 direction)
        {
            int count = Mathf.Clamp(Definition.projectileCount, 1, 5);
            for (int i = 0; i < count; i++)
            {
                float spread = (i - (count - 1) * 0.5f) * 9f;
                Vector3 aim = Quaternion.Euler(0f, spread, 0f) * direction;
                Vector3 origin = transform.position + Vector3.up * 1.15f + aim * 0.9f;
                EnemyProjectile.Spawn(origin, aim, Definition.projectileSpeed,
                    damage * Definition.projectileDamageScale, Definition.Accent);
            }

            Game.Audio.Play(Sfx.Slash, 0.4f, 0.02f);
            GameFx.Ring(transform.position, 0.3f, 1.6f, Definition.Accent, 0.3f, 0.1f);
        }

        private void Slam()
        {
            float radius = 5.2f * Mathf.Max(1f, Definition.bodyScale);
            Shockwave.Spawn(transform.position, radius, 10f, damage * 0.85f, Definition.Accent);
            GameFx.Ring(transform.position, 0.4f, radius, Definition.Accent, 0.4f, 0.15f);
            Game.CameraRig.AddTrauma(0.3f);
            Game.Audio.Play(Sfx.Power, 0.5f);
        }

        private void TickLunge(float dt)
        {
            float speed = Definition.erratic ? 19f : (Definition.tank ? 10f : 16.5f);
            transform.position += lungeDirection * (speed * dt);
            FaceDirection(lungeDirection, 2000f * dt);

            ghostTimer -= dt;
            if (ghostTimer <= 0f)
            {
                ghostTimer = 0.035f;
                GameFx.Afterimage(transform.position, transform.rotation, Definition.Accent, true);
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
                float cooldown = Definition.attackCooldown;
                if (Definition.erratic)
                    cooldown *= 0.75f;
                attackCooldown = Mathf.Max(0.55f, cooldown - Wave * 0.02f);
            }
        }

        private void TickStagger(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 30f * dt);
            if (StateTime >= StateDuration)
            {
                SetState(EnemyState.Chase, 0f);
                attackCooldown = Mathf.Max(0.6f, 1.1f - Wave * 0.03f);
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 knockDirection,
            float knockForce, float stun, bool heavy)
        {
            if (State == EnemyState.Dead || Health == null)
                return;

            float incoming = amount;
            if (Definition.tank && !heavy)
                incoming *= 0.55f;

            float actual = Health.Damage(incoming);
            if (actual <= 0f)
                return;

            Visuals.Flash(heavy ? 1f : 0.85f);
            Game.Audio.Play(heavy ? Sfx.HeavyHit : Sfx.Hit, heavy ? 0.7f : 0.45f);

            knockDirection.y = 0f;
            if (knockDirection.sqrMagnitude < 0.01f)
                knockDirection = transform.forward;
            float resistance = Definition.tank ? 0.55f : 1f;
            knockVelocity += knockDirection.normalized * (knockForce * resistance);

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

        private Vector3 ClampPosition(Vector3 position)
        {
            return Game != null ? Game.ClampEnemyPosition(position, 0.35f) : ClampToArena(position);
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
