using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Tiny generic effect driver: fades a transparent material, scales and
    /// rotates a transform, then destroys itself.
    /// </summary>
    public class EffectFade : MonoBehaviour
    {
        public float duration = 0.25f;
        public float delay = 0f;
        public Vector3 scaleFrom = Vector3.one;
        public Vector3 scaleTo = Vector3.one;
        public bool animateScale = false;
        public float startAlpha = 1f;
        public float endAlpha = 0f;
        public float spinSpeed = 0f;
        public bool destroyMaterial = false;

        private Material material;
        private LineRenderer line;
        private Color lineStart;
        private Color lineEnd;
        private float time;
        private bool cached;
        private bool finished;

        public void Configure(
            float life,
            float fromAlpha = 1f,
            float toAlpha = 0f,
            float spin = 0f,
            bool scale = false,
            Vector3? fromScale = null,
            Vector3? toScale = null,
            float wait = 0f,
            bool killMaterial = false)
        {
            duration = Mathf.Max(0.01f, life);
            startAlpha = fromAlpha;
            endAlpha = toAlpha;
            spinSpeed = spin;
            animateScale = scale;
            scaleFrom = fromScale ?? transform.localScale;
            scaleTo = toScale ?? transform.localScale;
            delay = wait;
            destroyMaterial = killMaterial;
        }

        private void Cache()
        {
            cached = true;

            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
                material = renderer.material;

            line = GetComponent<LineRenderer>();
            if (line != null)
            {
                material = line.material;
                lineStart = line.startColor;
                lineEnd = line.endColor;
            }
        }

        private void Update()
        {
            if (finished)
                return;

            if (!cached)
                Cache();

            time += Time.deltaTime;
            if (time < delay)
                return;

            float t = Mathf.Clamp01((time - delay) / duration);
            float alpha = Mathf.Lerp(startAlpha, endAlpha, t);

            if (material != null && material.HasProperty("_Alpha"))
                material.SetFloat("_Alpha", alpha);

            if (line != null)
            {
                Color a = lineStart;
                Color b = lineEnd;
                a.a *= alpha;
                b.a *= alpha;
                line.startColor = a;
                line.endColor = b;
            }

            if (animateScale)
                transform.localScale = Vector3.Lerp(scaleFrom, scaleTo, t);

            if (Mathf.Abs(spinSpeed) > 0.01f)
                transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);

            if (t >= 1f)
            {
                finished = true;
                if (destroyMaterial && material != null)
                    DemoAssets.Release(material);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (!finished && destroyMaterial && material != null)
                DemoAssets.Release(material);
        }
    }
}
