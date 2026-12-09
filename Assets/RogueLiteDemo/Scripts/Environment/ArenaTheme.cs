using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLiteDemo
{
    /// <summary>
    /// Recolors the shared arena for the current zone without rebuilding it.
    /// This keeps the procedural run cheap while still giving every zone its
    /// own atmosphere and identity.
    /// </summary>
    public class ArenaTheme : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public Light Sun { get; set; }
        public Light Rim { get; set; }
        public Light Fill { get; set; }
        public Material Emblem { get; set; }
        public Material Windows { get; set; }
        public ArenaProps Props { get; set; }

        public void Apply(ZoneDefinition zone)
        {
            if (zone == null)
                return;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = zone.Ambient;
            RenderSettings.ambientEquatorColor = Color.Lerp(zone.Ambient, Color.black, 0.5f);
            RenderSettings.ambientGroundColor = Color.black;
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.fogColor = zone.Fog;

            if (Sun != null)
                Sun.color = Color.Lerp(new Color(1f, 0.9f, 0.75f), zone.Accent, 0.22f);
            if (Rim != null)
                Rim.color = zone.Accent;
            if (Fill != null)
                Fill.color = zone.Accent;
            if (Emblem != null)
                Emblem.SetColor(ColorId, zone.Accent.linear);
            if (Windows != null)
                Windows.SetColor(ColorId, Color.Lerp(zone.Accent, Color.white, 0.25f).linear);
        }
    }
}
