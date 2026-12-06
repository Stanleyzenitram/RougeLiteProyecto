using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>Flickering fire light for the arena braziers.</summary>
    public class Brazier : MonoBehaviour
    {
        private Light fireLight;
        private Transform flame;
        private Transform flameCore;
        private float baseIntensity;
        private float seed;
        private Vector3 flameScale;

        public void Setup(Light lightSource, Transform flameTransform, Transform coreTransform)
        {
            fireLight = lightSource;
            flame = flameTransform;
            flameCore = coreTransform;
            seed = Random.Range(0f, 100f);

            if (fireLight != null)
                baseIntensity = fireLight.intensity;
            if (flame != null)
                flameScale = flame.localScale;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(Time.time * 5.5f + seed, seed * 0.73f);
            float noise2 = Mathf.PerlinNoise(Time.time * 9f + seed * 2f, seed);

            if (fireLight != null)
                fireLight.intensity = baseIntensity * (0.78f + noise * 0.35f);

            if (flame != null)
            {
                flame.localScale = new Vector3(
                    flameScale.x * (0.9f + noise2 * 0.2f),
                    flameScale.y * (0.85f + noise * 0.4f),
                    flameScale.z * (0.9f + noise2 * 0.2f));

                flame.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);
            }

            if (flameCore != null)
                flameCore.Rotate(0f, -55f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
