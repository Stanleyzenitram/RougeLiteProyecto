using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Movement, dash, three-hit sword combo and the Zeus power.
    /// Transform-driven on purpose: fast, deterministic and easy to tune.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public const int BaseDashCharges = 2;
        public const float PowerCooldownMax = 7f;

        private const float MaxSpeed = 7.2f;
        private const float Acceleration = 62f;
        private const float Deceleration = 52f;
        private const float DashSpeed = 24f;
        private const float DashDuration = 0.16f;
        private const float DashRechargeInterval = 1.15f;

        private static float MoveSpeed => MaxSpeed * PlayerStats.MoveSpeedMultiplier;
        private static float DashRecharge => DashRechargeInterval * PlayerStats.DashRechargeMultiplier;

        private static readonly float[] BaseAttackDurations = { 0.32f, 0.32f, 0.5f };
        private static readonly float[] AttackHitMoments = { 0.42f, 0.42f, 0.56f };
        private static readonly float[] AttackDamage = { 17f, 17f, 30f };
        private static readonly float[] AttackRadius = { 2.9f, 2.9f, 3.5f };
        private static readonly float[] AttackAngle = { 62f, 62f, 82f };
        private static readonly float[] AttackLunge = { 15f, 15f, 10f };

        private const float PowerCastDuration = 0.36f;
        private const float PowerFireMoment = 0.22f;
        private const float PowerRadius = 5.6f;
        private const float PowerDamage = 55f;
        private const float PowerStun = 1.25f;

        public GameManager Game { get; private set; }
        public CameraRig CameraRig { get; private set; }
        public Health Health { get; private set; }
        public PlayerVisuals Visuals { get; private set; }

        public Vector3 PlanarVelocity => new Vector3(velocity.x, 0f, velocity.z);
        public int DashCharges { get; private set; }
        public int MaxDashCharges => PlayerStats.MaxDashCharges;
        public float DashRecharge01 => DashCharges >= MaxDashCharges ? 1f : Mathf.Clamp01(dashRechargeTimer / DashRecharge);
        public float PowerCooldown { get; private set; }
        public bool IsDashing => dashTimer > 0f;
        public bool IsAttacking => attackTime > 0f;
        public bool IsPowerCasting => powerCastTimer > 0f;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable => dashTimer > 0f || invulnTimer > 0f;
        public int ComboIndex { get; private set; }
        public float AttackProgress => attackTime <= 0f ? 0f : Mathf.Clamp01(attackTime / AttackDuration(Mathf.Clamp(ComboIndex, 0, 2)));
        public float PowerCastProgress => powerCastTimer <= 0f ? 0f : Mathf.Clamp01(powerCastTimer / PowerCastDuration);

        private static float AttackDuration(int index) =>
            BaseAttackDurations[Mathf.Clamp(index, 0, 2)] / Mathf.Max(0.2f, PlayerStats.AttackSpeedMultiplier);

        private Vector3 velocity;
        private Vector3 dashDirection;
        private Vector3 knockVelocity;
        private float dashTimer;
        private float dashRechargeTimer;
        private float invulnTimer;
        private float attackTime;
        private float attackBuffer;
        private float attackLungeSpeed;
        private bool attackHitDone;
        private float powerCastTimer;
        private bool powerFired;
        private float ghostTimer;

        public void Initialize(GameManager owner, CameraRig rig)
        {
            Game = owner;
            CameraRig = rig;

            Health = gameObject.AddComponent<Health>();
            Health.Setup(PlayerStats.MaxHealth);
            DashCharges = MaxDashCharges;

            Visuals = PlayerVisuals.Build(transform, owner.Mat);
            Visuals.Bind(this);

            transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
        }

        private void Update()
        {
            if (Game == null || Health == null)
                return;

            float dt = Time.deltaTime;
            powerCooldownTick(dt);
            invulnTimer = Mathf.Max(0f, invulnTimer - dt);

            if (IsDead || Game.IsGameOver || Game.IsMenuPhase)
            {
                velocity = Vector3.MoveTowards(velocity, Vector3.zero, Deceleration * dt);
                transform.position = ClampPosition(transform.position + velocity * dt);
                return;
            }

            InputSnapshot input = GameInput.Read();
            if (input.AttackPressed)
                attackBuffer = 0.18f;
            else
                attackBuffer -= dt;

            UpdateDashRecharge(dt);
            Regenerate(dt);

            if (input.DashPressed && CanDash())
                BeginDash(input.Move);

            if (input.PowerPressed && CanPower())
                BeginPower();

            if (attackBuffer > 0f && CanStartOrChainAttack())
                BeginAttack(NextComboIndex());

            UpdateDash(dt);
            UpdateAttack(dt);
            UpdatePower(dt);

            Vector3 wish = CameraRig != null
                ? CameraRig.MoveRight * input.Move.x + CameraRig.MoveForward * input.Move.y
                : new Vector3(input.Move.x, 0f, input.Move.y);

            wish = Vector3.ClampMagnitude(new Vector3(wish.x, 0f, wish.z), 1f);

            if (!IsDashing)
            {
                float control = 1f;
                if (IsAttacking) control = 0.26f;
                if (IsPowerCasting) control = 0.08f;

                Vector3 targetVelocity = wish * (MoveSpeed * control);
                float rate = wish.sqrMagnitude > 0.001f ? Acceleration : Deceleration;
                velocity = Vector3.MoveTowards(velocity, targetVelocity, rate * dt);

                if (IsAttacking && attackLungeSpeed > 0.01f)
                {
                    transform.position += transform.forward * (attackLungeSpeed * dt);
                    attackLungeSpeed = Mathf.MoveTowards(attackLungeSpeed, 0f, 115f * dt);
                }

                transform.position += velocity * dt;
            }

            transform.position += knockVelocity * dt;
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, 26f * dt);

            if (IsDashing)
                FaceDirection(dashDirection, 1400f * dt);
            else if (!IsAttacking && !IsPowerCasting)
            {
                if (wish.sqrMagnitude > 0.001f)
                    FaceDirection(wish, 950f * dt);
                else
                {
                    Transform target = Game.ActiveTarget;
                    if (target != null)
                    {
                        // Light auto-facing so swings connect without mouse aiming.
                        Vector3 toEnemy = target.position - transform.position;
                        toEnemy.y = 0f;
                        if (toEnemy.sqrMagnitude < 25f)
                            FaceDirection(toEnemy, 320f * dt);
                    }
                }
            }
            else if (IsPowerCasting)
            {
                Transform target = Game.ActiveTarget;
                if (target != null)
                {
                    Vector3 toEnemy = target.position - transform.position;
                    toEnemy.y = 0f;
                    if (toEnemy.sqrMagnitude > 0.01f)
                        FaceDirection(toEnemy, 700f * dt);
                }
            }

            transform.position = ClampPosition(transform.position);
        }

        private void powerCooldownTick(float dt)
        {
            PowerCooldown = Mathf.Max(0f, PowerCooldown - dt);
        }

        private void UpdateDashRecharge(float dt)
        {
            if (DashCharges >= MaxDashCharges)
            {
                dashRechargeTimer = 0f;
                return;
            }

            dashRechargeTimer += dt;
            if (dashRechargeTimer >= DashRecharge)
            {
                dashRechargeTimer -= DashRecharge;
                DashCharges = Mathf.Min(MaxDashCharges, DashCharges + 1);
                if (DashCharges >= MaxDashCharges)
                    dashRechargeTimer = 0f;
            }
        }

        private void Regenerate(float dt)
        {
            if (IsDead || Health == null || Health.IsDead)
                return;

            float regen = PlayerStats.RegenPerSecond;
            if (regen > 0f)
                Health.Heal(regen * dt);
        }

        private bool CanDash()
        {
            return DashCharges > 0 && !IsDashing && !IsPowerCasting && dashTimer <= 0f;
        }

        private void BeginDash(Vector2 move)
        {
            if (DashCharges == MaxDashCharges)
                dashRechargeTimer = 0f;

            DashCharges--;
            dashTimer = DashDuration;
            ghostTimer = 0f;

            Vector3 direction = move.sqrMagnitude > 0.01f
                ? (CameraRig.MoveRight * move.x + CameraRig.MoveForward * move.y)
                : transform.forward;
            dashDirection = new Vector3(direction.x, 0f, direction.z).normalized;
            if (dashDirection.sqrMagnitude < 0.01f)
                dashDirection = transform.forward;

            invulnTimer = Mathf.Max(invulnTimer, DashDuration + 0.08f);
            attackTime = 0f;
            ComboIndex = 0;
            attackBuffer = 0f;
            attackLungeSpeed = 0f;
            velocity = dashDirection * (MoveSpeed * 0.6f);

            Game.Audio.Play(Sfx.Dash, 0.55f);
            Game.CameraRig.AddTrauma(0.1f);
            Game.CameraRig.PunchFov(1.6f);
            GameFx.DashBurst(transform.position, dashDirection);
        }

        private void UpdateDash(float dt)
        {
            if (!IsDashing)
                return;

            dashTimer -= dt;
            transform.position += dashDirection * (DashSpeed * dt);

            ghostTimer -= dt;
            if (ghostTimer <= 0f)
            {
                ghostTimer = 0.032f;
                GameFx.Afterimage(transform.position, transform.rotation, UIFactory.Hex("#62E6FF"), false);
            }

            if (dashTimer <= 0f)
            {
                dashTimer = 0f;
                velocity = dashDirection * MoveSpeed;
                GameFx.DashEnd(transform.position, dashDirection);
            }
        }

        private bool CanStartOrChainAttack()
        {
            if (IsDashing || IsPowerCasting)
                return false;

            if (!IsAttacking)
                return true;

            return ComboIndex < 2 && AttackProgress >= 0.5f;
        }

        private int NextComboIndex()
        {
            if (!IsAttacking)
                return 0;
            return Mathf.Clamp(ComboIndex + 1, 0, 2);
        }

        private void BeginAttack(int index)
        {
            ComboIndex = Mathf.Clamp(index, 0, 2);
            attackTime = 0.0001f;
            attackHitDone = false;
            attackLungeSpeed = AttackLunge[ComboIndex];
            attackBuffer = 0f;
            Game.Audio.Play(Sfx.Slash, ComboIndex == 2 ? 0.7f : 0.55f);
        }

        private void UpdateAttack(float dt)
        {
            if (!IsAttacking)
                return;

            attackTime += dt;
            float duration = AttackDuration(ComboIndex);
            float progress = attackTime / duration;

            if (!attackHitDone && progress >= AttackHitMoments[ComboIndex])
            {
                attackHitDone = true;
                PerformAttackHit();
            }

            if (attackTime >= duration)
            {
                attackTime = 0f;
                ComboIndex = 0;
            }
        }

        private void PerformAttackHit()
        {
            int combo = ComboIndex;
            bool heavy = combo == 2;
            float radius = AttackRadius[combo] + 0.55f;
            float halfAngle = AttackAngle[combo] * 0.5f;
            float damage = AttackDamage[combo] * PlayerStats.DamageMultiplier;
            damage = PlayerStats.RollDamage(damage, out bool critical);
            bool heavyHit = heavy || critical;

            Vector3 origin = transform.position + Vector3.up * 0.85f;
            GameFx.Slash(transform.position, transform.rotation,
                heavyHit ? UIFactory.Hex("#FFD45C") : UIFactory.Hex("#8CEBFF"), radius,
                heavyHit ? 0.26f : 0.2f);

            Health targetHealth = Game.ActiveEnemyHealth;
            Transform target = Game.ActiveTarget;
            if (target == null || targetHealth == null || targetHealth.IsDead)
                return;

            Vector3 toEnemy = target.position - transform.position;
            toEnemy.y = 0f;
            float distance = toEnemy.magnitude;
            if (distance > radius)
                return;

            if (distance > 0.01f && Vector3.Angle(transform.forward, toEnemy) > halfAngle)
                return;

            bool boss = Game.ActiveEnemyIsBoss;
            Vector3 hitPoint = target.position + Vector3.up * (boss ? 1.9f : 1.15f);
            Vector3 knock = distance > 0.01f ? toEnemy / distance : transform.forward;
            float knockForce = heavyHit ? 9f : 5.5f;

            Game.DamageActiveEnemy(damage, hitPoint, knock, knockForce, heavyHit ? 0.42f : 0.16f, heavyHit);

            if (PlayerStats.Lifesteal > 0f && !IsDead)
                Health.Heal(Mathf.Max(0f, damage * PlayerStats.Lifesteal));

            GameFx.HitSpark(hitPoint, heavyHit ? UIFactory.Hex("#FFD45C") : UIFactory.Hex("#A9F1FF"), heavyHit);
            Game.Hud.ShowDamage(hitPoint, damage, heavyHit);
            Game.HitStop(heavyHit ? 0.075f : 0.045f, 0.02f);
            Game.CameraRig.AddTrauma(heavyHit ? 0.34f : 0.16f);
            if (heavyHit)
                Game.CameraRig.PunchFov(2.6f);
            Game.Audio.Play(heavyHit ? Sfx.HeavyHit : Sfx.Hit, heavyHit ? 0.8f : 0.55f);
            GameFx.CameraFlash(heavyHit ? 0.12f : 0.05f, heavyHit ? UIFactory.Hex("#FFE6B0") : Color.white);
        }

        private bool CanPower()
        {
            return PowerCooldown <= 0f && !IsPowerCasting && !IsDashing && !IsDead;
        }

        private void BeginPower()
        {
            PowerCooldown = PowerCooldownMax;
            powerCastTimer = 0.0001f;
            powerFired = false;
            attackTime = 0f;
            ComboIndex = 0;
            attackBuffer = 0f;
            velocity *= 0.25f;
            Game.CameraRig.PunchFov(1.8f);
        }

        private void UpdatePower(float dt)
        {
            if (!IsPowerCasting)
                return;

            powerCastTimer += dt;

            if (!powerFired && powerCastTimer >= PowerFireMoment)
            {
                powerFired = true;
                FirePower();
            }

            if (powerCastTimer >= PowerCastDuration)
                powerCastTimer = 0f;
        }

        private void FirePower()
        {
            Vector3 center = transform.position;
            float radius = PowerRadius * PlayerStats.PowerRadiusMultiplier;
            GameFx.LightningNova(center, radius);
            GameFx.Ring(center, 0.6f, radius, UIFactory.Hex("#FFD45C"), 0.6f, 0.18f);
            GameFx.Ring(center, 0.3f, radius * 0.65f, Color.white, 0.35f, 0.1f);

            float damage = PowerDamage * PlayerStats.DamageMultiplier * PlayerStats.SpecialDamageMultiplier;
            damage = PlayerStats.RollDamage(damage, out bool critical);
            Game.DamageArea(center, radius + 0.8f, damage, 12f, PowerStun, true, critical);

            Game.Audio.Play(Sfx.Power, 0.95f);
            Game.Audio.Play(Sfx.HeavyHit, 0.8f, 0.02f);
            Game.CameraRig.AddTrauma(0.55f);
            Game.CameraRig.PunchFov(6.5f);
            Game.HitStop(0.08f, 0.015f);
            Game.Hud.FlashDamage(0f);
            GameFx.CameraFlash(0.35f, UIFactory.Hex("#FFD877"));
            Game.Hud.ShowToast("JUICIO DE ZEUS", 1.1f, UIFactory.Hex("#FFD45C"));
        }

        public void TakeDamage(float amount, Vector3 sourcePosition)
        {
            if (IsDead || IsInvulnerable || Game == null || Game.IsGameOver)
                return;

            float reduced = PlayerStats.ApplyDefense(amount);
            Health.Damage(reduced);
            invulnTimer = 0.72f;

            Vector3 away = transform.position - sourcePosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = -transform.forward;
            knockVelocity += away.normalized * 6.5f;

            attackTime = 0f;
            ComboIndex = 0;
            powerCastTimer = 0f;
            attackBuffer = 0f;

            Visuals.Flash();
            Game.Hud.FlashDamage(0.9f);
            Game.Hud.ShowDamage(transform.position + Vector3.up * 2.1f, reduced, false, true);
            Game.HitStop(0.07f, 0.03f);
            Game.CameraRig.AddTrauma(0.42f);
            Game.Audio.Play(Sfx.Hurt, 0.85f);
            GameFx.HitSpark(transform.position + Vector3.up * 1.2f, UIFactory.Hex("#FF6B72"), false);

            if (Health.IsDead)
                Die();
        }

        public void Heal(float amount)
        {
            if (Health == null || IsDead)
                return;

            Health.Heal(amount);
            GameFx.HealBurst(transform.position);
            Game.Audio.Play(Sfx.Heal, 0.6f, 0.02f);
        }

        public void HealPercent(float percent)
        {
            if (Health == null)
                return;

            Heal(Health.Max * Mathf.Clamp01(percent));
        }

        public void ResetForRun(Vector3 position)
        {
            IsDead = false;
            Health.Setup(PlayerStats.MaxHealth);

            transform.position = position;
            transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            velocity = Vector3.zero;
            knockVelocity = Vector3.zero;
            dashDirection = Vector3.forward;
            dashTimer = 0f;
            dashRechargeTimer = 0f;
            invulnTimer = 0f;
            attackTime = 0f;
            attackBuffer = 0f;
            attackLungeSpeed = 0f;
            attackHitDone = false;
            powerCastTimer = 0f;
            powerFired = false;
            ghostTimer = 0f;
            ComboIndex = 0;
            DashCharges = MaxDashCharges;
            PowerCooldown = 0f;
            if (Visuals != null)
                Visuals.ResetVisual();
        }

        private void Die()
        {
            if (IsDead)
                return;

            IsDead = true;
            velocity = Vector3.zero;
            Visuals.Die();
            Game.Audio.Play(Sfx.EnemyDeath, 0.9f, 0.05f);
            Game.OnPlayerDeath();
        }

        private void FaceDirection(Vector3 direction, float speed)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, speed);
        }

        public void Teleport(Vector3 position)
        {
            transform.position = position;
            velocity = Vector3.zero;
            knockVelocity = Vector3.zero;
            dashTimer = 0f;
            dashRechargeTimer = 0f;
            attackTime = 0f;
            attackBuffer = 0f;
            attackLungeSpeed = 0f;
            powerCastTimer = 0f;
            ComboIndex = 0;
        }

        private Vector3 ClampPosition(Vector3 position)
        {
            return Game != null ? Game.ClampPlayerPosition(position) : ClampToArena(position);
        }

        private static Vector3 ClampToArena(Vector3 position)
        {
            Vector2 flat = new Vector2(position.x, position.z);
            float radius = GameManager.ArenaRadius;
            if (flat.sqrMagnitude > radius * radius)
                flat = flat.normalized * radius;
            return new Vector3(flat.x, 0f, flat.y);
        }
    }
}
