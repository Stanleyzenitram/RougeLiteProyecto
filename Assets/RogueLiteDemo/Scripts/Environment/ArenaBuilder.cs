using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLiteDemo
{
    /// <summary>
    /// Procedural campus arena made entirely of primitives and generated meshes.
    /// The zone is built as a real map: a central plaza, radiating avenues,
    /// perimeter walls with gates, and academic buildings around the campus.
    /// The layout is data-free on purpose so the whole place can be replaced by
    /// a modelled environment without touching gameplay code.
    /// </summary>
    public static class ArenaBuilder
    {
        public static ArenaTheme Build(Transform parent, MaterialLibrary mat)
        {
            GameObject root = new GameObject("Arena");
            root.transform.SetParent(parent, false);

            ArenaTheme theme = root.AddComponent<ArenaTheme>();

            ConfigureEnvironment();
            BuildLighting(root.transform, theme);
            BuildFloor(root.transform, mat);
            CampusSprites.Pave(root.transform, 0, 7, 62, 0.023f);
            CampusSprites.Pave(root.transform, 90, 7, 62, 0.024f);
            CampusSprites.Pave(root.transform, 45, 4, 44, 0.018f);
            CampusSprites.Pave(root.transform, -45, 4, 44, 0.019f);
            theme.Emblem = BuildEmblem(root.transform, mat);
            BuildWalls(root.transform, mat);
            BuildGates(root.transform, mat);
            BuildPillars(root.transform, mat);
            BuildBraziers(root.transform, mat);
            BuildCampus(root.transform);
            BuildBackdrop(root.transform, mat);
            BuildSkyRings(root.transform, mat);

            theme.Props = root.AddComponent<ArenaProps>();

            return theme;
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
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.fogColor = new Color(0.022f, 0.03f, 0.052f);

            RenderSettings.reflectionIntensity = 0.35f;
        }

        private static void BuildLighting(Transform parent, ArenaTheme theme)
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
            theme.Sun = sun;

            GameObject rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(parent, false);
            rimGo.transform.rotation = Quaternion.Euler(28f, 148f, 0f);

            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = UIFactory.Hex("#5D7CFF");
            rim.intensity = 0.45f;
            rim.shadows = LightShadows.None;
            theme.Rim = rim;

            GameObject fillGo = new GameObject("ArenaFill");
            fillGo.transform.SetParent(parent, false);
            fillGo.transform.position = new Vector3(0f, 16f, -4f);

            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = UIFactory.Hex("#7FA8FF");
            fill.intensity = 3.2f;
            fill.range = 70f;
            fill.shadows = LightShadows.None;
            theme.Fill = fill;
        }

        // ------------------------------------------------------------- floor

        private static void BuildFloor(Transform parent, MaterialLibrary mat)
        {
            // Ground plane that keeps the campus from ending at the horizon.
            Geo.Primitive("WorldGround", parent, PrimitiveType.Cube, mat.StoneDark,
                new Vector3(0f, -0.9f, 0f), new Vector3(180f, 0.5f, 180f));

            Geo.Primitive("ArenaBase", parent, PrimitiveType.Cylinder, mat.StoneDark,
                new Vector3(0f, -0.65f, 0f), new Vector3(70f, 0.4f, 70f));

            Geo.Primitive("ArenaStep", parent, PrimitiveType.Cylinder, mat.StoneDark,
                new Vector3(0f, -0.35f, 0f), new Vector3(68f, 0.25f, 68f));

            Geo.Primitive("ArenaFloor", parent, PrimitiveType.Cylinder, mat.Stone,
                new Vector3(0f, -0.2f, 0f), new Vector3(66f, 0.2f, 66f));

            // Concentric inlays that read as plaza rings on the map.
            float[] rings = { 8f, 16f, 24f, 30f };
            for (int i = 0; i < rings.Length; i++)
            {
                float radius = rings[i];
                Mesh ring = Geo.RingMesh(radius - 0.07f, radius + 0.07f, 128);
                Geo.MeshObject("FloorRing" + i, parent, ring, mat.StoneEdge,
                    new Vector3(0f, 0.012f, 0f), Vector3.one);
            }

            // Four avenues crossing the campus.
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                Geo.Primitive("Avenue" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.StoneLight : mat.Stone,
                    new Vector3(0f, 0.008f, 0f), new Vector3(7.2f, 0.012f, 62f),
                    new Vector3(0f, angle, 0f));

                float radians = angle * Mathf.Deg2Rad;
                Vector3 normal = new Vector3(-Mathf.Sin(radians), 0f, Mathf.Cos(radians));
                for (int side = -1; side <= 1; side += 2)
                {
                    Geo.Primitive("AvenueEdge" + i + "_" + side, parent, PrimitiveType.Cube, mat.StoneEdge,
                        normal * (side * 3.72f) + Vector3.up * 0.012f, new Vector3(0.24f, 0.016f, 62f),
                        new Vector3(0f, angle, 0f));
                }
            }

            // Diagonal walkways connect the corners of the district.
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                Geo.Primitive("Walkway" + i, parent, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 0.005f, 0f), new Vector3(4.2f, 0.01f, 44f),
                    new Vector3(0f, angle, 0f));
            }

            // Radial flagstones.
            for (int i = 0; i < 32; i++)
            {
                float angle = i / 32f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Material material = i % 2 == 0 ? mat.StoneLight : mat.Stone;
                GameObject spoke = Geo.Primitive("Flagstone" + i, parent, PrimitiveType.Cube, material,
                    Vector3.zero, new Vector3(0.72f, 0.01f, 29.5f));
                spoke.transform.localPosition = new Vector3(direction.x * 16f, 0.012f, direction.z * 16f);
                spoke.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Radial seams.
            for (int i = 0; i < 16; i++)
            {
                float angle = (i + 0.5f) / 16f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject seam = Geo.Primitive("Seam" + i, parent, PrimitiveType.Cube, mat.StoneDark,
                    Vector3.zero, new Vector3(0.06f, 0.012f, 29.6f));
                seam.transform.localPosition = new Vector3(direction.x * 15.9f, 0.02f, direction.z * 15.9f);
                seam.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Cracks and chips spread across the whole floor.
            for (int i = 0; i < 46; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(2.5f, 31.5f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, 0.022f, Mathf.Sin(angle) * distance);
                GameObject crack = Geo.Primitive("Crack" + i, parent, PrimitiveType.Cube, mat.StoneDark,
                    position, new Vector3(Random.Range(0.05f, 0.12f), 0.01f,
                        Random.Range(0.5f, 2.2f)));
                crack.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
        }

        private static Material BuildEmblem(Transform parent, MaterialLibrary mat)
        {
            Material goldSoft = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFD45C"), 1.3f, 0.55f);
            Material goldFaint = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE39A"), 0.8f, 0.27f);
            Material innerFaint = mat.GlowInstance(mat.WhiteGlow, UIFactory.Hex("#FFE7B8"), 0.6f, 0.14f);

            Geo.MeshObject("EmblemOuter", parent, Geo.RingMesh(4.5f, 4.72f, 128), goldSoft,
                new Vector3(0f, 0.022f, 0f), Vector3.one);
            Geo.MeshObject("EmblemMid", parent, Geo.RingMesh(1.76f, 1.9f, 80), goldFaint,
                new Vector3(0f, 0.024f, 0f), Vector3.one);
            Geo.MeshObject("EmblemDisc", parent, Geo.CircleMesh(3.4f, 72), innerFaint,
                new Vector3(0f, 0.02f, 0f), Vector3.one);

            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 3.2f, 0.075f, Mathf.Sin(angle) * 3.2f);
                GameObject diamond = Geo.MeshObject("EmblemDiamond" + i, parent, Geo.OctahedronMesh(1f),
                    mat.Gold, position, new Vector3(0.24f, 0.08f, 0.24f));
                diamond.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                SlowSpin spin = diamond.AddComponent<SlowSpin>();
                spin.axis = Vector3.up;
                spin.speed = 18f;
            }

            Geo.Primitive("EmblemCore", parent, PrimitiveType.Cylinder, mat.Gold,
                new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.05f, 1f));
            Geo.Primitive("EmblemCoreTop", parent, PrimitiveType.Cylinder, mat.Bronze,
                new Vector3(0f, 0.13f, 0f), new Vector3(0.62f, 0.06f, 0.62f));

            return goldSoft;
        }

        // ------------------------------------------------------------- walls

        private static void BuildWalls(Transform parent, MaterialLibrary mat)
        {
            const int count = 96;
            const float radius = 34.6f;

            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                if (NearCardinal(angle))
                    continue;

                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = 2f * Mathf.PI * radius / count + 0.18f;

                GameObject block = Geo.Primitive("WallBlock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.Stone : mat.StoneDark, Vector3.zero,
                    new Vector3(width, 1.2f, 0.8f));
                block.transform.localPosition = new Vector3(direction.x * radius, 0.52f, direction.z * radius);
                block.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Taller second ring for silhouettes.
            const int outerCount = 56;
            const float outerRadius = 38.4f;
            for (int i = 0; i < outerCount; i++)
            {
                float angle = (i + 0.5f) / outerCount * Mathf.PI * 2f;
                if (NearCardinal(angle))
                    continue;

                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = 2f * Mathf.PI * outerRadius / outerCount + 0.34f;
                float height = i % 3 == 0 ? 4.4f : 2.8f;

                GameObject block = Geo.Primitive("OuterBlock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.StoneDark : mat.Stone, Vector3.zero,
                    new Vector3(width, height, 1.4f));
                block.transform.localPosition = new Vector3(direction.x * outerRadius, height * 0.5f - 0.1f,
                    direction.z * outerRadius);
                block.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private static bool NearCardinal(float angle)
        {
            float degrees = Mathf.Repeat(angle * Mathf.Rad2Deg, 90f);
            return Mathf.Min(degrees, 90f - degrees) < 4.6f;
        }

        private static void BuildGates(Transform parent, MaterialLibrary mat)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-direction.z, 0f, direction.x);
                Transform gate = Geo.Empty("Gate" + i, parent, direction * 34.4f).transform;

                CampusSprites.PlaceCampusSprite(gate, "EntradaUTESA", Vector3.zero, 6f, 3.4f);
                Vector3 rest = direction * 14f + tangent * 6f;
                CampusSprites.PlaceCampusSprite(parent, "BancoUTESA", rest, 1.65f, 0.8f);
                CampusSprites.PlaceCampusSprite(parent, "JardineraUTESA", rest + tangent * 2.8f, 1.4f, 0.65f);
                CampusSprites.PlaceCampusSprite(parent, i % 2 == 0 ? "BanderaUTESA" : "DirectorioUTESA",
                    rest + direction * 2f, 3.2f, 0.45f);
                for (int stripe = -3; stripe <= 3; stripe++)
                    Geo.Primitive("Paso peatonal", gate, PrimitiveType.Cube, mat.CampusIvory,
                        -direction * 21f + tangent * stripe * 0.92f + Vector3.up * 0.045f,
                        new Vector3(0.52f, 0.018f, 2.8f), Quaternion.LookRotation(direction).eulerAngles);

                // Road leaving the campus so the gate reads as a way into the district.
                Geo.Primitive("GateRoad" + i, parent, PrimitiveType.Cube, mat.StoneDark,
                    direction * 56f + Vector3.up * 0.004f, new Vector3(7.2f, 0.012f, 44f),
                    new Vector3(0f, angle * Mathf.Rad2Deg, 0f));
            }
        }

        private static void BuildPillars(Transform parent, MaterialLibrary mat)
        {
            const int count = 12;
            const float radius = 32.6f;

            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) / count * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 basePosition = new Vector3(direction.x * radius, 0f, direction.z * radius);

                if (GameManager.Instance != null)
                    GameManager.Instance.RegisterObstacle(basePosition, 0.82f, true);

                Transform pillar = Geo.Empty("Pillar" + i, parent, basePosition,
                    new Vector3(0f, -angle * Mathf.Rad2Deg, 0f)).transform;

                Geo.Primitive("Plinth", pillar, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0f, 0.2f, 0f), new Vector3(1.55f, 0.4f, 1.55f));
                Geo.Primitive("Pedestal", pillar, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 0.52f, 0f), new Vector3(1.2f, 0.3f, 1.2f));
                Geo.Primitive("Shaft", pillar, PrimitiveType.Cylinder, mat.StoneLight,
                    new Vector3(0f, 2.5f, 0f), new Vector3(0.72f, 1.7f, 0.72f));
                Geo.Primitive("Capital", pillar, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 4.36f, 0f), new Vector3(1.28f, 0.26f, 1.28f));
                Geo.Primitive("CapitalGold", pillar, PrimitiveType.Cylinder, mat.Gold,
                    new Vector3(0f, 4.12f, 0f), new Vector3(0.8f, 0.05f, 0.8f));

                Material crystalMat = mat.GlowInstance(mat.GoldGlow,
                    i % 2 == 0 ? UIFactory.Hex("#FFD45C") : UIFactory.Hex("#8DEBFF"), 1.9f, 0.9f);
                GameObject crystal = Geo.MeshObject("Crystal" + i, pillar, Geo.OctahedronMesh(1f),
                    crystalMat, new Vector3(0f, 5.05f, 0f), new Vector3(0.36f, 0.72f, 0.36f));
                SlowSpin spin = crystal.AddComponent<SlowSpin>();
                spin.axis = Vector3.up;
                spin.speed = 26f;
                spin.bobAmount = 0.09f;
                spin.bobSpeed = 1.4f;
            }
        }

        private static void BuildBraziers(Transform parent, MaterialLibrary mat)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 0.25f) / 8f * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 basePosition = new Vector3(direction.x * 31.1f, 0f, direction.z * 31.1f);

                if (GameManager.Instance != null)
                    GameManager.Instance.RegisterObstacle(basePosition, 0.62f, true);

                Transform brazier = Geo.Empty("Brazier" + i, parent, basePosition).transform;
                Geo.Primitive("Pedestal", brazier, PrimitiveType.Cylinder, mat.StoneDark,
                    new Vector3(0f, 0.28f, 0f), new Vector3(0.55f, 0.28f, 0.55f));
                Geo.Primitive("Stem", brazier, PrimitiveType.Cylinder, mat.Stone,
                    new Vector3(0f, 0.85f, 0f), new Vector3(0.26f, 0.32f, 0.26f));
                Geo.Primitive("Bowl", brazier, PrimitiveType.Cylinder, mat.Bronze,
                    new Vector3(0f, 1.2f, 0f), new Vector3(0.7f, 0.12f, 0.7f));

                Material flameMat = mat.GlowInstance(mat.OrangeGlow, UIFactory.Hex("#FF7A22"), 3.4f, 1f);
                GameObject flame = Geo.MeshObject("Flame", brazier, Geo.ConeMesh(0.32f, 0.98f, 7),
                    flameMat, new Vector3(0f, 1.34f, 0f), Vector3.one);
                Material coreMat = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE08A"), 3.8f, 1f);
                GameObject flameCore = Geo.MeshObject("FlameCore", brazier, Geo.ConeMesh(0.17f, 0.7f, 6),
                    coreMat, new Vector3(0f, 1.38f, 0f), Vector3.one);

                GameObject lightGo = new GameObject("FireLight");
                lightGo.transform.SetParent(brazier, false);
                lightGo.transform.localPosition = new Vector3(0f, 2f, 0f);
                Light fire = lightGo.AddComponent<Light>();
                fire.type = LightType.Point;
                fire.color = UIFactory.Hex("#FF8C3A");
                fire.intensity = 4.2f;
                fire.range = 13f;
                fire.shadows = LightShadows.None;

                Brazier brazierFx = brazier.gameObject.AddComponent<Brazier>();
                brazierFx.Setup(fire, flame.transform, flameCore.transform);
            }
        }

        // ------------------------------------------------------------- campus

        public static void BuildAmphitheater(Transform parent, MaterialLibrary mat, float arenaRadius)
        {
            CampusSprites.PlaceCampusSprite(parent, "GradasUTESA", Vector3.forward * (arenaRadius + 2f), 6f);
            // The southern side stays open to the camera and to the plaza.
            for (int tier = 0; tier < 4; tier++)
            {
                float radius = arenaRadius + 1f + tier * 0.9f;
                float height = 0.45f + tier * 0.43f;
                for (int segment = -7; segment <= 7; segment++)
                {
                    float angle = segment * 11f;
                    Vector3 outward = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                    Geo.Primitive("Grada", parent, PrimitiveType.Cube,
                        tier == 3 ? mat.CampusGreen : mat.CampusIvory,
                        outward * radius + Vector3.up * (height * 0.5f),
                        new Vector3(2f * radius * Mathf.Tan(5.5f * Mathf.Deg2Rad), height, 0.94f),
                        new Vector3(0f, angle, 0f));
                }
            }
        }

        private static void BuildCampus(Transform parent)
        {
            string[] buildings = { "RectoriaUTESA", "EdificioAulas", "EdificioRedes", "EdificioIngenieria" };
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI / 4f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                CampusSprites.PlaceCampusSprite(parent, buildings[i % buildings.Length], direction * 46f, 9f);
                CampusSprites.PlaceCampusSprite(parent, i % 2 == 0 ? "PalmaUTESA" : "ArbolUTESA",
                    direction * 30f, 4.2f, 0.62f);
            }
            CampusSprites.PlaceCampusSprite(parent, "PuestoUTESA", new Vector3(-7f, 0f, 7f), 3.4f, 1.1f);
            CampusSprites.PlaceCampusSprite(parent, "DirectorioUTESA", new Vector3(5f, 0f, 7f), 2.8f, 0.45f);
        }

        // ------------------------------------------------------------- backdrop

        private static void BuildBackdrop(Transform parent, MaterialLibrary mat)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i / 24f * Mathf.PI * 2f + Random.Range(-0.07f, 0.07f);
                float distance = Random.Range(58f, 78f);
                float height = Random.Range(10f, 28f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height * 0.5f - 0.4f,
                    Mathf.Sin(angle) * distance);

                GameObject obelisk = Geo.Primitive("Obelisk" + i, parent, PrimitiveType.Cube,
                    i % 3 == 0 ? mat.Stone : mat.StoneDark, position,
                    new Vector3(Random.Range(2.2f, 4.6f), height, Random.Range(2.2f, 4.6f)));
                obelisk.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);

                if (i % 4 == 0)
                {
                    Geo.MeshObject("ObeliskCrystal" + i, parent, Geo.OctahedronMesh(1f),
                        mat.GlowInstance(mat.PurpleGlow, UIFactory.Hex("#A86BFF"), 1.5f, 0.85f),
                        new Vector3(position.x, height - 0.05f, position.z), new Vector3(1.2f, 1.4f, 1.2f));
                }
            }

            for (int i = 0; i < 26; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(26f, 70f);
                float height = Random.Range(3f, 17f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

                GameObject rock = Geo.Primitive("FloatingRock" + i, parent, PrimitiveType.Cube,
                    i % 2 == 0 ? mat.Stone : mat.StoneDark, position,
                    new Vector3(Random.Range(0.6f, 1.8f), Random.Range(0.6f, 1.8f),
                        Random.Range(0.6f, 1.8f)));
                rock.transform.localRotation = Quaternion.Euler(Random.Range(0f, 360f),
                    Random.Range(0f, 360f), Random.Range(0f, 360f));

                SlowSpin spin = rock.AddComponent<SlowSpin>();
                spin.axis = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                spin.speed = Random.Range(5f, 17f);
                spin.bobAmount = Random.Range(0.08f, 0.35f);
                spin.bobSpeed = Random.Range(0.5f, 1.3f);
            }

            for (int i = 0; i < 12; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(42f, 68f);
                float height = Random.Range(8f, 20f);
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);

                Material crystalMat = mat.GlowInstance(i % 2 == 0 ? mat.PurpleGlow : mat.CyanGlow,
                    i % 2 == 0 ? UIFactory.Hex("#A86BFF") : UIFactory.Hex("#62E6FF"), 1.7f, 0.9f);
                GameObject crystal = Geo.MeshObject("FloatingCrystal" + i, parent, Geo.OctahedronMesh(1f),
                    crystalMat, position, Vector3.one * Random.Range(0.5f, 1.1f));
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
            GameObject ring = Geo.MeshObject("SkyRing", parent, Geo.RingMesh(33f, 33.6f, 160),
                ringMat, new Vector3(0f, 16.5f, 0f), Vector3.one);
            SlowSpin spin = ring.AddComponent<SlowSpin>();
            spin.axis = Vector3.up;
            spin.speed = 4.5f;

            Material ringMat2 = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFD45C"), 0.7f, 0.12f);
            GameObject ring2 = Geo.MeshObject("SkyRing2", parent, Geo.RingMesh(44f, 44.5f, 160),
                ringMat2, new Vector3(0f, 21f, 0f), Vector3.one);
            ring2.transform.localRotation = Quaternion.Euler(9f, 0f, 6f);
            SlowSpin spin2 = ring2.AddComponent<SlowSpin>();
            spin2.axis = Vector3.up;
            spin2.speed = -3f;

            Material shardMat = mat.GlowInstance(mat.GoldGlow, UIFactory.Hex("#FFE7B0"), 2f, 0.8f);
            GameObject crown = Geo.MeshObject("SkyCrystal", parent, Geo.OctahedronMesh(1f), shardMat,
                new Vector3(0f, 18.5f, 0f), new Vector3(1.6f, 3.2f, 1.6f));
            SlowSpin crownSpin = crown.AddComponent<SlowSpin>();
            crownSpin.axis = Vector3.up;
            crownSpin.speed = 9f;
            crownSpin.bobAmount = 0.28f;
            crownSpin.bobSpeed = 0.6f;
        }
    }
}
