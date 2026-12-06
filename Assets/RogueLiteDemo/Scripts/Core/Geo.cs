using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLiteDemo
{
    /// <summary>
    /// Small factory for placeholder geometry. Every visual in the demo is made
    /// from these primitives so real art can be swapped in later.
    /// </summary>
    public static class Geo
    {
        public static readonly List<Mesh> GeneratedMeshes = new List<Mesh>();

        // ---------------------------------------------------------------- primitives

        public static GameObject Primitive(
            string name,
            Transform parent,
            PrimitiveType type,
            Material material,
            Vector3 localPosition,
            Vector3 localScale,
            Vector3 localEuler = default,
            bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;

            if (!keepCollider)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null)
                    DemoAssets.SafeDestroy(collider);
            }

            SetTransform(go.transform, parent, localPosition, localScale, localEuler);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
                renderer.sharedMaterial = material;

            return go;
        }

        public static GameObject MeshObject(
            string name,
            Transform parent,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Vector3 localScale,
            Vector3 localEuler = default,
            bool castShadows = false)
        {
            GameObject go = new GameObject(name);
            SetTransform(go.transform, parent, localPosition, localScale, localEuler);

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = castShadows;

            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition, Vector3 localEuler = default)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localEulerAngles = localEuler;
            return go;
        }

        private static void SetTransform(Transform t, Transform parent, Vector3 position, Vector3 scale, Vector3 euler)
        {
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = scale;
            t.localEulerAngles = euler;
        }

        // ---------------------------------------------------------------- meshes

        public static Mesh ArcMesh(float innerRadius, float outerRadius, float spanDegrees, int segments)
        {
            segments = Mathf.Max(2, segments);
            float halfSpan = spanDegrees * 0.5f * Mathf.Deg2Rad;

            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(-halfSpan, halfSpan, t);
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                vertices[i * 2] = new Vector3(sin * innerRadius, 0f, cos * innerRadius);
                vertices[i * 2 + 1] = new Vector3(sin * outerRadius, 0f, cos * outerRadius);
                uv[i * 2] = new Vector2(0f, t);
                uv[i * 2 + 1] = new Vector2(1f, t);

                float alpha = Mathf.Sin(t * Mathf.PI);
                colors[i * 2] = new Color(1f, 1f, 1f, alpha);
                colors[i * 2 + 1] = new Color(1f, 1f, 1f, alpha);

                if (i < segments)
                {
                    int v = i * 2;
                    int n = (i + 1) * 2;
                    triangles[i * 6 + 0] = v;
                    triangles[i * 6 + 1] = v + 1;
                    triangles[i * 6 + 2] = n;
                    triangles[i * 6 + 3] = n;
                    triangles[i * 6 + 4] = v + 1;
                    triangles[i * 6 + 5] = n + 1;
                }
            }

            Mesh mesh = new Mesh { name = "Arc" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static Mesh RingMesh(float innerRadius, float outerRadius, int segments)
        {
            return ArcMesh(innerRadius, outerRadius, 360f, segments);
        }

        public static Mesh QuadMesh()
        {
            Vector3[] vertices =
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };

            Vector2[] uv =
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };

            Color[] colors =
            {
                Color.white, Color.white, Color.white, Color.white
            };

            int[] triangles =
            {
                0, 1, 2,
                2, 1, 3
            };

            Mesh mesh = new Mesh { name = "Quad" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static Mesh CircleMesh(float radius, int segments)
        {            segments = Mathf.Max(3, segments);
            Vector3[] vertices = new Vector3[segments + 1];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 3];

            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                vertices[i + 1] = new Vector3(x * radius, 0f, z * radius);
                uv[i + 1] = new Vector2(0.5f + x * 0.5f, 0.5f + z * 0.5f);

                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = ((i + 1) % segments) + 1;
            }

            Mesh mesh = new Mesh { name = "Circle" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static Mesh ConeMesh(float radius, float height, int segments)
        {
            segments = Mathf.Max(3, segments);
            int tipIndex = segments + 1;

            Vector3[] vertices = new Vector3[segments + 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 6];

            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                vertices[i + 1] = new Vector3(x * radius, 0f, z * radius);
                uv[i + 1] = new Vector2(0.5f + x * 0.5f, 0.5f + z * 0.5f);

                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = ((i + 1) % segments) + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            vertices[tipIndex] = new Vector3(0f, height, 0f);
            uv[tipIndex] = new Vector2(0.5f, 1f);

            int sideStart = segments * 3;
            for (int i = 0; i < segments; i++)
            {
                int a = i + 1;
                int b = ((i + 1) % segments) + 1;
                triangles[sideStart + i * 3 + 0] = a;
                triangles[sideStart + i * 3 + 1] = b;
                triangles[sideStart + i * 3 + 2] = tipIndex;
            }

            Mesh mesh = new Mesh { name = "Cone" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static Mesh OctahedronMesh(float radius)
        {
            Vector3[] vertices =
            {
                new Vector3(0f, radius, 0f),
                new Vector3(0f, -radius, 0f),
                new Vector3(radius, 0f, 0f),
                new Vector3(-radius, 0f, 0f),
                new Vector3(0f, 0f, radius),
                new Vector3(0f, 0f, -radius)
            };

            int[] triangles =
            {
                0, 4, 2, 0, 2, 5, 0, 5, 3, 0, 3, 4,
                1, 2, 4, 1, 5, 2, 1, 3, 5, 1, 4, 3
            };

            Mesh mesh = new Mesh { name = "Octahedron" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static Mesh ShardMesh(float width, float height)
        {
            Vector3[] vertices =
            {
                new Vector3(-width * 0.5f, 0f, 0f),
                new Vector3(width * 0.5f, 0f, 0f),
                new Vector3(0f, height, 0f),
                new Vector3(0f, 0f, width * 0.5f)
            };

            int[] triangles =
            {
                0, 1, 2,
                1, 3, 2,
                3, 0, 2,
                0, 3, 1
            };

            Mesh mesh = new Mesh { name = "Shard" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GeneratedMeshes.Add(mesh);
            return mesh;
        }

        public static void ReleaseGeneratedMeshes()
        {
            for (int i = 0; i < GeneratedMeshes.Count; i++)
                if (GeneratedMeshes[i] != null)
                    DemoAssets.SafeDestroy(GeneratedMeshes[i]);
            GeneratedMeshes.Clear();
        }
    }
}
