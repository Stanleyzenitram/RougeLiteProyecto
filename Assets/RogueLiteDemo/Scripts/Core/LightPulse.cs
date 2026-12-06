using UnityEngine;

namespace RogueLiteDemo
{
    public class LightPulse : MonoBehaviour
    {
        public float duration = 0.25f;
        public float startIntensity = 8f;
        public float endIntensity = 0f;
        public AnimationCurve curve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        private Light source;
        private float time;

        private void Awake()
        {
            source = GetComponent<Light>();
        }

        private void Update()
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / Mathf.Max(0.01f, duration));
            if (source != null)
                source.intensity = Mathf.Lerp(startIntensity, endIntensity, curve.Evaluate(t));

            if (t >= 1f)
                Destroy(gameObject);
        }
    }
}
