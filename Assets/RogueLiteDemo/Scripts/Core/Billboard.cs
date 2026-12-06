using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>Keeps a quad (health bar, marker) facing the camera.</summary>
    public class Billboard : MonoBehaviour
    {
        private Camera cam;

        private void LateUpdate()
        {
            if (cam == null)
                cam = Camera.main;
            if (cam == null)
                return;

            Vector3 direction = cam.transform.position - transform.position;
            if (direction.sqrMagnitude < 0.0001f)
                return;

            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }
}
