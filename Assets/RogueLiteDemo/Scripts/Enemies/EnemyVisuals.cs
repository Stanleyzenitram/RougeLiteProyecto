using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Geometric wraith: cloak cone, octahedron head, glowing core and a
    /// ground telegraph that bakes the lunge direction into the silhouette.
    /// </summary>
    public class EnemyVisuals : MonoBehaviour
    {
        private EnemyController owner;
        private MaterialLibrary mat;
        private CharacterFlash flash;

        private Transform visual;
        private CampusSprites art;
        private Transform head;
        private Transform core;
        private Transform armL;
        private Transform armR;
        private Transform cloak;
        private Transform barRoot;
        private Transform barFill;
        private Transform telegraph;
        private Transform spawnRing;
        private Material telegraphMat;
        private Material spawnRingMat;
        private Material coreMat;
        private Material crownMat;
        private Light coreLight;
        private EnemyDefinition definition;
        private bool elite;
        private float baseScale = 1f;

        private float time;
        private float bobSeed;
        private bool hidden;

        public static EnemyVisuals Build(Transform parent, MaterialLibrary materials,
            EnemyDefinition enemyDefinition = null, bool isElite = false)
        {
            GameObject go = new GameObject("Visuals");
            go.transform.SetParent(parent, false);
            EnemyVisuals visuals = go.AddComponent<EnemyVisuals>();
            visuals.definition = enemyDefinition;
            visuals.elite = isElite;
            visuals.Construct(materials);
            return visuals;
        }

        public void Bind(EnemyController enemy)
        {
            owner = enemy;
            art = CampusSprites.Attach(visual, enemy.transform, null, enemy.Definition, Color.white, 2.35f);
            if (flash != null)
                flash.Capture();
        }

        private void Construct(MaterialLibrary materials)
        {
            mat = materials;
            bobSeed = Random.Range(0f, 10f);

            Geo.MeshObject("Shadow", transform.parent, Geo.CircleMesh(0.72f, 32), mat.ShadowBlob,
                new Vector3(0f, 0.024f, 0f), Vector3.one);

            visual = Geo.Empty("Wraith", transform, Vector3.zero).transform;
            flash = visual.gameObject.AddComponent<CharacterFlash>();
            baseScale = (definition != null ? definition.bodyScale : 1f) * (elite ? 1.12f : 1f);
            visual.localScale = Vector3.one * baseScale;

            if (elite)
            {
                crownMat = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFD45C"), 3.4f, 1f);
                Geo.MeshObject("EliteCrown", visual, Geo.RingMesh(0.62f, 0.78f, 40), crownMat,
                    new Vector3(0f, 2.42f, 0f), Vector3.one, new Vector3(90f, 0f, 0f));
            }

            // Cloak / lower body --------------------------------------------------
            cloak = Geo.MeshObject("Cloak", visual, Geo.ConeMesh(0.64f, 1.62f, 7), mat.EnemyCloth,
                new Vector3(0f, 0.3f, 0f), Vector3.one).transform;

            for (int i = 0; i < 7; i++)
            {
                float angle = i / 7f * Mathf.PI * 2f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 0.48f, 0.42f, Mathf.Sin(angle) * 0.48f);
                GameObject shard = Geo.MeshObject("Tatter" + i, visual, Geo.ConeMesh(0.11f, 0.55f, 4), mat.EnemyCloth,
                    position, new Vector3(1f, 1f, 0.45f), new Vector3(90f, -angle * Mathf.Rad2Deg, 0f));
                shard.transform.localRotation = Quaternion.Euler(90f, -angle * Mathf.Rad2Deg, 0f);
            }

            // Torso and core ------------------------------------------------------
            Geo.Primitive("Torso", visual, PrimitiveType.Sphere, mat.EnemyBody,
                new Vector3(0f, 1.45f, 0f), new Vector3(0.66f, 0.82f, 0.52f));

            core = Geo.Primitive("Core", visual, PrimitiveType.Sphere, mat.EnemyCore,
                new Vector3(0f, 1.42f, 0.26f), new Vector3(0.24f, 0.24f, 0.24f)).transform;

            if (definition != null)
            {
                coreMat = mat.GlowInstance(mat.WhiteGlow, definition.Core, 3.6f, 1f);
                Renderer coreRenderer = core.GetComponent<Renderer>();
                if (coreRenderer != null)
                    coreRenderer.sharedMaterial = coreMat;
            }

            GameObject coreGlow = new GameObject("CoreLight");
            coreGlow.transform.SetParent(visual, false);
            coreGlow.transform.localPosition = new Vector3(0f, 1.42f, 0.45f);
            coreLight = coreGlow.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.color = definition != null ? definition.Core : UIFactory.Hex("#FF6A1A");
            coreLight.intensity = 4.2f;
            coreLight.range = 5f;
            coreLight.shadows = LightShadows.None;

            // Shoulder spikes -----------------------------------------------------
            Geo.MeshObject("SpikeL", visual, Geo.ConeMesh(0.13f, 0.55f, 5), mat.EnemyBodyLight,
                new Vector3(-0.47f, 1.62f, 0f), Vector3.one, new Vector3(0f, 0f, 62f));
            Geo.MeshObject("SpikeR", visual, Geo.ConeMesh(0.13f, 0.55f, 5), mat.EnemyBodyLight,
                new Vector3(0.47f, 1.62f, 0f), Vector3.one, new Vector3(0f, 0f, -62f));

            // Head ----------------------------------------------------------------
            head = Geo.MeshObject("Head", visual, Geo.OctahedronMesh(0.34f), mat.EnemyBodyLight,
                new Vector3(0f, 2.05f, 0f), new Vector3(1f, 1.15f, 1f)).transform;

            Geo.Primitive("EyeL", head, PrimitiveType.Sphere, mat.EnemyEye,
                new Vector3(-0.1f, 0.02f, 0.27f), new Vector3(0.075f, 0.05f, 0.06f));
            Geo.Primitive("EyeR", head, PrimitiveType.Sphere, mat.EnemyEye,
                new Vector3(0.1f, 0.02f, 0.27f), new Vector3(0.075f, 0.05f, 0.06f));

            for (int i = -1; i <= 1; i++)
            {
                Geo.MeshObject("Horn" + i, head, Geo.ConeMesh(0.055f, 0.42f, 4), mat.EnemyBody,
                    new Vector3(i * 0.12f, 0.26f, 0f), Vector3.one,
                    new Vector3(0f, 0f, -i * 24f));
            }

            // Arms ----------------------------------------------------------------
            armL = Geo.Empty("ArmL", visual, new Vector3(-0.5f, 1.66f, 0f)).transform;
            Geo.Primitive("ArmLMesh", armL, PrimitiveType.Capsule, mat.EnemyBody,
                new Vector3(0f, -0.42f, 0f), new Vector3(0.105f, 0.42f, 0.105f));
            Geo.Primitive("HandL", armL, PrimitiveType.Sphere, mat.EnemyBodyLight,
                new Vector3(0f, -0.86f, 0f), new Vector3(0.17f, 0.12f, 0.17f));
            Geo.MeshObject("ClawL", armL, Geo.ConeMesh(0.045f, 0.24f, 4), mat.EnemyBodyLight,
                new Vector3(0f, -0.98f, 0.02f), Vector3.one, new Vector3(180f, 0f, 0f));

            armR = Geo.Empty("ArmR", visual, new Vector3(0.5f, 1.66f, 0f)).transform;
            Geo.Primitive("ArmRMesh", armR, PrimitiveType.Capsule, mat.EnemyBody,
                new Vector3(0f, -0.42f, 0f), new Vector3(0.105f, 0.42f, 0.105f));
            Geo.Primitive("HandR", armR, PrimitiveType.Sphere, mat.EnemyBodyLight,
                new Vector3(0f, -0.86f, 0f), new Vector3(0.17f, 0.12f, 0.17f));
            Geo.MeshObject("ClawR", armR, Geo.ConeMesh(0.045f, 0.24f, 4), mat.EnemyBodyLight,
                new Vector3(0f, -0.98f, 0.02f), Vector3.one, new Vector3(180f, 0f, 0f));

            // Floating health bar -------------------------------------------------
            barRoot = Geo.Empty("HealthBar", transform, new Vector3(0f, 2.9f, 0f)).transform;
            barRoot.gameObject.AddComponent<Billboard>();

            Geo.MeshObject("BarBack", barRoot, Geo.QuadMesh(), mat.HealthBarBack,
                Vector3.zero, new Vector3(1.48f, 0.12f, 1f));

            GameObject fill = Geo.MeshObject("BarFill", barRoot, Geo.QuadMesh(), mat.HealthBarEnemy,
                new Vector3(0f, 0f, 0.003f), new Vector3(1.38f, 0.06f, 1f));
            barFill = fill.transform;

            // Telegraph -----------------------------------------------------------
            telegraphMat = mat.GlowInstance(mat.Telegraph, UIFactory.Hex("#FF3B30"), 2.6f, 0f);
            telegraph = Geo.MeshObject("Telegraph", transform,
                Geo.ArcMesh(0.45f, 4.35f, 58f, 28), telegraphMat,
                new Vector3(0f, 0.04f, 0f), Vector3.one).transform;
            telegraph.gameObject.SetActive(false);

            // Spawn ring ----------------------------------------------------------
            spawnRingMat = mat.GlowInstance(mat.PurpleGlow,
                definition != null ? definition.Accent : UIFactory.Hex("#A16BFF"), 2.8f, 1f);
            spawnRing = Geo.MeshObject("SpawnRing", transform,
                Geo.RingMesh(0.82f, 1f, 48), spawnRingMat,
                new Vector3(0f, 0.035f, 0f), new Vector3(0.3f, 1f, 0.3f)).transform;
        }

        public void HideSpawnRing()
        {
            if (spawnRing != null)
                spawnRing.gameObject.SetActive(false);
        }

        public void Flash(float strength)
        {
            art?.Flash();
            if (flash != null)
                flash.Flash(strength, UIFactory.Hex("#FFD8A8"));
        }

        public void Die()
        {
            if (hidden)
                return;

            hidden = true;
            if (visual != null)
                visual.gameObject.SetActive(false);
            if (barRoot != null)
                barRoot.gameObject.SetActive(false);
            if (telegraph != null)
                telegraph.gameObject.SetActive(false);
            if (spawnRing != null)
                spawnRing.gameObject.SetActive(false);
            if (coreLight != null)
                coreLight.enabled = false;
        }

        private void Update()
        {
            if (owner == null || visual == null || hidden)
                return;

            float dt = Time.deltaTime;
            time += dt;

            float spawn = owner.SpawnProgress;
            bool spawning = owner.State == EnemyState.Spawning;
            float spawnEase = SmoothStep(spawn);
            float bob = Mathf.Sin(time * 2.3f + bobSeed) * 0.075f +
                        Mathf.Sin(time * 3.9f + bobSeed) * 0.018f;

            visual.localPosition = new Vector3(0f, bob - (1f - spawnEase) * 1.35f, 0f);
            visual.localScale = Vector3.one * (baseScale * Mathf.Lerp(0.3f, 1f, spawnEase));

            if (spawnRing != null)
            {
                spawnRing.gameObject.SetActive(spawning);
                if (spawning)
                {
                    float s = Mathf.Lerp(0.35f, 2.5f, spawn);
                    spawnRing.localScale = new Vector3(s, 1f, s);
                    spawnRingMat.SetFloat("_Alpha", 1f - spawn);
                }
            }

            if (barRoot != null)
                barRoot.gameObject.SetActive(!spawning);

            Vector3 lean = Vector3.zero;
            float jitter = 0f;

            switch (owner.State)
            {
                case EnemyState.Windup:
                    lean = new Vector3(-13f, 0f, 0f);
                    break;
                case EnemyState.Lunge:
                    lean = new Vector3(24f, 0f, 0f);
                    break;
                case EnemyState.Recover:
                    lean = new Vector3(7f, 0f, 0f);
                    break;
                case EnemyState.Stagger:
                    jitter = Mathf.Sin(Time.unscaledTime * 48f) * 5f;
                    lean = new Vector3(-6f, 0f, jitter);
                    break;
            }

            visual.localRotation = Quaternion.Slerp(visual.localRotation,
                Quaternion.Euler(lean.x, 0f, lean.z), 1f - Mathf.Exp(-14f * dt));

            float armSwing = Mathf.Sin(time * 2.6f + bobSeed) * 9f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation,
                Quaternion.Euler(armSwing, 0f, 14f), 1f - Mathf.Exp(-8f * dt));
            armR.localRotation = Quaternion.Slerp(armR.localRotation,
                Quaternion.Euler(-armSwing, 0f, -14f), 1f - Mathf.Exp(-8f * dt));

            if (cloak != null)
            {
                float flare = owner.State == EnemyState.Lunge ? 12f : 0f;
                cloak.localScale = Vector3.Lerp(cloak.localScale,
                    new Vector3(1f + flare * 0.02f, 1f, 1f + flare * 0.02f), 1f - Mathf.Exp(-10f * dt));
            }

            float windup = owner.WindupProgress;
            float pulse = Mathf.Sin(Time.unscaledTime * (owner.State == EnemyState.Windup ? 22f : 3.4f));
            float coreScale = 1f + pulse * 0.06f + windup * 0.35f;
            core.localScale = new Vector3(0.24f, 0.24f, 0.24f) * coreScale;

            if (coreLight != null)
            {
                float targetIntensity = 4.2f + windup * 8f + pulse * 0.5f;
                coreLight.intensity = Mathf.Lerp(coreLight.intensity, targetIntensity, 1f - Mathf.Exp(-10f * dt));
                coreLight.range = 5f + windup * 2f;
            }

            if (telegraph != null)
            {
                bool showTelegraph = owner.State == EnemyState.Windup;
                telegraph.gameObject.SetActive(showTelegraph);
                if (showTelegraph)
                {
                    float t = owner.WindupProgress;
                    float scale = Mathf.Lerp(0.45f, 1f, SmoothStep(t));
                    telegraph.localScale = new Vector3(1f, 1f, scale);
                    float alpha = (0.25f + t * 0.7f) * (0.75f + Mathf.Sin(Time.unscaledTime * 26f) * 0.25f);
                    telegraphMat.SetFloat("_Alpha", alpha);
                }
            }

            if (barFill != null && owner.Health != null)
            {
                float hp = owner.Health.Normalized;
                barFill.localScale = new Vector3(1.38f * hp, 0.06f, 1f);
                barFill.localPosition = new Vector3(-0.69f * (1f - hp), 0f, 0.003f);
            }

            if (spawning)
            {
                float shake = Mathf.Sin(Time.unscaledTime * 30f) * 1.5f * (1f - spawn);
                visual.localRotation *= Quaternion.Euler(0f, 0f, shake);
            }
        }

        private static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void OnDestroy()
        {
            if (telegraphMat != null)
                DemoAssets.Release(telegraphMat);
            if (spawnRingMat != null)
                DemoAssets.Release(spawnRingMat);
            if (coreMat != null)
                DemoAssets.Release(coreMat);
            if (crownMat != null)
                DemoAssets.Release(crownMat);
        }
    }
}
