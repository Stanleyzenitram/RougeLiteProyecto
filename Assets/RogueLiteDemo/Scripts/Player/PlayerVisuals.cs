using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Geometric placeholder hero. All parts are primitives under one hierarchy
    /// so the whole visual can be replaced by a real model later.
    /// </summary>
    public class PlayerVisuals : MonoBehaviour
    {
        private PlayerController owner;
        private MaterialLibrary mat;
        private CharacterFlash flash;

        private Transform visual;
        private CampusSprites art;
        private Transform legL;
        private Transform legR;
        private Transform armL;
        private Transform armR;
        private Transform weaponPivot;
        private Transform capePivot;
        private Transform chest;
        private Transform head;
        private TrailRenderer bladeTrail;

        private float time;
        private float walkPhase;
        private float deathTime;
        private Quaternion weaponIdle = Quaternion.Euler(18f, 32f, -34f);
        private Quaternion armIdle = Quaternion.Euler(8f, 0f, -10f);
        private Quaternion armLeftIdle = Quaternion.Euler(4f, 0f, 12f);

        public static PlayerVisuals Build(Transform parent, MaterialLibrary materials)
        {
            GameObject go = new GameObject("Visuals");
            go.transform.SetParent(parent, false);
            PlayerVisuals visuals = go.AddComponent<PlayerVisuals>();
            visuals.Construct(materials);
            return visuals;
        }

        public void Bind(PlayerController player)
        {
            owner = player;
            art = CampusSprites.Attach(visual, player.transform, player, null, Color.white, 2.65f);
            if (flash != null)
                flash.Capture();
        }

        private void Construct(MaterialLibrary materials)
        {
            mat = materials;

            // Grounding blob (does not bob with the body) -------------------------
            Geo.MeshObject("Shadow", transform.parent, Geo.CircleMesh(0.58f, 32), mat.ShadowBlob,
                new Vector3(0f, 0.022f, 0f), Vector3.one);

            visual = Geo.Empty("Body", transform, Vector3.zero).transform;
            flash = visual.gameObject.AddComponent<CharacterFlash>();

            // Legs ---------------------------------------------------------------
            legL = Geo.Empty("LegL", visual, new Vector3(-0.17f, 0.9f, 0f)).transform;
            Geo.Primitive("ThighL", legL, PrimitiveType.Capsule, mat.PlayerArmorDark,
                new Vector3(0f, -0.31f, 0f), new Vector3(0.16f, 0.32f, 0.16f));
            Geo.Primitive("BootL", legL, PrimitiveType.Cube, mat.Bronze,
                new Vector3(0f, -0.62f, 0.06f), new Vector3(0.19f, 0.14f, 0.3f));

            legR = Geo.Empty("LegR", visual, new Vector3(0.17f, 0.9f, 0f)).transform;
            Geo.Primitive("ThighR", legR, PrimitiveType.Capsule, mat.PlayerArmorDark,
                new Vector3(0f, -0.31f, 0f), new Vector3(0.16f, 0.32f, 0.16f));
            Geo.Primitive("BootR", legR, PrimitiveType.Cube, mat.Bronze,
                new Vector3(0f, -0.62f, 0.06f), new Vector3(0.19f, 0.14f, 0.3f));

            // Torso and skirt -----------------------------------------------------
            Geo.Primitive("Pelvis", visual, PrimitiveType.Cube, mat.PlayerArmorDark,
                new Vector3(0f, 0.98f, 0f), new Vector3(0.36f, 0.22f, 0.3f));
            Geo.Primitive("Torso", visual, PrimitiveType.Capsule, mat.PlayerArmor,
                new Vector3(0f, 1.38f, 0f), new Vector3(0.52f, 0.46f, 0.42f));

            chest = Geo.Primitive("Chest", visual, PrimitiveType.Cube, mat.Bronze,
                new Vector3(0f, 1.52f, 0.12f), new Vector3(0.46f, 0.4f, 0.2f), new Vector3(-7f, 0f, 0f)).transform;

            Geo.Primitive("Belt", visual, PrimitiveType.Cylinder, mat.Gold,
                new Vector3(0f, 1.04f, 0f), new Vector3(0.48f, 0.055f, 0.38f));

            // Shoulders -----------------------------------------------------------
            Geo.Primitive("ShoulderL", visual, PrimitiveType.Sphere, mat.Bronze,
                new Vector3(-0.39f, 1.67f, 0f), new Vector3(0.3f, 0.26f, 0.3f));
            Geo.Primitive("ShoulderR", visual, PrimitiveType.Sphere, mat.Bronze,
                new Vector3(0.39f, 1.67f, 0f), new Vector3(0.3f, 0.26f, 0.3f));

            // Head and helmet -----------------------------------------------------
            Geo.Primitive("Neck", visual, PrimitiveType.Cylinder, mat.PlayerArmorDark,
                new Vector3(0f, 1.85f, 0f), new Vector3(0.17f, 0.06f, 0.17f));
            head = Geo.Primitive("Head", visual, PrimitiveType.Sphere, mat.PlayerArmor,
                new Vector3(0f, 2.02f, 0f), new Vector3(0.36f, 0.36f, 0.36f)).transform;
            Geo.Primitive("Visor", head, PrimitiveType.Cube, mat.PlayerAccent,
                new Vector3(0f, 0.01f, 0.17f), new Vector3(0.24f, 0.045f, 0.03f));
            Geo.Primitive("Crest", head, PrimitiveType.Cube, mat.PlayerCape,
                new Vector3(0f, 0.18f, -0.02f), new Vector3(0.06f, 0.18f, 0.27f), new Vector3(18f, 0f, 0f));
            Geo.Primitive("HelmetBand", head, PrimitiveType.Cylinder, mat.Gold,
                new Vector3(0f, 0.04f, 0f), new Vector3(0.375f, 0.02f, 0.375f));

            // Cape ----------------------------------------------------------------
            capePivot = Geo.Empty("CapePivot", visual, new Vector3(0f, 1.72f, -0.2f)).transform;
            Geo.Primitive("CapeTop", capePivot, PrimitiveType.Cube, mat.PlayerCape,
                new Vector3(0f, -0.26f, 0f), new Vector3(0.5f, 0.54f, 0.045f));
            Geo.Primitive("CapeBottom", capePivot, PrimitiveType.Cube, mat.PlayerCapeDark,
                new Vector3(0f, -0.74f, -0.07f), new Vector3(0.42f, 0.48f, 0.04f), new Vector3(9f, 0f, 0f));

            // Arms ----------------------------------------------------------------
            armL = Geo.Empty("ArmLPivot", visual, new Vector3(-0.45f, 1.58f, 0f)).transform;
            armL.localRotation = armLeftIdle;
            Geo.Primitive("ArmL", armL, PrimitiveType.Capsule, mat.PlayerArmorDark,
                new Vector3(0f, -0.3f, 0f), new Vector3(0.15f, 0.31f, 0.15f));
            Geo.Primitive("HandL", armL, PrimitiveType.Sphere, mat.Bronze,
                new Vector3(0f, -0.62f, 0.02f), new Vector3(0.16f, 0.16f, 0.16f));

            armR = Geo.Empty("ArmRPivot", visual, new Vector3(0.45f, 1.58f, 0f)).transform;
            armR.localRotation = armIdle;
            Geo.Primitive("ArmR", armR, PrimitiveType.Capsule, mat.PlayerArmorDark,
                new Vector3(0f, -0.3f, 0f), new Vector3(0.15f, 0.31f, 0.15f));
            Geo.Primitive("HandR", armR, PrimitiveType.Sphere, mat.Bronze,
                new Vector3(0f, -0.62f, 0.02f), new Vector3(0.16f, 0.16f, 0.16f));

            // Sword ---------------------------------------------------------------
            weaponPivot = Geo.Empty("WeaponPivot", armR, new Vector3(0f, -0.66f, 0.04f)).transform;
            weaponPivot.localRotation = weaponIdle;

            Geo.Primitive("Grip", weaponPivot, PrimitiveType.Cylinder, mat.PlayerArmorDark,
                new Vector3(0f, 0f, 0.08f), new Vector3(0.055f, 0.13f, 0.055f), new Vector3(90f, 0f, 0f));
            Geo.Primitive("Guard", weaponPivot, PrimitiveType.Cube, mat.Gold,
                new Vector3(0f, 0f, 0.23f), new Vector3(0.28f, 0.055f, 0.1f));
            Geo.Primitive("Blade", weaponPivot, PrimitiveType.Cube, mat.Blade,
                new Vector3(0f, 0f, 0.84f), new Vector3(0.09f, 0.03f, 1.15f));
            Geo.Primitive("BladeRune", weaponPivot, PrimitiveType.Cube, mat.PlayerAccent,
                new Vector3(0f, 0.023f, 0.86f), new Vector3(0.022f, 0.009f, 0.95f));
            Geo.MeshObject("BladeTip", weaponPivot, Geo.ConeMesh(0.062f, 0.24f, 8), mat.Blade,
                new Vector3(0f, 0f, 1.41f), Vector3.one, new Vector3(90f, 0f, 0f));

            Transform tip = Geo.Empty("TrailTip", weaponPivot, new Vector3(0f, 0f, 1.58f)).transform;
            bladeTrail = tip.gameObject.AddComponent<TrailRenderer>();
            bladeTrail.time = 0.12f;
            bladeTrail.minVertexDistance = 0.045f;
            bladeTrail.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.16f), new Keyframe(0.6f, 0.09f), new Keyframe(1f, 0f));
            bladeTrail.colorGradient = MakeTrailGradient();
            bladeTrail.material = mat.GlowInstance(mat.CyanGlow, UIFactory.Hex("#9BF2FF"), 2.6f);
            bladeTrail.alignment = LineAlignment.View;
            bladeTrail.textureMode = LineTextureMode.Stretch;
            bladeTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bladeTrail.receiveShadows = false;
            bladeTrail.emitting = false;
            bladeTrail.Clear();

            // Faint hero light ----------------------------------------------------
            GameObject glow = new GameObject("HeroLight");
            glow.transform.SetParent(visual, false);
            glow.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = UIFactory.Hex("#56D9FF");
            light.intensity = 2.2f;
            light.range = 3.8f;
            light.shadows = LightShadows.None;

            visual.localPosition = Vector3.zero;
        }

        private static Gradient MakeTrailGradient()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(UIFactory.Hex("#8CEEFF"), 0.4f),
                    new GradientColorKey(UIFactory.Hex("#2A9BFF"), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(0.6f, 0.7f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        public void Flash()
        {
            art?.Flash();
            if (flash != null)
                flash.Flash(1f, UIFactory.Hex("#FF5A62"));
        }

        public void Die()
        {
            if (bladeTrail != null)
                bladeTrail.emitting = false;
        }

        public void ResetVisual()
        {
            deathTime = 0f;
            walkPhase = 0f;

            if (visual != null)
            {
                visual.localPosition = Vector3.zero;
                visual.localRotation = Quaternion.identity;
            }

            if (legL != null) legL.localRotation = Quaternion.identity;
            if (legR != null) legR.localRotation = Quaternion.identity;
            if (armL != null) armL.localRotation = armLeftIdle;
            if (armR != null) armR.localRotation = armIdle;
            if (weaponPivot != null) weaponPivot.localRotation = weaponIdle;
            if (capePivot != null) capePivot.localRotation = Quaternion.identity;

            if (bladeTrail != null)
            {
                bladeTrail.emitting = false;
                bladeTrail.Clear();
            }

            if (flash != null)
                flash.ResetFlash();
        }

        private void Update()
        {
            if (owner == null || visual == null)
                return;

            float dt = Time.deltaTime;
            time += dt;

            if (owner.IsDead)
            {
                deathTime += dt;
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(deathTime / 0.5f));
                visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(82f, 0f, 0f), fall);
                visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(0f, 0.08f, 0f), fall);
                if (bladeTrail != null)
                    bladeTrail.emitting = false;
                return;
            }

            float speed = owner.PlanarVelocity.magnitude;
            float speed01 = Mathf.Clamp01(speed / 6.6f);
            bool dashing = owner.IsDashing;
            bool attacking = owner.IsAttacking;
            bool power = owner.IsPowerCasting;

            walkPhase += dt * (5.2f + speed * 1.7f);
            float idle = Mathf.Sin(time * 1.9f) * 0.5f + 0.5f;
            float bob = Mathf.Sin(time * 2.1f) * 0.012f * (1f - speed01) +
                        Mathf.Sin(walkPhase * 2f) * 0.028f * speed01;

            visual.localPosition = Vector3.Lerp(visual.localPosition,
                new Vector3(0f, bob + (dashing ? -0.05f : 0f), 0f), 1f - Mathf.Exp(-18f * dt));

            float lean = speed01 * 6f + (dashing ? 8f : 0f);
            float twist = 0f;

            if (attacking)
            {
                float p = owner.AttackProgress;
                if (owner.ComboIndex == 0)
                    twist = Mathf.Lerp(-20f, 24f, SmoothStep(p)) * Mathf.Sin(p * Mathf.PI);
                else if (owner.ComboIndex == 1)
                    twist = Mathf.Lerp(20f, -24f, SmoothStep(p)) * Mathf.Sin(p * Mathf.PI);
            }

            visual.localRotation = Quaternion.Slerp(visual.localRotation,
                Quaternion.Euler(lean, twist, dashing ? 5f : 0f), 1f - Mathf.Exp(-16f * dt));

            // Legs ---------------------------------------------------------------
            float legSwing = dashing ? -22f : Mathf.Sin(walkPhase) * 34f * speed01;
            float legSwingOther = dashing ? 22f : Mathf.Sin(walkPhase + Mathf.PI) * 34f * speed01;
            legL.localRotation = Quaternion.Slerp(legL.localRotation,
                Quaternion.Euler(legSwing, 0f, 0f), 1f - Mathf.Exp(-20f * dt));
            legR.localRotation = Quaternion.Slerp(legR.localRotation,
                Quaternion.Euler(legSwingOther, 0f, 0f), 1f - Mathf.Exp(-20f * dt));

            // Cape ---------------------------------------------------------------
            float capeAngle = -3f - speed01 * 15f - (dashing ? 12f : 0f) +
                              Mathf.Sin(time * 3.2f) * 2.2f;
            capePivot.localRotation = Quaternion.Slerp(capePivot.localRotation,
                Quaternion.Euler(capeAngle, Mathf.Sin(time * 2.2f) * 3f, Mathf.Sin(time * 1.7f) * 2.5f),
                1f - Mathf.Exp(-10f * dt));

            // Arms and weapon ------------------------------------------------------
            Quaternion weaponTarget = weaponIdle;
            Quaternion armRightTarget = armIdle;
            Quaternion armLeftTarget = armLeftIdle;

            if (power)
            {
                float pulse = Mathf.Sin(Time.unscaledTime * 30f) * 2f;
                weaponTarget = Quaternion.Euler(-84f + pulse, 0f, 0f);
                armRightTarget = Quaternion.Euler(-74f, 0f, -8f);
                armLeftTarget = Quaternion.Euler(-58f, 0f, 22f);
            }
            else if (attacking)
            {
                int combo = owner.ComboIndex;
                float p = owner.AttackProgress;
                float swing = Mathf.Clamp01(Mathf.InverseLerp(0.08f, 0.78f, p));
                float eased = SmoothStep(swing);

                if (combo == 0)
                {
                    weaponTarget = Quaternion.Euler(-12f, Mathf.Lerp(125f, -105f, eased), -24f);
                    armRightTarget = Quaternion.Euler(-10f, Mathf.Lerp(45f, -30f, eased), -4f);
                }
                else if (combo == 1)
                {
                    weaponTarget = Quaternion.Euler(10f, Mathf.Lerp(-118f, 112f, eased), 26f);
                    armRightTarget = Quaternion.Euler(-4f, Mathf.Lerp(-38f, 40f, eased), -2f);
                }
                else
                {
                    weaponTarget = Quaternion.Euler(Mathf.Lerp(-105f, 68f, eased), 0f, 0f);
                    armRightTarget = Quaternion.Euler(Mathf.Lerp(-82f, 48f, eased), 0f, -4f);
                    armLeftTarget = Quaternion.Euler(Mathf.Lerp(-62f, 38f, eased), 0f, 18f);
                }
            }
            else
            {
                float sway = Mathf.Sin(walkPhase) * 5f * speed01;
                armRightTarget = Quaternion.Euler(8f + sway, 0f, -10f);
                armLeftTarget = Quaternion.Euler(4f - sway, 0f, 12f);
                weaponTarget = weaponIdle;
            }

            float blend = 1f - Mathf.Exp(-(attacking || power ? 26f : 12f) * dt);
            weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, weaponTarget, blend);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, armRightTarget, blend);
            armL.localRotation = Quaternion.Slerp(armL.localRotation, armLeftTarget, blend);

            if (head != null)
                head.localRotation = Quaternion.Slerp(head.localRotation,
                    Quaternion.Euler(0f, twist * 0.25f, 0f), 1f - Mathf.Exp(-10f * dt));

            if (bladeTrail != null)
            {
                bool emit = (attacking && owner.AttackProgress > 0.12f && owner.AttackProgress < 0.8f) || power;
                if (emit && !bladeTrail.emitting)
                    bladeTrail.Clear();
                bladeTrail.emitting = emit;
            }
        }

        private static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void OnDestroy()
        {
            if (bladeTrail != null && bladeTrail.material != null)
                DemoAssets.Release(bladeTrail.material);
        }
    }
}
