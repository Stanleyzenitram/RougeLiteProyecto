using System.Collections;
using UnityEngine;

namespace RogueLiteDemo
{
    public enum BossState
    {
        Spawning,
        Idle,
        Windup,
        Cast,
        Recover,
        PhaseShift,
        Dead
    }

    /// <summary>
    /// Professor boss with two phases and a rotation of subject-themed
    /// abilities. Each zone lists its own abilities, so new professors can be
    /// added from ZoneDefinition without touching this class.
    /// </summary>
    public class BossController : MonoBehaviour
    {
        public BossState State { get; private set; }
        public float StateTime { get; private set; }
        public float StateDuration { get; private set; }
        public Health Health { get; private set; }
        public BossVisuals Visuals { get; private set; }
        public GameManager Game { get; private set; }
        public ZoneDefinition Zone { get; private set; }
        public int Phase { get; private set; } = 1;
        public BossAbility CurrentAbility { get; private set; }
        public string DisplayName => Zone != null ? Zone.BossName : "PROFESOR";

        public float SpawnProgress => State == BossState.Spawning
            ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, StateDuration))
            : 1f;

        public float ChargeProgress => State == BossState.Windup
            ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, StateDuration))
            : 0f;

        public Vector3 PlanarVelocity => new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        private const float SpawnDuration = 1.5f;
        private const float RecoverDuration = 0.85f;

        private PlayerController player;
        private Vector3 currentVelocity;
        private Vector3 knockVelocity;
        private float attackCooldown;
        private float orbitDirection = 1f;
        private float orbitTimer;
        private float damage;
        private float moveSpeed = 3.1f;
        private float turnSpeed = 210f;
        private int abilityIndex;
        private bool attackAnnounced;

        public void Initialize(GameManager owner, ZoneDefinition zone, int zoneIndex, int runNumber)
        {
            Game = owner;
            Zone = zone;
            player = owner.Player;

            Health = gameObject.AddComponent<Health>();
            float healthScale = 1f + 0.05f * Mathf.Max(0, runNumber - 1) + 0.03f * zoneIndex;
            Health.Setup(zone.BossHealth * healthScale * DifficultyManager.EnemyHealthMultiplier);
            damage = zone.BossDamage * (1f + 0.04f * Mathf.Max(0, runNumber - 1)) *
                     DifficultyManager.EnemyDamageMultiplier;

            Visuals = BossVisuals.Build(transform, owner.Mat, zone.Accent);
            Visuals.Bind(this);

            attackCooldown = 1.8f;
            orbitDirection = Random.value < 0.5f ? -1f : 1f;
            Phase = 1;
            SetState(BossState.Spawning, SpawnDuration);

            GameFx.SpawnPortal(transform.position);
            Game.Audio.Play(Sfx.Wave, 0.9f);
        }

        private void Update()
        {
            if (Game == null || Health == null)
                return;

            float dt = Time.deltaTime;
            StateTime += dt;

            if (State == BossState.Dead)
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
                case BossState.Spawning:
                    TickSpawning(dt);
                    break;
                case BossState.Idle:
                    TickIdle(dt);
                    break;
                case BossState.Windup:
                    TickWindup(dt);
                    break;
                case BossState.Cast:
                    TickCast(dt);
                    break;
                case BossState.Recover:
                    TickRecover(dt);
                    break;
                case BossState.PhaseShift:
                    TickPhaseShift(dt);
                    break;
            }

            transform.position += knockVelocity * dt;
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 18f * dt);
            transform.position = ClampPosition(transform.position);
        }

        private void TickSpawning(float dt)
        {
            currentVelocity = Vector3.zero;
            FaceDirection(player.transform.position - transform.position, turnSpeed * 0.4f * dt);
            if (StateTime >= StateDuration)
            {
                SetState(BossState.Idle, 0f);
                attackCooldown = 1.1f;
            }
        }

        private void TickIdle(float dt)
        {
            attackCooldown -= dt;
            orbitTimer += dt;
            if (orbitTimer > 2.6f)
            {
                orbitTimer = 0f;
                if (Random.value < 0.4f)
                    orbitDirection *= -1f;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 toward = distance > 0.01f ? toPlayer / distance : transform.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * orbitDirection;

            Vector3 desired;
            if (distance > 9f)
                desired = toward * moveSpeed;
            else if (distance < 5f)
                desired = (-toward * 0.8f + tangent * 0.3f) * moveSpeed;
            else
                desired = tangent * (moveSpeed * 0.65f);

            currentVelocity = Vector3.MoveTowards(currentVelocity, desired, 14f * dt);
            transform.position += currentVelocity * dt;
            FaceDirection(toPlayer, turnSpeed * dt);

            if (attackCooldown <= 0f)
                BeginWindup();
        }

        private void BeginWindup()
        {
            CurrentAbility = PickAbility();
            float duration = Phase >= 2 ? 0.68f : 0.95f;
            SetState(BossState.Windup, duration);
            currentVelocity *= 0.15f;
            Game.Audio.Play(Sfx.Spawn, 0.4f, 0.02f);

            Game.Hud.ShowToast(Zone.AbilityLabel(CurrentAbility), 1.2f, Zone.Accent);
            attackAnnounced = true;
        }

        private BossAbility PickAbility()
        {
            BossAbility[] abilities = Zone.Abilities;
            if (abilities == null || abilities.Length == 0)
                return BossAbility.CodeBarrage;

            for (int i = 0; i < abilities.Length; i++)
            {
                BossAbility ability = abilities[abilityIndex];
                abilityIndex = (abilityIndex + 1) % abilities.Length;
                if (ability != BossAbility.SummonMinions || Game.CanSummonMinions)
                    return ability;
            }
            return BossAbility.CodeBarrage;
        }

        private void TickWindup(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 24f * dt);
            FaceDirection(player.transform.position - transform.position, turnSpeed * 0.9f * dt);

            if (StateTime >= StateDuration)
                BeginCast();
        }

        private void BeginCast()
        {
            switch (CurrentAbility)
            {
                case BossAbility.GroundShockwave:
                {
                    SetState(BossState.Cast, Phase >= 2 ? 0.95f : 0.7f);
                    Shockwave.Spawn(transform.position, 14.5f, 11f, damage, Zone.Accent);
                    GameFx.Ring(transform.position, 0.4f, 3.2f, Zone.Accent, 0.4f, 0.18f);
                    if (Phase >= 2)
                        StartCoroutine(DelayedShockwave(0.35f));
                    Game.Audio.Play(Sfx.Power, 0.8f);
                    Game.CameraRig.AddTrauma(0.4f);
                    Game.CameraRig.PunchFov(2.6f);
                    break;
                }

                case BossAbility.SummonMinions:
                {
                    SetState(BossState.Cast, 0.9f);
                    int count = Phase >= 2 ? 3 : 2;
                    Game.SpawnBossMinions(count);
                    GameFx.Ring(transform.position, 0.5f, 4f, Zone.Accent, 0.5f, 0.2f);
                    Game.Audio.Play(Sfx.Spawn, 0.8f);
                    break;
                }

                case BossAbility.DangerZones:
                {
                    SetState(BossState.Cast, 1.05f);
                    int count = Phase >= 2 ? 5 : 3;
                    Vector3 anchor = player.transform.position;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float distance = i == 0 ? 0f : Random.Range(1.8f, 6.5f);
                        Vector3 point = anchor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                        float radius = Random.Range(2.2f, 3.4f);
                        BossZone.Spawn(point, radius, Random.Range(0.9f, 1.35f),
                            damage * 0.7f, Zone.Accent);
                    }

                    Game.Audio.Play(Sfx.Dash, 0.6f, 0.02f);
                    break;
                }

                case BossAbility.PacketStorm:
                {
                    SetState(BossState.Cast, Phase >= 2 ? 2.1f : 1.6f);
                    StartCoroutine(PacketStormRoutine());
                    Game.Audio.Play(Sfx.Dash, 0.5f, 0.02f);
                    break;
                }

                case BossAbility.LagSpike:
                {
                    SetState(BossState.Cast, 1.2f);
                    int count = Phase >= 2 ? 6 : 4;
                    Vector3 anchor = player.transform.position;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float distance = i == 0 ? 0f : Random.Range(2.2f, 7f);
                        Vector3 point = anchor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                        BossZone.Spawn(point, Random.Range(2f, 3f), Random.Range(1f, 1.5f),
                            damage * 0.62f, Zone.Accent);
                    }

                    Game.Audio.Play(Sfx.Dash, 0.6f, 0.02f);
                    break;
                }

                default:
                {
                    SetState(BossState.Cast, 1.45f);
                    StartCoroutine(BarrageRoutine());
                    Game.Audio.Play(Sfx.Dash, 0.55f, 0.03f);
                    break;
                }
            }
        }

        private IEnumerator DelayedShockwave(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (State == BossState.Dead || Game.IsGameOver || player == null || player.IsDead)
                yield break;

            Shockwave.Spawn(transform.position, 11f, 13f, damage * 0.7f, Zone.Accent);
        }

        private IEnumerator PacketStormRoutine()
        {
            int waves = Phase >= 2 ? 3 : 2;
            const int packets = 12;
            for (int wave = 0; wave < waves; wave++)
            {
                if (State != BossState.Cast || player == null || player.IsDead || Game.IsGameOver)
                    yield break;

                float offset = wave * (180f / packets);
                for (int i = 0; i < packets; i++)
                {
                    float angle = offset + i * (360f / packets);
                    Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    Vector3 origin = transform.position + Vector3.up * 1.15f + direction * 1.1f;
                    BossProjectile.Spawn(origin, direction, 8.5f, damage * 0.42f, Zone.Accent);
                }

                GameFx.Ring(transform.position, 0.4f, 2.4f, Zone.Accent, 0.28f, 0.14f);
                Game.Audio.Play(Sfx.Slash, 0.3f, 0.02f);
                yield return new WaitForSeconds(wave == waves - 1 ? 0.35f : 0.5f);
            }
        }

        private IEnumerator BarrageRoutine()
        {
            int shots = Phase >= 2 ? 8 : 5;
            for (int i = 0; i < shots; i++)
            {
                if (State != BossState.Cast || player == null || player.IsDead || Game.IsGameOver)
                    yield break;

                Vector3 aim = player.transform.position - transform.position;
                aim.y = 0f;
                if (aim.sqrMagnitude < 0.01f)
                    aim = transform.forward;

                float spread = (i - (shots - 1) * 0.5f) * 7f;
                Vector3 direction = Quaternion.Euler(0f, spread, 0f) * aim.normalized;
                Vector3 origin = transform.position + Vector3.up * 1.15f + direction * 1.15f;

                BossProjectile.Spawn(origin, direction, 9.5f, damage * 0.55f, Zone.Accent);
                Game.Audio.Play(Sfx.Slash, 0.25f, 0.01f);
                yield return new WaitForSeconds(Phase >= 2 ? 0.11f : 0.15f);
            }
        }

        private void TickCast(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 20f * dt);
            FaceDirection(player.transform.position - transform.position, turnSpeed * 0.4f * dt);

            if (StateTime >= StateDuration)
                SetState(BossState.Recover, RecoverDuration);
        }

        private void TickRecover(float dt)
        {
            currentVelocity = Vector3.MoveTowards(currentVelocity, Vector3.zero, 12f * dt);
            transform.position += currentVelocity * dt;

            if (StateTime >= StateDuration)
            {
                SetState(BossState.Idle, 0f);
                float baseCooldown = Phase >= 2 ? 1.15f : 1.9f;
                attackCooldown = Mathf.Max(1.0f, baseCooldown - 0.1f * Zone.ThemeId +
                                                    Random.Range(-0.25f, 0.35f));
            }
        }

        private void TickPhaseShift(float dt)
        {
            currentVelocity = Vector3.zero;
            if (StateTime >= StateDuration)
            {
                SetState(BossState.Idle, 0f);
                moveSpeed *= 1.35f;
                attackCooldown = 0.9f;
            }
        }

        private void BeginPhaseShift()
        {
            Phase = 2;
            SetState(BossState.PhaseShift, 1.15f);
            currentVelocity = Vector3.zero;

            GameFx.Ring(transform.position, 0.5f, 9f, Zone.Accent, 0.7f, 0.25f);
            GameFx.Burst(transform.position + Vector3.up * 2f, Zone.Accent, 30, 8f, 0.16f, 0.8f, 0.3f, 0.5f);
            Game.CameraRig.AddTrauma(0.6f);
            Game.CameraRig.PunchFov(4.5f);
            Game.HitStop(0.09f, 0.02f);
            Game.Audio.Play(Sfx.Power, 1f);
            Game.Hud.ShowToast("SEGUNDA FASE  ·  " + DisplayName, 2.2f, Zone.Accent);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 knockDirection,
            float knockForce, float stun, bool heavy)
        {
            if (State == BossState.Dead || State == BossState.Spawning ||
                State == BossState.PhaseShift || Health == null)
                return;

            float actual = Health.Damage(amount);
            if (actual <= 0f)
                return;

            Visuals.Flash(heavy ? 1f : 0.8f);
            Game.Audio.Play(heavy ? Sfx.HeavyHit : Sfx.Hit, heavy ? 0.7f : 0.45f);

            knockDirection.y = 0f;
            if (knockDirection.sqrMagnitude < 0.01f)
                knockDirection = transform.forward;
            knockVelocity += knockDirection.normalized * (knockForce * 0.18f);

            if (Health.IsDead)
            {
                Die();
                return;
            }

            if (Phase == 1 && Health.Normalized <= 0.5f)
                BeginPhaseShift();
        }

        private void Die()
        {
            if (State == BossState.Dead)
                return;

            State = BossState.Dead;
            StateTime = 0f;
            Visuals.Die();

            Vector3 center = transform.position + Vector3.up * 2f;
            GameFx.EnemyShatter(center, Game.Mat);
            GameFx.Burst(center, Zone.Accent, 40, 9f, 0.16f, 0.9f, 0.4f, 0.4f);
            GameFx.Burst(center, Color.white, 18, 5f, 0.2f, 0.6f, 0.2f, 0.6f);
            GameFx.Ring(transform.position, 0.5f, 5f, Zone.Accent, 0.7f, 0.2f);

            Game.Audio.Play(Sfx.EnemyDeath, 1f);
            Game.CameraRig.AddTrauma(0.75f);
            Game.CameraRig.PunchFov(5f);
            Game.HitStop(0.12f, 0.02f);

            Game.OnBossKilled(this);
            Destroy(gameObject, 0.5f);
        }

        private void SetState(BossState state, float duration)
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
            return Game != null ? Game.ClampEnemyPosition(position, 1.2f) : ClampToArena(position);
        }

        private static Vector3 ClampToArena(Vector3 position)
        {
            Vector2 flat = new Vector2(position.x, position.z);
            float radius = GameManager.ArenaRadius - 0.2f;
            if (flat.sqrMagnitude > radius * radius)
                flat = flat.normalized * radius;
            return new Vector3(flat.x, 0f, flat.y);
        }
    }
}
