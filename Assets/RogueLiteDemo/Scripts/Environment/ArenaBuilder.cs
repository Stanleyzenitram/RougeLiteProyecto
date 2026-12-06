using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLiteDemo
{
    /// <summary>
    /// Procedural arena made entirely of primitives and generated meshes.
    /// The layout is data-free on purpose so the whole place can be replaced by
    /// a modelled environment without touching gameplay code.
    /// </summary>
    public static class ArenaBuilder
    {
        public static Transform Build(Transform parent, MaterialLibrary mat)
        {
            GameObject root = new GameObject("Arena");
            root.transform.SetParent(parent, false);

            ConfigureEnvironment();
            BuildLighting(root.transform);
            BuildFloor(root.transform, mat);
            BuildEmblem(root.transform, mat);
            BuildWalls(root.transform, mat);
            BuildPillars(root.transform, mat);
            BuildBraziers(root.transform, mat);
            BuildBackdrop(root.transform, mat);
            BuildSkyRings(root.transform, mat);

            return root.transform;
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = UIFactory.Hex("#2A3450");
            RenderSettings.ambientEquatorColor = UIFactory.Hex("#151A28");
            RenderSettings.ambientGroundColor = UIFactory.Hex("#080A10");
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0125f;
            RenderSettings.fogColor = new Color(0.022f, 0.03f, 0.052f);

            RenderSettings.reflectionIntensity = 0.35f;
        }

        private static void BuildLighting(Transform parent)
        {
            GameObject sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -34f, 0f);

            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = UIFactory.Hex("#FFE5BE");
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;

            GameObject rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(parent, false);
            rimGo.transform.rotation = Quaternion.Euler(28f, 148f, 0f);

            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = UIFactory.Hex("#5D7CFF");
            rim.intensity = 0.45f;
            rim.shadows = LightShadows.None;

            GameObject fillGo = new GameObject("ArenaFill");
            fillGo.transform.SetParent(parent, false);
            fillGo.transform.position = new Vector3(0f, 9.5f, -3f);

            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = UIFactory.Hex("#7FA8FF");
            fill.intensity = 2.4f;
            fill.range = 34f;
            fill.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------- floor

        private static void BuildFloor(Transform parent, MaterialLibrary mat)
        {
            Geo.Primitive("ArenaBase", parent, PrimitiveType.Cylinder, mat.StoneDark,
                new Vector3(0f, -0.65f, 0f), new Vector3(34.4f, 0.4f, 34.4f));

            Geo.Primitive("ArenaStep", parent, PrimitiveType.Cylinder, mat.StoneDark,
                new Vector3(0f, -0.35f, 0f), new Vector3(33.2f, 0.25f, 33.2f));

            Geo.Primitive("ArenaFloor", parent, PrimitiveType.Cylinder, mat.Stone,
                new Vector3(0f, -0.2f, 0f), new Vector3(31.2f, 0.2f, 31.2f));

            // Concentric inlays --------------------------------------------------
            for (int i = 1; i <= 3; i++)
            {
                float radius = 3.6f + i * 3.6f;
                Mesh ring = Geo.RingMesh(radius - 0.055f, radius + 0.055f, 96);
                Geo.MeshObject("FloorRing" + i, parent, ring, mat.StoneEdge,
                    new Vector3(0f, 0.012f, 0f), Vector3.one);
            }

            // Radial flagstones --------------------------------------------------
            for (int i = 0; i < 24; i++)
            {
                float angle = i / 24f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Material material = i % 2 == 0 ? mat.StoneLight : mat.Stone;
                GameObject spoke = Geo.Primitive("Flagstone" + i, parent, PrimitiveType.Cube, material,
                    Vector3.zero, new Vector3(0.66f, 0.012f, 14.2f));
                spoke.transform.localPosition = new Vector3(direction.x * 7.6f, 0.012f, direction.z * 7.6f);
                spoke.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Radial seams -------------------------------------------------------
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + 0.5f) / 12f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject seam = Geo.Primitive("Seam" + i, parent, PrimitiveType.Cube, mat.StoneDark,
                    Vector3.zero, new Vector3(0.06f, 0.014f, 14.3f));
                seam.transform.localPosition = new Vector3(direction.x * 7.55f, 0.02f, direction.z * 7.55f);
                seam.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Cracks and chips ---------------------------------------------------
            for (int i = 0; i < 20; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(1.5f, 14.2f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, 0.02f, Mathf.Sin(angle) * distance);
                GameObject crack = Geo.Primitive("Crack" + i, parent, PrimitiveType.Cube, mat.StoneDark,
                    position, new Vector3(Random.Range(0.04f, 0.1f), 0.012f, Random.Range(0.4f, 1.5f)));
                crack.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
        }

        private static void BuildEmblem(Transform parent, MaterialLibrary mat)
        {
            Material goldSoft = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFD45C"), 1.3f, 0.55f);
            Material goldFaint = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE39A"), 0.8f, 0.27f);
            Material innerFaint = mat.GlowInstance(mat.WhiteGlow, UIFactory.Hex("#FFE7B8"), 0.6f, 0.14f);

            Geo.MeshObject("EmblemOuter", parent, Geo.RingMesh(3.1f, 3.26f, 96), goldSoft,
                new Vector3(0f, 0.022f, 0f), Vector3.one);
            Geo.MeshObject("EmblemMid", parent, Geo.RingMesh(1.22f, 1.32f, 72), goldFaint,
                new Vector3(0f, 0.024f, 0f), Vector3.one);
            Geo.MeshObject("EmblemDisc", parent, Geo.CircleMesh(2.35f, 64), innerFaint,
                new Vector3(0f, 0.02f, 0f), Vector3.one);

            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 2.2f, 0.075f, Mathf.Sin(angle) * 2.2f);
                GameObject diamond = Geo.MeshObject("EmblemDiamond" + i, parent, Geo.OctahedronMesh(1f),
                    mat.Gold, position, new Vector3(0.17f, 0.06f, 0.17f));
                diamond.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                SlowSpin spin = diamond.AddComponent<SlowSpin>();
                spin.axis = Vector3.up;
                spin.speed = 18f;
            }

            Geo.Primitive("EmblemCore", parent, PrimitiveType.Cylinder, mat.Gold,
                new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.05f, 0.7f));
            Geo.Primitive("EmblemCoreTop", parent, PrimitiveType.Cylinder, mat.Bronze,
                new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.06f, 0.42f));
        }

        // ------------------------------------------------------------- walls

        private static void BuildWalls(Transform parent, MaterialLibrary mat)
        {
            const int count = 44;
            const float radius = 16.8f;

            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = 2f * Mathf.PI * radius / count + 0.16f;

                GameObject block = Geo.Primitive("WallBlock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.Stone : mat.StoneDark, Vector3.zero,
                    new Vector3(width, 1.16f, 0.72f));
                block.transform.localPosition = new Vector3(direction.x * radius, 0.5f, direction.z * radius);
                block.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Taller second ring for silhouettes.
            const int outerCount = 28;
            const float outerRadius = 19.4f;
            for (int i = 0; i < outerCount; i++)
            {
                float angle = (i + 0.5f) / outerCount * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = 2f * Mathf.PI * outerRadius / outerCount + 0.3f;
                float height = i % 3 == 0 ? 3.4f : 2.2f;

                GameObject block = Geo.Primitive("OuterBlock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.StoneDark : mat.Stone, Vector3.zero,
                    new Vector3(width, height, 1.2f));
                block.transform.localPosition = new Vector3(direction.x * outerRadius, height * 0.5f - 0.1f,
                    direction.z * outerRadius);
                block.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private static void BuildPillars(Transform parent, MaterialLibrary mat)
        {
            const int count = 8;
            const float radius = 15.95f;

            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) / count * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 basePosition = new Vector3(direction.x * radius, 0f, direction.z * radius);

                Transform pillar = Geo.Empty("Pillar" + i, parent, basePosition,
                    new Vector3(0f, -angle * Mathf.Rad2Deg, 0f)).transform;

                Geo.Primitive("Plinth", pillar, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0f, 0.2f, 0f), new Vector3(1.35f, 0.4f, 1.35f));
                Geo.Primitive("Pedestal", pillar, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 0.52f, 0f), new Vector3(1.05f, 0.3f, 1.05f));
                Geo.Primitive("Shaft", pillar, PrimitiveType.Cylinder, mat.StoneLight,
                    new Vector3(0f, 2.1f, 0f), new Vector3(0.62f, 1.45f, 0.62f));
                Geo.Primitive("Capital", pillar, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 3.72f, 0f), new Vector3(1.1f, 0.24f, 1.1f));
                Geo.Primitive("CapitalGold", pillar, PrimitiveType.Cylinder, mat.Gold,
                    new Vector3(0f, 3.5f, 0f), new Vector3(0.68f, 0.05f, 0.68f));

                Material crystalMat = mat.GlowInstance(mat.GoldGlow,
                    i % 2 == 0 ? UIFactory.Hex("#FFD45C") : UIFactory.Hex("#8DEBFF"), 1.9f, 0.9f);
                GameObject crystal = Geo.MeshObject("Crystal" + i, pillar, Geo.OctahedronMesh(1f),
                    crystalMat, new Vector3(0f, 4.35f, 0f), new Vector3(0.3f, 0.62f, 0.3f));
                SlowSpin spin = crystal.AddComponent<SlowSpin>();
                spin.axis = Vector3.up;
                spin.speed = 26f;
                spin.bobAmount = 0.09f;
                spin.bobSpeed = 1.4f;
            }
        }

        private static void BuildBraziers(Transform parent, MaterialLibrary mat)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = (i + 0.25f) / 4f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 basePosition = new Vector3(direction.x * 15.15f, 0f, direction.z * 15.15f);

                Transform brazier = Geo.Empty("Brazier" + i, parent, basePosition).transform;
                Geo.Primitive("Pedestal", brazier, PrimitiveType.Cylinder, mat.StoneDark,
                    new Vector3(0f, 0.28f, 0f), new Vector3(0.48f, 0.28f, 0.48f));
                Geo.Primitive("Stem", brazier, PrimitiveType.Cylinder, mat.Stone,
                    new Vector3(0f, 0.85f, 0f), new Vector3(0.24f, 0.32f, 0.24f));
                Geo.Primitive("Bowl", brazier, PrimitiveType.Cylinder, mat.Bronze,
                    new Vector3(0f, 1.2f, 0f), new Vector3(0.62f, 0.12f, 0.62f));

                Material flameMat = mat.GlowInstance(mat.OrangeGlow, UIFactory.Hex("#FF7A22"), 3.4f, 1f);
                GameObject flame = Geo.MeshObject("Flame", brazier, Geo.ConeMesh(0.3f, 0.92f, 7),
                    flameMat, new Vector3(0f, 1.32f, 0f), Vector3.one);
                Material coreMat = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE08A"), 3.8f, 1f);
                GameObject flameCore = Geo.MeshObject("FlameCore", brazier, Geo.ConeMesh(0.16f, 0.66f, 6),
                    coreMat, new Vector3(0f, 1.36f, 0f), Vector3.one);

                GameObject lightGo = new GameObject("FireLight");
                lightGo.transform.SetParent(brazier, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
                Light fire = lightGo.AddComponent<Light>();
                fire.type = LightType.Point;
                fire.color = UIFactory.Hex("#FF8C3A");
                fire.intensity = 3.6f;
                fire.range = 9.5f;
                fire.shadows = LightShadows.None;

                Brazier brazierFx = brazier.gameObject.AddComponent<Brazier>();
                brazierFx.Setup(fire, flame.transform, flameCore.transform);
            }
        }

        // ------------------------------------------------------------- backdrop

        private static void BuildBackdrop(Transform parent, MaterialLibrary mat)
        {
            for (int i = 0; i < 18; i++)
            {
                float angle = i / 18f * Mathf.PI * 2f + Random.Range(-0.09f, 0.09f);
                float distance = Random.Range(22f, 31f);
                float height = Random.Range(5.5f, 14f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height * 0.5f - 0.4f,
                    Mathf.Sin(angle) * distance);

                GameObject obelisk = Geo.Primitive("Obelisk" + i, parent, PrimitiveType.Cube,
                    i % 3 == 0 ? mat.Stone : mat.StoneDark, position,
                    new Vector3(Random.Range(1.3f, 2.8f), height, Random.Range(1.3f, 2.8f)));
                obelisk.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);

                if (i % 4 == 0)
                {
                    Geo.MeshObject("ObeliskCrystal" + i, parent, Geo.OctahedronMesh(1f),
                        mat.GlowInstance(mat.PurpleGlow, UIFactory.Hex("#A86BFF"), 1.5f, 0.85f),
                        new Vector3(position.x, height - 0.05f, position.z), new Vector3(0.8f, 0.9f, 0.8f));
                }
            }

            for (int i = 0; i < 16; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(9f, 23f);
                float height = Random.Range(2.2f, 9f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

                GameObject rock = Geo.Primitive("FloatingRock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.Stone : mat.StoneDark, position,
                    new Vector3(Random.Range(0.35f, 1.1f), Random.Range(0.35f, 1.1f),
                        Random.Range(0.35f, 1.1f)));
                rock.transform.localRotation = Quaternion.Euler(Random.Range(0f, 360f),
                    Random.Range(0f, 360f), Random.Range(0f, 360f));

                SlowSpin spin = rock.AddComponent<SlowSpin>();
                spin.axis = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                spin.speed = Random.Range(5f, 17f);
                spin.bobAmount = Random.Range(0.08f, 0.35f);
                spin.bobSpeed = Random.Range(0.5f, 1.3f);
            }

            for (int i = 0; i < 8; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(17f, 26f);
                float height = Random.Range(4f, 9.5f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

                Material crystalMat = mat.GlowInstance(i % 2 == 0 ? mat.PurpleGlow : mat.CyanGlow,
                    i % 2 == 0 ? UIFactory.Hex("#A86BFF") : UIFactory.Hex("#62E6FF"), 1.7f, 0.9f);
                GameObject crystal = Geo.MeshObject("FloatingCrystal" + i, parent, Geo.OctahedronMesh(1f),
                    crystalMat, position, Vector3.one * Random.Range(0.28f, 0.62f));
                SlowSpin spin = crystal.AddComponent<SlowSpin>();
                spin.axis = Vector3.up;
                spin.speed = Random.Range(14f, 34f);
                spin.bobAmount = Random.Range(0.15f, 0.4f);
                spin.bobSpeed = Random.Range(0.5f, 1.1f);
            }
        }

        private static void BuildSkyRings(Transform parent, MaterialLibrary mat)
        {
            Material ringMat = mat.GlowInstance(mat.PurpleGlow, UIFactory.Hex("#8E63FF"), 1.1f, 0.24f);
            GameObject ring = Geo.MeshObject("SkyRing", parent, Geo.RingMesh(15f, 15.4f, 128),
                ringMat, new Vector3(0f, 10.5f, 0f), Vector3.one);
            SlowSpin spin = ring.AddComponent<SlowSpin>();
            spin.axis = Vector3.up;
            spin.speed = 4.5f;

            Material ringMat2 = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFD45C"), 0.7f, 0.12f);
            GameObject ring2 = Geo.MeshObject("SkyRing2", parent, Geo.RingMesh(20.6f, 20.9f, 128),
                ringMat2, new Vector3(0f, 12.4f, 0f), Vector3.one);
            ring2.transform.localRotation = Quaternion.Euler(9f, 0f, 6f);
            SlowSpin spin2 = ring2.AddComponent<SlowSpin>();
            spin2.axis = Vector3.up;
            spin2.speed = -3f;

            Material shardMat = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE7B0"), 2f, 0.8f);
            GameObject crown = Geo.MeshObject("SkyCrystal", parent, Geo.OctahedronMesh(1f), shardMat,
                new Vector3(0f, 11.8f, 0f), new Vector3(1.15f, 2.2f, 1.15f));
            SlowSpin crownSpin = crown.AddComponent<SlowSpin>();
            crownSpin.axis = Vector3.up;
            crownSpin.speed = 9f;
            crownSpin.bobAmount = 0.28f;
            crownSpin.bobSpeed = 0.6f;
        }
    }
}
