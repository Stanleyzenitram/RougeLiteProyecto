using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLiteDemo
{
    /// <summary>
    /// Central palette for the placeholder art. Swap these materials for real
    /// ones later without touching gameplay code.
    /// </summary>
    public class MaterialLibrary : IDisposable
    {
        public Shader GlowShader { get; private set; }
        public Texture2D SoftCircle { get; private set; }

        public Material Stone { get; private set; }
        public Material StoneDark { get; private set; }
        public Material StoneLight { get; private set; }
        public Material StoneEdge { get; private set; }
        public Material CampusIvory { get; private set; }
        public Material CampusGreen { get; private set; }
        public Material Gold { get; private set; }
        public Material Bronze { get; private set; }
        public Material PlayerArmor { get; private set; }
        public Material PlayerArmorDark { get; private set; }
        public Material PlayerCape { get; private set; }
        public Material PlayerCapeDark { get; private set; }
        public Material PlayerAccent { get; private set; }
        public Material Blade { get; private set; }
        public Material EnemyBody { get; private set; }
        public Material EnemyBodyLight { get; private set; }
        public Material EnemyCloth { get; private set; }
        public Material EnemyCore { get; private set; }
        public Material EnemyEye { get; private set; }

        public Material WhiteGlow { get; private set; }
        public Material CyanGlow { get; private set; }
        public Material GoldGlow { get; private set; }
        public Material OrangeGlow { get; private set; }
        public Material PurpleGlow { get; private set; }
        public Material RedGlow { get; private set; }
        public Material ParticleGlow { get; private set; }
        public Material ShadowBlob { get; private set; }
        public Material Telegraph { get; private set; }
        public Material HealthBarBack { get; private set; }
        public Material HealthBarPlayer { get; private set; }
        public Material HealthBarEnemy { get; private set; }
        public Material GhostCyan { get; private set; }
        public Material GhostPurple { get; private set; }

        public MaterialLibrary()
        {
            GlowShader = Resources.Load<Shader>("Shaders/Glow");
            if (GlowShader == null)
                GlowShader = Shader.Find("RogueLite/Glow");

            SoftCircle = CreateRadialTexture(64);
            SoftCircle.name = "SoftCircle";
            DemoAssets.Track(SoftCircle);

            // Stone and architecture ------------------------------------------------
            Stone = Lit(Hex("#3B404C"), 0.05f, 0.32f);
            StoneDark = Lit(Hex("#22252D"), 0.02f, 0.22f);
            StoneLight = Lit(Hex("#515869"), 0.04f, 0.4f);
            StoneEdge = Lit(Hex("#666F84"), 0.08f, 0.5f);
            CampusIvory = Lit(Hex("#E3D9C9"), 0.02f, 0.25f);
            CampusGreen = Lit(Hex("#26734D"), 0.07f, 0.34f);
            Gold = Lit(Hex("#C9A227"), 0.85f, 0.6f, Hex("#5A4108"), 0.5f);
            Bronze = Lit(Hex("#8C6B45"), 0.6f, 0.45f);

            // Player ---------------------------------------------------------------
            PlayerArmor = Lit(Hex("#D8CDBA"), 0.12f, 0.38f);
            PlayerArmorDark = Lit(Hex("#7A6A55"), 0.35f, 0.35f);
            PlayerCape = Lit(Hex("#A83246"), 0.03f, 0.18f);
            PlayerCapeDark = Lit(Hex("#6D1C2D"), 0.02f, 0.15f);
            PlayerAccent = Lit(Hex("#62E6FF"), 0.2f, 0.75f, Hex("#35D9FF"), 4.5f);
            Blade = Lit(Hex("#F2E7CA"), 0.95f, 0.9f, Hex("#8FE8FF"), 0.8f);

            // Enemy ----------------------------------------------------------------
            EnemyBody = Lit(Hex("#2C1E3F"), 0.15f, 0.28f);
            EnemyBodyLight = Lit(Hex("#4B3169"), 0.1f, 0.32f);
            EnemyCloth = Lit(Hex("#170F24"), 0.02f, 0.15f);
            EnemyCore = Lit(Hex("#FF6B1A"), 0.2f, 0.7f, Hex("#FF4A00"), 6f);
            EnemyEye = Lit(Hex("#FFC36B"), 0.1f, 0.6f, Hex("#FF8A1F"), 8f);

            // Effects --------------------------------------------------------------
            WhiteGlow = NewGlow(Color.white, 2.2f);
            CyanGlow = NewGlow(Hex("#6FF2FF"), 3.2f);
            GoldGlow = NewGlow(Hex("#FFD45C"), 3.5f);
            OrangeGlow = NewGlow(Hex("#FF7A22"), 3.2f);
            PurpleGlow = NewGlow(Hex("#9A63FF"), 2.6f);
            RedGlow = NewGlow(Hex("#FF3B30"), 2.6f);
            ParticleGlow = NewGlow(Color.white, 2.2f, true, SoftCircle);
            Telegraph = NewGlow(Hex("#FF3B30"), 2.4f);
            GhostCyan = NewGlow(Hex("#56DFFF"), 1.4f, false);
            GhostPurple = NewGlow(Hex("#7A48C8"), 1.2f, false);

            // World-space bars -----------------------------------------------------
            HealthBarBack = NewGlow(new Color(0.02f, 0.02f, 0.03f, 0.82f), 1f, false);
            HealthBarPlayer = NewGlow(Hex("#DF5062"), 1.5f, true);
            HealthBarEnemy = NewGlow(Hex("#FF6A35"), 1.6f, true);

            ShadowBlob = NewGlow(new Color(0f, 0f, 0f, 0.55f), 1f, false);
        }

        public Material Lit(Color baseColor, float metallic, float smoothness, Color emission = default, float emissionIntensity = 0f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = new Material(shader) { name = "Lit" };
            material.SetColor("_BaseColor", baseColor.linear);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_SpecularHighlights", 1f);

            if (emissionIntensity > 0f || emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.linear * Mathf.Max(0.01f, emissionIntensity));
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            DemoAssets.Track(material);
            return material;
        }

        public Material NewGlow(Color color, float intensity, bool additive = true, Texture texture = null)
        {
            Material material = new Material(GlowShader) { name = "Glow" };
            Color linear = color.linear;
            if (!additive)
                linear.a = color.a;

            material.SetColor("_Color", linear);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_Alpha", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetTexture("_MainTex", texture != null ? texture : Texture2D.whiteTexture);
            material.renderQueue = (int)RenderQueue.Transparent;
            DemoAssets.Track(material);
            return material;
        }

        public Material GlowInstance(Material source, Color color, float intensity, float alpha = 1f)
        {
            Material material = new Material(source);
            material.SetColor("_Color", color.linear);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_Alpha", alpha);
            DemoAssets.Track(material);
            return material;
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
                return color;
            return Color.white;
        }

        private static Texture2D CreateRadialTexture(int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        public void Dispose()
        {
            // Materials and textures are tracked by DemoAssets and released globally.
        }
    }
}
