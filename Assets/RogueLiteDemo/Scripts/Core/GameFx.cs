using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Procedural combat feedback: slashes, sparks, trails, lightning, debris.
    /// All effects are made of the same placeholder vocabulary as the characters.
    /// </summary>
    public static class GameFx
    {
        private static GameManager Game => GameManager.Instance;
        private static MaterialLibrary Mat => Game != null ? Game.Mat : null;
        private static Transform Root => Game != null && Game.FxRoot != null ? Game.FxRoot : null;

        private static void Attach(GameObject go)
        {
            if (Root != null)
                go.transform.SetParent(Root, true);
        }

        // ------------------------------------------------------------- bursts

        public static void Burst(Vector3 position, Color color, int count, float speed,
            float size, float life, float gravity = 0.7f, float spread = 0.28f)
        {
            if (Mat == null)
                return;

            GameObject go = new GameObject("Particles");
            Attach(go);
            go.transform.position = position;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;
            shape.radiusThickness = 0.65f;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colorModule = ps.colorOverLifetime;
            colorModule.enabled = true;
            colorModule.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeModule = ps.sizeOverLifetime;
            sizeModule.enabled = true;
            sizeModule.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat.ParticleGlow;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
            Object.Destroy(go, life + 1.5f);
        }

        // ------------------------------------------------------------- rings & slashes

        public static void Ring(Vector3 position, float fromRadius, float toRadius, Color color,
            float duration, float width = 0.12f)
        {
            if (Mat == null)
                return;

            Material material = Mat.GlowInstance(Mat.WhiteGlow, color, 3.2f, 0.95f);
            Mesh mesh = Geo.RingMesh(0.94f, 1f, 64);

            GameObject go = Geo.MeshObject("Shockwave", Root, mesh, material, Vector3.zero, Vector3.one);
            go.transform.position = new Vector3(position.x, 0.055f, position.z);

            EffectFade fade = go.AddComponent<EffectFade>();
            fade.Configure(duration, 0.95f, 0f, 0f, true,
                Vector3.one * fromRadius, Vector3.one * toRadius, 0f, true);

            // Thickness is implied by the ring's radial band; a second thin echo sells the punch.
            if (width > 0.13f)
            {
                Material inner = Mat.GlowInstance(Mat.WhiteGlow, Color.white, 2f, 0.7f);
                GameObject echo = Geo.MeshObject("ShockwaveInner", Root, Geo.RingMesh(0.975f, 1f, 64),
                    inner, Vector3.zero, Vector3.one);
                echo.transform.position = new Vector3(position.x, 0.06f, position.z);
                EffectFade echoFade = echo.AddComponent<EffectFade>();
                echoFade.Configure(duration * 0.7f, 0.7f, 0f, 0f, true,
                    Vector3.one * fromRadius * 0.9f, Vector3.one * toRadius * 0.82f, 0f, true);
            }
        }

        public static void Slash(Vector3 playerPosition, Quaternion rotation, Color color,
            float radius, float duration)
        {
            if (Mat == null)
                return;

            float yaw = rotation.eulerAngles.y;
            Material material = Mat.GlowInstance(Mat.WhiteGlow, color, 3.4f, 0.95f);
            GameObject go = Geo.MeshObject("Slash", Root, Geo.ArcMesh(0.52f, 1f, 132f, 26), material,
                Vector3.zero, Vector3.one);
            go.transform.position = playerPosition + Vector3.up * 0.88f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, -4f);

            EffectFade fade = go.AddComponent<EffectFade>();
            fade.Configure(duration, 0.9f, 0f, 55f, true,
                Vector3.one * (radius * 0.72f), Vector3.one * (radius * 1.02f), 0f, true);

            Material groundMaterial = Mat.GlowInstance(Mat.WhiteGlow, color, 1.7f, 0.42f);
            GameObject ground = Geo.MeshObject("SlashGround", Root, Geo.ArcMesh(0.55f, 1f, 132f, 26),
                groundMaterial, Vector3.zero, Vector3.one);
            ground.transform.position = playerPosition + Vector3.up * 0.065f;
            ground.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            EffectFade groundFade = ground.AddComponent<EffectFade>();
            groundFade.Configure(duration * 0.85f, 0.5f, 0f, 20f, true,
                Vector3.one * (radius * 0.68f), Vector3.one * (radius * 0.96f), 0f, true);
        }

        public static void HitSpark(Vector3 position, Color color, bool heavy)
        {
            Burst(position, color, heavy ? 24 : 12, heavy ? 8.5f : 5.5f,
                heavy ? 0.13f : 0.085f, heavy ? 0.42f : 0.3f, 0.9f, 0.16f);

            if (heavy)
                Burst(position, UIFactory.Hex("#FFF2C4"), 8, 3.5f, 0.18f, 0.35f, -0.2f, 0.25f);
        }

        public static void DashBurst(Vector3 position, Vector3 direction)
        {
            Burst(position + Vector3.up * 0.25f, UIFactory.Hex("#71ECFF"), 12, 4.5f, 0.07f, 0.32f, 0.3f, 0.2f);
            Ring(position, 0.2f, 1f, UIFactory.Hex("#71ECFF"), 0.22f);
        }

        public static void DashEnd(Vector3 position, Vector3 direction)
        {
            Ring(position, 0.3f, 1.35f, UIFactory.Hex("#8DEBFF"), 0.26f);
            Burst(position + Vector3.up * 0.1f, UIFactory.Hex("#8DEBFF"), 8, 2.2f, 0.06f, 0.3f, 0.1f, 0.3f);
        }

        public static void Afterimage(Vector3 position, Quaternion rotation, Color color, bool enemy)
        {
            if (Mat == null)
                return;

            Material material = Mat.GlowInstance(enemy ? Mat.GhostPurple : Mat.GhostCyan, color,
                enemy ? 1.4f : 1.8f, 0.42f);

            GameObject go;
            if (enemy)
            {
                go = Geo.MeshObject("Afterimage", Root, Geo.ConeMesh(0.64f, 1.62f, 7), material,
                    Vector3.zero, new Vector3(1.08f, 1.04f, 1.08f));
                go.transform.position = position + Vector3.up * 0.3f;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Afterimage";
                Collider collider = go.GetComponent<Collider>();
                if (collider != null)
                    Object.Destroy(collider);
                go.transform.SetParent(Root, true);
                go.transform.position = position + Vector3.up * 0.95f;
                go.transform.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
                go.transform.localScale = new Vector3(0.52f, 0.76f, 0.4f);
                go.GetComponent<Renderer>().sharedMaterial = material;
            }

            EffectFade fade = go.AddComponent<EffectFade>();
            fade.Configure(0.3f, 0.42f, 0f, 0f, false, null, null, 0f, true);
        }

        // ------------------------------------------------------------- lightning

        public static void LightningNova(Vector3 center, float radius)
        {
            Color gold = UIFactory.Hex("#FFD45C");
            Color white = UIFactory.Hex("#FFF6DA");

            Ring(center, 0.5f, radius * 1.08f, gold, 0.55f, 0.18f);
            Ring(center, 0.2f, radius * 0.7f, white, 0.34f, 0.1f);

            int bolts = 7;
            for (int i = 0; i < bolts; i++)
            {
                float angle = i / (float)bolts * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float distance = Random.Range(radius * 0.25f, radius * 0.92f);
                Vector3 end = center + new Vector3(Mathf.Cos(angle) * distance, 0.12f, Mathf.Sin(angle) * distance);
                Vector3 start = end + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(5.5f, 8.5f), Random.Range(-1.4f, 1.4f));
                Bolt(start, end, gold, 0.14f, Random.Range(0.18f, 0.3f));
            }

            Bolt(center + Vector3.up * 8.5f, center + Vector3.up * 0.1f, white, 0.4f, 0.42f);
            Bolt(center + new Vector3(2.2f, 7f, -1.2f), center + new Vector3(0.4f, 0.1f, 0.2f), gold, 0.22f, 0.3f);

            Burst(center + Vector3.up * 0.5f, gold, 46, 10.5f, 0.15f, 0.55f, 0.2f, 0.35f);
            Burst(center + Vector3.up * 1.2f, white, 18, 5f, 0.25f, 0.35f, -0.2f, 0.6f);

            GameObject lightGo = new GameObject("NovaLight");
            Attach(lightGo);
            lightGo.transform.position = center + Vector3.up * 2.2f;
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = gold;
            light.range = 12f;
            light.intensity = 16f;
            light.shadows = LightShadows.None;
            LightPulse pulse = lightGo.AddComponent<LightPulse>();
            pulse.duration = 0.45f;
            pulse.startIntensity = 16f;
            pulse.endIntensity = 0f;

            CameraFlash(0.35f, gold);
        }

        private static void Bolt(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            if (Mat == null)
                return;

            GameObject go = new GameObject("LightningBolt");
            Attach(go);

            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 12;
            line.startWidth = width;
            line.endWidth = width * 0.28f;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            Vector3[] points = new Vector3[12];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (points.Length - 1f);
                Vector3 point = Vector3.Lerp(from, to, t);
                float taper = Mathf.Sin(t * Mathf.PI);
                point += new Vector3(
                    Random.Range(-0.34f, 0.34f),
                    Random.Range(-0.18f, 0.18f),
                    Random.Range(-0.34f, 0.34f)) * taper;
                points[i] = point;
            }

            line.SetPositions(points);
            line.startColor = Color.white;
            line.endColor = color;

            line.sharedMaterial = Mat.GlowInstance(Mat.WhiteGlow, Color.white, 3.6f, 1f);

            EffectFade fade = go.AddComponent<EffectFade>();
            fade.Configure(duration, 1f, 0f, 0f, false, null, null, 0f, true);
        }

        public static void TelegraphBurst(Vector3 position, Vector3 direction)
        {
            Burst(position, UIFactory.Hex("#FF4A3A"), 10, 3.2f, 0.08f, 0.3f, 1.2f, 0.2f);
        }

        // ------------------------------------------------------------- other

        public static void HealBurst(Vector3 position)
        {
            Color green = UIFactory.Hex("#7DFFB2");
            Ring(position, 0.35f, 1.7f, green, 0.55f, 0.14f);
            Burst(position + Vector3.up * 0.6f, green, 22, 2.2f, 0.1f, 0.8f, -0.35f, 0.45f);
            Burst(position + Vector3.up * 0.6f, UIFactory.Hex("#FFF1A8"), 8, 1.5f, 0.12f, 0.7f, -0.2f, 0.5f);
        }

        public static void SpawnPortal(Vector3 position)
        {
            Color purple = UIFactory.Hex("#A86BFF");
            Ring(position, 0.25f, 2.6f, purple, 0.9f, 0.16f);
            Ring(position, 0.1f, 1.5f, UIFactory.Hex("#E0C8FF"), 0.55f, 0.1f);
            Burst(position + Vector3.up * 0.35f, purple, 30, 3.2f, 0.13f, 1.1f, -0.35f, 0.5f);

            GameObject lightGo = new GameObject("SpawnLight");
            Attach(lightGo);
            lightGo.transform.position = position + Vector3.up * 0.8f;
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = purple;
            light.range = 7f;
            light.intensity = 6f;
            light.shadows = LightShadows.None;
            LightPulse pulse = lightGo.AddComponent<LightPulse>();
            pulse.duration = 0.9f;
            pulse.startIntensity = 6f;
            pulse.endIntensity = 0f;
        }

        public static void EnemyShatter(Vector3 position, MaterialLibrary materials)
        {
            Color orange = UIFactory.Hex("#FF7A22");
            Color purple = UIFactory.Hex("#7A48C8");

            for (int i = 0; i < 18; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.5f, 0.55f),
                    Random.Range(-0.45f, 0.45f));
                PrimitiveType type = i % 4 == 0 ? PrimitiveType.Cube : PrimitiveType.Sphere;
                Material material = i % 5 == 0 ? materials.EnemyCore : (i % 2 == 0 ? materials.EnemyBody : materials.EnemyBodyLight);

                GameObject piece = Geo.Primitive("Shard", Root, type, material,
                    position + offset, Vector3.one * Random.Range(0.09f, 0.2f));
                piece.transform.position = position + offset;

                Debris debris = piece.AddComponent<Debris>();
                Vector3 velocity = new Vector3(Random.Range(-5f, 5f), Random.Range(2f, 7f), Random.Range(-5f, 5f));
                debris.Velocity = velocity;
                debris.AngularVelocity = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f),
                    Random.Range(-360f, 360f));
                debris.Lifetime = Random.Range(0.8f, 1.4f);
            }

            Burst(position, purple, 28, 8f, 0.14f, 0.6f, 0.6f, 0.4f);
            Burst(position, orange, 18, 6f, 0.1f, 0.5f, 0.3f, 0.3f);
            Ring(position, 0.4f, 2.2f, purple, 0.5f, 0.15f);

            GameObject lightGo = new GameObject("DeathLight");
            Attach(lightGo);
            lightGo.transform.position = position;
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = orange;
            light.range = 8f;
            light.intensity = 9f;
            light.shadows = LightShadows.None;
            LightPulse pulse = lightGo.AddComponent<LightPulse>();
            pulse.duration = 0.4f;
            pulse.startIntensity = 9f;
            pulse.endIntensity = 0f;
        }

        public static void CameraFlash(float strength, Color color)
        {
            if (Game != null && Game.Hud != null)
                Game.Hud.FlashScreen(color, strength);
        }
    }
}
