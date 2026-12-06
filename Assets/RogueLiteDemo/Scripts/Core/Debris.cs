using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>Simple transform debris used when an enemy dies.</summary>
    public class Debris : MonoBehaviour
    {
        public Vector3 Velocity;
        public Vector3 AngularVelocity;
        public float Gravity = 14f;
        public float Lifetime = 1.1f;

        private float age;

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;

            Velocity += Vector3.down * (Gravity * dt);
            transform.position += Velocity * dt;
            transform.Rotate(AngularVelocity * dt, Space.Self);

            if (transform.position.y < 0.05f)
            {
                transform.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
                Velocity = new Vector3(Velocity.x * 0.7f, -Velocity.y * 0.28f, Velocity.z * 0.7f);
                AngularVelocity *= 0.7f;
            }

            float scale = Mathf.Clamp01(1f - Mathf.InverseLerp(Lifetime * 0.65f, Lifetime, age));
            transform.localScale = Vector3.one * scale;

            if (age >= Lifetime)
                Destroy(gameObject);
        }
    }
}
