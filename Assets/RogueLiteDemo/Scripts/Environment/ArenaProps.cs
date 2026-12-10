using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Builds the props that identify each campus zone. The arena shell is
    /// shared, but the decorations are rebuilt with a new seed every run and
    /// every zone, so the layout always feels generated.
    /// </summary>
    public class ArenaProps : MonoBehaviour
    {
        private readonly List<Material> materials = new List<Material>();
        private Transform root;

        public void Rebuild(MaterialLibrary mat, ZoneDefinition zone, int seed)
        {
            Clear();
            if (GameManager.Instance != null)
                GameManager.Instance.ClearZoneObstacles();

            if (mat == null || zone == null)
                return;

            GameObject go = new GameObject("ZoneProps");
            go.transform.SetParent(transform, false);
            root = go.transform;

            Material accent = mat.GlowInstance(mat.WhiteGlow, zone.Accent, 2.4f, 0.9f);
            materials.Add(accent);
            Material accentSoft = mat.GlowInstance(mat.WhiteGlow, zone.Accent, 1.1f, 0.42f);
            materials.Add(accentSoft);

            System.Random random = new System.Random(seed);
            switch (zone.ThemeId)
            {
                case 0:
                    BuildLibrary(mat, accent, random);
                    break;
                case 1:
                    BuildNetworkLab(mat, accent, accentSoft, random);
                    break;
                case 2:
                    BuildProgrammingRoom(mat, accent, random);
                    break;
                case 3:
                    BuildDataCenter(mat, accent, accentSoft, random);
                    break;
                default:
                    BuildPhysicsLab(mat, accent, accentSoft, random);
                    break;
            }
        }

        // ------------------------------------------------------------- zones

        private void BuildLibrary(MaterialLibrary mat, Material accent, System.Random random)
        {
            int count = 16;
            for (int i = 0; i < count; i++)
            {
                float angle = SlotAngle(i, count, random, 0.09f);
                float radius = DistrictRadius(i, random);
                Transform shelf = Slot("Shelf" + i, angle, radius, 0.95f);
                float height = Range(random, 2.4f, 3.8f);

                Geo.Primitive("Frame", shelf, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0f, height * 0.5f, 0f), new Vector3(1.3f, height, 0.62f));
                Geo.Primitive("Top", shelf, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, height + 0.06f, 0f), new Vector3(1.5f, 0.14f, 0.78f));

                int rows = Mathf.Max(2, Mathf.RoundToInt(height / 0.75f));
                for (int row = 1; row < rows; row++)
                {
                    Geo.Primitive("Board", shelf, PrimitiveType.Cube, mat.Stone,
                        new Vector3(0f, row * 0.72f, 0f), new Vector3(1.38f, 0.07f, 0.7f));

                    for (int book = 0; book < 4; book++)
                    {
                        float x = -0.48f + book * 0.32f;
                        float h = Range(random, 0.22f, 0.48f);
                        Material bookMat = random.NextDouble() < 0.3 ? accent : mat.Bronze;
                        Geo.Primitive("Book", shelf, PrimitiveType.Cube, bookMat,
                            new Vector3(x, row * 0.72f + 0.035f + h * 0.5f, 0.02f),
                            new Vector3(0.18f, h, 0.34f),
                            new Vector3(0f, Range(random, -6f, 6f), 0f));
                    }
                }

                Geo.MeshObject("ShelfCrystal", shelf, Geo.OctahedronMesh(1f), accent,
                    new Vector3(0f, height + 0.4f, 0f), new Vector3(0.18f, 0.34f, 0.18f));
            }
        }

        private void BuildNetworkLab(MaterialLibrary mat, Material accent, Material accentSoft,
            System.Random random)
        {
            int count = 14;
            for (int i = 0; i < count; i++)
            {
                float angle = SlotAngle(i, count, random, 0.07f);
                float radius = DistrictRadius(i, random);
                Transform rack = Slot("ServerRack" + i, angle, radius, 0.98f);
                float height = Range(random, 2.6f, 3.6f);

                Geo.Primitive("Cabinet", rack, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0f, height * 0.5f, 0f), new Vector3(1.5f, height, 0.85f));
                Geo.Primitive("Top", rack, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, height + 0.05f, 0f), new Vector3(1.64f, 0.12f, 0.98f));

                int slots = Mathf.Max(3, Mathf.RoundToInt(height / 0.55f));
                for (int slot = 0; slot < slots; slot++)
                {
                    float y = 0.34f + slot * 0.52f;
                    Geo.Primitive("Unit", rack, PrimitiveType.Cube, mat.Stone,
                        new Vector3(0f, y, 0.44f), new Vector3(1.3f, 0.26f, 0.04f));

                    Material lightMat = random.NextDouble() < 0.4 ? accent : accentSoft;
                    for (int dot = 0; dot < 3; dot++)
                    {
                        Geo.Primitive("Led", rack, PrimitiveType.Cube, lightMat,
                            new Vector3(-0.35f + dot * 0.18f, y, 0.47f),
                            new Vector3(0.07f, 0.05f, 0.02f));
                    }
                }

                Geo.Primitive("Cable", rack, PrimitiveType.Cylinder, accentSoft,
                    new Vector3(0.55f, height * 0.5f, 0.5f), new Vector3(0.05f, height * 0.45f, 0.05f),
                    new Vector3(Range(random, -4f, 4f), 0f, 0f));
            }
        }

        private void BuildProgrammingRoom(MaterialLibrary mat, Material accent, System.Random random)
        {
            int count = 13;
            for (int i = 0; i < count; i++)
            {
                float angle = SlotAngle(i, count, random, 0.06f);
                float radius = DistrictRadius(i, random);
                Transform desk = Slot("Desk" + i, angle, radius, 1.2f);
                float yaw = Range(random, -18f, 18f);

                Geo.Primitive("Top", desk, PrimitiveType.Cube, mat.Stone,
                    new Vector3(0f, 1.02f, 0f), new Vector3(2.3f, 0.14f, 1.05f),
                    new Vector3(0f, yaw, 0f));
                Geo.Primitive("LegL", desk, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(-0.95f, 0.5f, 0f), new Vector3(0.14f, 1f, 0.86f));
                Geo.Primitive("LegR", desk, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0.95f, 0.5f, 0f), new Vector3(0.14f, 1f, 0.86f));

                Transform monitor = Geo.Empty("Monitor", desk, new Vector3(0f, 1.34f, -0.06f),
                    new Vector3(0f, yaw, 0f)).transform;
                Geo.Primitive("Screen", monitor, PrimitiveType.Cube, mat.StoneDark,
                    new Vector3(0f, 0.34f, 0f), new Vector3(0.95f, 0.58f, 0.09f));
                Geo.Primitive("Glow", monitor, PrimitiveType.Cube, accent,
                    new Vector3(0f, 0.34f, 0.055f), new Vector3(0.8f, 0.44f, 0.02f));
                Geo.Primitive("Stand", monitor, PrimitiveType.Cube, mat.Bronze,
                    new Vector3(0f, 0.03f, -0.08f), new Vector3(0.12f, 0.08f, 0.16f));

                for (int key = 0; key < 3; key++)
                {
                    Geo.Primitive("Key", desk, PrimitiveType.Cube,
                        key == 1 ? accent : mat.Bronze,
                        new Vector3(-0.22f + key * 0.22f, 1.11f, 0.3f),
                        new Vector3(0.16f, 0.035f, 0.12f));
                }
            }
        }

        private void BuildDataCenter(MaterialLibrary mat, Material accent, Material accentSoft,
            System.Random random)
        {
            int count = 12;
            for (int i = 0; i < count; i++)
            {
                float angle = SlotAngle(i, count, random, 0.08f);
                float radius = DistrictRadius(i, random);
                Transform totem = Slot("DataTotem" + i, angle, radius, 0.78f);
                float height = Range(random, 2.2f, 3.6f);

                Geo.Primitive("Column", totem, PrimitiveType.Cylinder, mat.StoneDark,
                    new Vector3(0f, height * 0.5f, 0f), new Vector3(0.72f, height * 0.5f, 0.72f));

                int discs = Mathf.Max(2, Mathf.RoundToInt(height / 0.7f));
                for (int disc = 0; disc < discs; disc++)
                {
                    Geo.Primitive("Disc", totem, PrimitiveType.Cylinder, mat.Stone,
                        new Vector3(0f, 0.36f + disc * 0.68f, 0f), new Vector3(1.05f, 0.08f, 1.05f));
                    Geo.MeshObject("Halo" + disc, totem, Geo.RingMesh(1.12f, 1.23f, 40),
                        disc % 2 == 0 ? accent : accentSoft,
                        new Vector3(0f, 0.36f + disc * 0.68f, 0f), Vector3.one);
                }

                Geo.MeshObject("DataCore", totem, Geo.OctahedronMesh(1f), accent,
                    new Vector3(0f, height + 0.45f, 0f), new Vector3(0.28f, 0.55f, 0.28f));
            }
        }

        private void BuildPhysicsLab(MaterialLibrary mat, Material accent, Material accentSoft,
            System.Random random)
        {
            int count = 11;
            for (int i = 0; i < count; i++)
            {
                float angle = SlotAngle(i, count, random, 0.09f);
                float radius = DistrictRadius(i, random);
                Transform rig = Slot("PhysicsRig" + i, angle, radius, 1.15f);

                Geo.Primitive("Base", rig, PrimitiveType.Cylinder, mat.StoneDark,
                    new Vector3(0f, 0.12f, 0f), new Vector3(0.85f, 0.12f, 0.85f));
                Geo.Primitive("Post", rig, PrimitiveType.Cylinder, mat.Stone,
                    new Vector3(0f, 1.25f, 0f), new Vector3(0.1f, 1.15f, 0.1f));
                Geo.Primitive("Arm", rig, PrimitiveType.Cube, mat.Bronze,
                    new Vector3(0f, 2.42f, 0f), new Vector3(2.1f, 0.1f, 0.1f),
                    new Vector3(0f, 0f, Range(random, -6f, 6f)));

                for (int side = -1; side <= 1; side += 2)
                {
                    float length = Range(random, 0.55f, 1.05f);
                    Transform pendulum = Geo.Empty("Pendulum", rig,
                        new Vector3(side * 0.9f, 2.38f, 0f),
                        new Vector3(0f, 0f, side * Range(random, -16f, 16f))).transform;
                    Geo.Primitive("String", pendulum, PrimitiveType.Cylinder, mat.StoneLight,
                        new Vector3(0f, -length * 0.5f, 0f), new Vector3(0.025f, length * 0.5f, 0.025f));
                    Geo.Primitive("Weight", pendulum, PrimitiveType.Sphere, mat.Bronze,
                        new Vector3(0f, -length, 0f), new Vector3(0.22f, 0.22f, 0.22f));
                }

                float orbit = 2.1f + Range(random, 0f, 0.6f);
                for (int shard = 0; shard < 3; shard++)
                {
                    float theta = shard / 3f * Mathf.PI * 2f + Range(random, -0.3f, 0.3f);
                    Vector3 position = new Vector3(Mathf.Cos(theta) * 0.6f, orbit + shard * 0.28f,
                        Mathf.Sin(theta) * 0.6f);
                    GameObject orb = Geo.MeshObject("Orb" + shard, rig, Geo.OctahedronMesh(1f),
                        shard == 0 ? accent : accentSoft, position, Vector3.one * Range(random, 0.1f, 0.2f));
                    SlowSpin spin = orb.AddComponent<SlowSpin>();
                    spin.axis = Vector3.up;
                    spin.speed = Range(random, 18f, 42f);
                    spin.bobAmount = 0.12f;
                    spin.bobSpeed = 1.3f;
                }
            }
        }

        // ------------------------------------------------------------- helpers

        private Transform Slot(string name, float angle, float radius, float footprint)
        {
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Transform slot = Geo.Empty(name, root,
                new Vector3(direction.x * radius, 0f, direction.z * radius),
                new Vector3(0f, -angle * Mathf.Rad2Deg, 0f)).transform;

            if (footprint > 0f)
            {
                BoxCollider collider = slot.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 1f, 0f);
                collider.size = new Vector3(footprint * 2f, 2f, footprint * 2f);
                if (GameManager.Instance != null)
                    GameManager.Instance.RegisterObstacle(slot.position, footprint);
            }

            return slot;
        }

        private static float SlotAngle(int index, int count, System.Random random, float jitter)
        {
            float baseAngle = index / (float)count * Mathf.PI * 2f;
            return baseAngle + Range(random, -jitter, jitter);
        }

        // Spread the props across three concentric districts so the campus reads
        // as a map instead of a single ring around the spawn point.
        private static float DistrictRadius(int index, System.Random random)
        {
            return 14f + (index % 3) * 5.7f + Range(random, -0.8f, 1.2f);
        }

        private static float Range(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        public void Clear()
        {
            if (root != null)
            {
                Destroy(root.gameObject);
                root = null;
            }

            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i] != null)
                    DemoAssets.Release(materials[i]);
            }
            materials.Clear();
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
