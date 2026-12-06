using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>Slow decorative rotation for floating rocks and crystals.</summary>
    public class SlowSpin : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float speed = 8f;
        public float bobAmount = 0f;
        public float bobSpeed = 0.7f;

        private Vector3 startPosition;
        private float seed;

        private void Start()
        {
            startPosition = transform.localPosition;
            seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);

            if (bobAmount > 0f)
            {
                transform.localPosition = startPosition + Vector3.up *
                    (Mathf.Sin(Time.time * bobSpeed + seed) * bobAmount);
            }
        }
    }
}
