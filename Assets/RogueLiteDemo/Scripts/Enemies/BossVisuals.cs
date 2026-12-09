using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Geometric professor: long robe, mortarboard, glowing subject core and
    /// orbiting shards that pulse while the boss charges an attack.
    /// </summary>
    public class BossVisuals : MonoBehaviour
    {
        private BossController owner;
        private CharacterFlash flash;

        private Transform visual;
        private CampusSprites art;
        private Transform shadow;
        private Transform head;
        private Transform hat;
        private Transform armL;
        private Transform armR;
        private Transform core;
        private Transform spawnRing;
        private readonly List<Transform> shards = new List<Transform>();
        private readonly List<Material> materials = new List<Material>();
        private Material coreMaterial;
        private Material spawnRingMaterial;
        private Light coreLight;
        private float time;
        private float bobSeed;
        private bool hidden;

        public static BossVisuals Build(Transform parent, MaterialLibrary mat, Color accent)
        {
            GameObject go = new GameObject("BossVisuals");
            go.transform.SetParent(parent, false);
            BossVisuals visuals = go.AddComponent<BossVisuals>();
            visuals.Construct(mat, accent);
            return visuals;
        }

        public void Bind(BossController boss)
        {
            owner = boss;
            art = CampusSprites.Attach(visual, boss.transform, null, null,
                Color.Lerp(Color.white, boss.Zone.Accent, 0.55f), 3.8f);
            art.BindProfessor(boss);
            if (flash != null)
                flash.Capture();
        }

        private void Construct(MaterialLibrary mat, Color accent)
        {
            bobSeed = Random.Range(0f, 10f);
            coreMaterial = mat.GlowInstance(mat.WhiteGlow, accent, 3.4f, 1f);
            materials.Add(coreMaterial);
            Material shardMaterial = mat.GlowInstance(mat.WhiteGlow, accent, 2.2f, 0.9f);
            materials.Add(shardMaterial);

            shadow = Geo.MeshObject("Shadow", transform, Geo.CircleMesh(1.45f, 40), mat.ShadowBlob,
                new Vector3(0f, 0.026f, 0f), Vector3.one).transform;

            visual = Geo.Empty("Professor", transform, Vector3.zero).transform;
            flash = visual.gameObject.AddComponent<CharacterFlash>();

            // Robe -----------------------------------------------------------------
            Geo.MeshObject("Robe", visual, Geo.ConeMesh(1.05f, 2.7f, 8), mat.EnemyCloth,
                new Vector3(0f, 1.35f, 0f), Vector3.one);
            Geo.Primitive("RobeHem", visual, PrimitiveType.Cylinder, mat.Gold,
                new Vector3(0f, 0.18f, 0f), new Vector3(1.22f, 0.09f, 1.22f));
            Geo.Primitive("Stole", visual, PrimitiveType.Cube, mat.Gold,
                new Vector3(0f, 2.1f, 0.38f), new Vector3(0.24f, 1.2f, 0.05f));

            // Torso -----------------------------------------------------------------
            Geo.Primitive("Torso", visual, PrimitiveType.Sphere, mat.EnemyBody,
                new Vector3(0f, 2.5f, 0f), new Vector3(1.05f, 1.15f, 0.82f));

            core = Geo.Primitive("Core", visual, PrimitiveType.Sphere, coreMaterial,
                new Vector3(0f, 2.55f, 0.5f), new Vector3(0.34f, 0.34f, 0.34f)).transform;

            GameObject coreGlow = new GameObject("CoreLight");
            coreGlow.transform.SetParent(visual, false);
            coreGlow.transform.localPosition = new Vector3(0f, 2.55f, 0.75f);
            coreLight = coreGlow.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.color = accent;
            coreLight.intensity = 5f;
            coreLight.range = 7f;
            coreLight.shadows = LightShadows.None;

            // Arms ------------------------------------------------------------------
            armL = Geo.Empty("ArmL", visual, new Vector3(-0.95f, 2.75f, 0f)).transform;
            Geo.Primitive("SleeveL", armL, PrimitiveType.Capsule, mat.EnemyCloth,
                new Vector3(0f, -0.55f, 0f), new Vector3(0.2f, 0.55f, 0.2f),
                new Vector3(0f, 0f, 18f));
            Geo.Primitive("HandL", armL, PrimitiveType.Sphere, mat.EnemyBodyLight,
                new Vector3(0f, -1.12f, 0f), new Vector3(0.19f, 0.15f, 0.19f));

            armR = Geo.Empty("ArmR", visual, new Vector3(0.95f, 2.75f, 0f)).transform;
            Geo.Primitive("SleeveR", armR, PrimitiveType.Capsule, mat.EnemyCloth,
                new Vector3(0f, -0.55f, 0f), new Vector3(0.2f, 0.55f, 0.2f),
                new Vector3(0f, 0f, -18f));
            Geo.Primitive("HandR", armR, PrimitiveType.Sphere, mat.EnemyBodyLight,
                new Vector3(0f, -1.12f, 0f), new Vector3(0.19f, 0.15f, 0.19f));

            // Book held in the right hand ------------------------------------------
            Transform book = Geo.Empty("Book", armR, new Vector3(0f, -1.2f, 0.18f)).transform;
            Geo.Primitive("Cover", book, PrimitiveType.Cube, mat.Bronze,
                Vector3.zero, new Vector3(0.52f, 0.1f, 0.38f));
            Geo.Primitive("Pages", book, PrimitiveType.Cube, mat.StoneLight,
                new Vector3(0f, 0.06f, 0f), new Vector3(0.46f, 0.04f, 0.32f));
            Geo.Primitive("Rune", book, PrimitiveType.Cube, coreMaterial,
                new Vector3(0f, 0.09f, 0f), new Vector3(0.3f, 0.02f, 0.2f));

            // Head and mortarboard -------------------------------------------------
            head = Geo.MeshObject("Head", visual, Geo.OctahedronMesh(0.5f), mat.EnemyBodyLight,
                new Vector3(0f, 3.65f, 0f), new Vector3(1f, 1.1f, 1f)).transform;
            Geo.Primitive("EyeL", head, PrimitiveType.Sphere, coreMaterial,
                new Vector3(-0.16f, 0.02f, 0.4f), new Vector3(0.1f, 0.06f, 0.06f));
            Geo.Primitive("EyeR", head, PrimitiveType.Sphere, coreMaterial,
                new Vector3(0.16f, 0.02f, 0.4f), new Vector3(0.1f, 0.06f, 0.06f));

            hat = Geo.Empty("Mortarboard", visual, new Vector3(0f, 4.15f, 0f)).transform;
            Geo.Primitive("Board", hat, PrimitiveType.Cube, mat.EnemyCloth,
                Vector3.zero, new Vector3(1.55f, 0.1f, 1.55f), new Vector3(0f, 45f, 0f));
            Geo.Primitive("Cap", hat, PrimitiveType.Cylinder, mat.EnemyCloth,
                new Vector3(0f, -0.12f, 0f), new Vector3(0.55f, 0.1f, 0.55f));
            Geo.Primitive("Button", hat, PrimitiveType.Sphere, mat.Gold,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.09f, 0.05f, 0.09f));
            Geo.Primitive("Tassel", hat, PrimitiveType.Cube, mat.Gold,
                new Vector3(0.58f, -0.22f, 0.34f), new Vector3(0.045f, 0.5f, 0.045f),
                new Vector3(0f, 0f, -12f));

            // Orbiting shards ------------------------------------------------------
            for (int i = 0; i < 4; i++)
            {
                GameObject shard = Geo.MeshObject("Shard" + i, visual, Geo.OctahedronMesh(1f),
                    shardMaterial, Vector3.zero, new Vector3(0.13f, 0.26f, 0.13f));
                shards.Add(shard.transform);
            }

            // Spawn ring -----------------------------------------------------------
            spawnRingMaterial = mat.GlowInstance(mat.WhiteGlow, accent, 3.2f, 1f);
            materials.Add(spawnRingMaterial);
            spawnRing = Geo.MeshObject("SpawnRing", transform, Geo.RingMesh(0.9f, 1f, 64),
                spawnRingMaterial, new Vector3(0f, 0.04f, 0f), new Vector3(3f, 1f, 3f)).transform;
        }

        public void Flash(float strength)
        {
            art?.Flash();
            if (flash != null)
                flash.Flash(strength, UIFactory.Hex("#FFF0C8"));
        }

        public void Die()
        {
            if (hidden)
                return;

            hidden = true;
            if (visual != null && owner.Zone.IsFinal)
                visual.gameObject.SetActive(false);
            if (shadow != null)
                shadow.gameObject.SetActive(false);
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
            float spawnEase = SmoothStep(spawn);
            bool spawning = owner.State == BossState.Spawning;

            float bob = Mathf.Sin(time * 1.7f + bobSeed) * 0.11f +
                        Mathf.Sin(time * 2.9f + bobSeed) * 0.03f;
            visual.localPosition = new Vector3(0f, bob - (1f - spawnEase) * 2.4f, 0f);
            visual.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, spawnEase);

            if (shadow != null)
                shadow.localScale = new Vector3(1f, 1f, 1f) * Mathf.Lerp(0.3f, 1f, spawnEase);

            if (spawnRing != null)
            {
                spawnRing.gameObject.SetActive(spawning);
                if (spawning)
                {
                    float s = Mathf.Lerp(1.2f, 5.2f, spawn);
                    spawnRing.localScale = new Vector3(s, 1f, s);
                    spawnRingMaterial.SetFloat("_Alpha", 1f - spawn);
                }
            }

            float charge = owner.ChargeProgress;
            float pulse = Mathf.Sin(Time.unscaledTime * (charge > 0f ? 18f : 2.8f));

            if (core != null)
            {
                float scale = 1f + pulse * 0.06f + charge * 0.55f;
                core.localScale = new Vector3(0.34f, 0.34f, 0.34f) * scale;
            }

            if (coreLight != null)
            {
                float target = 5f + charge * 12f + pulse * 0.6f;
                coreLight.intensity = Mathf.Lerp(coreLight.intensity, target, 1f - Mathf.Exp(-10f * dt));
                coreLight.range = 7f + charge * 5f;
            }

            float raise = Mathf.Lerp(0f, -72f, charge);
            if (armL != null)
                armL.localRotation = Quaternion.Slerp(armL.localRotation,
                    Quaternion.Euler(raise, 0f, 26f), 1f - Mathf.Exp(-9f * dt));
            if (armR != null)
                armR.localRotation = Quaternion.Slerp(armR.localRotation,
                    Quaternion.Euler(raise, 0f, -26f), 1f - Mathf.Exp(-9f * dt));

            if (head != null)
            {
                float tilt = Mathf.Sin(time * 1.4f + bobSeed) * 3f;
                head.localRotation = Quaternion.Euler(tilt, 0f, Mathf.Sin(time * 0.9f) * 2f);
            }

            if (hat != null)
                hat.localRotation = Quaternion.Euler(0f, time * 14f, Mathf.Sin(time * 1.2f) * 2f);

            float orbit = time * 1.5f;
            for (int i = 0; i < shards.Count; i++)
            {
                if (shards[i] == null)
                    continue;

                float angle = orbit + i / (float)shards.Count * Mathf.PI * 2f;
                float radius = 1.7f + charge * 0.5f;
                float height = 2.4f + Mathf.Sin(angle * 2f + i) * 0.5f + charge * 0.4f;
                shards[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, height,
                    Mathf.Sin(angle) * radius);
                shards[i].localRotation = Quaternion.Euler(angle * 90f, angle * 120f, 0f);
            }
        }

        private static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i] != null)
                    DemoAssets.Release(materials[i]);
            }
            materials.Clear();
        }
    }
}
