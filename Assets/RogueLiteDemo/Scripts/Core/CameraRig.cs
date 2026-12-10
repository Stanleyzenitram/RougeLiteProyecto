using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Hades-style 3/4 perspective follow camera with trauma shake and FOV kicks.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        public Camera Cam { get; private set; }

        private PlayerController player;
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 17.5f, -16.5f);
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.5f, 1.2f);
        private Vector3 followPosition;
        private Vector3 smoothVelocity;
        private float baseFov = 40f;
        private float currentFov = 40f;
        private float fovPunch;
        private float trauma;
        private float seed;
        private float zoomBias;
        private float targetZoomBias;

        public Vector3 MoveForward => Vector3.forward;
        public Vector3 MoveRight => Vector3.right;
        public bool ScreenShakeEnabled { get; set; } = true;

        public static CameraRig Create(Transform parent)
        {
            GameObject go = new GameObject("DemoCamera");
            go.transform.SetParent(parent, false);
            go.tag = "MainCamera";

            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.017f, 0.03f, 1f);
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 240f;
            camera.allowHDR = true;
            camera.allowMSAA = true;

            AudioListener listener = go.AddComponent<AudioListener>();
            listener.enabled = true;

            CameraRig rig = go.AddComponent<CameraRig>();
            rig.Cam = camera;
            return rig;
        }

        private void Awake()
        {
            Instance = this;
            seed = Random.Range(0f, 100f);
            if (Cam == null)
                Cam = GetComponent<Camera>();
        }

        public void Setup(PlayerController target)
        {
            player = target;
            if (player == null)
                return;

            Vector3 focus = player.transform.position + lookOffset;
            followPosition = player.transform.position + baseOffset;
            smoothVelocity = Vector3.zero;
            trauma = 0f;
            transform.position = followPosition;
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);

            if (Cam != null)
            {
                Cam.fieldOfView = baseFov;
                currentFov = baseFov;
            }
        }

        public void AddTrauma(float amount)
        {
            if (!ScreenShakeEnabled)
                return;

            trauma = Mathf.Clamp01(trauma + amount);
        }

        public void PunchFov(float amount)
        {
            fovPunch += amount;
        }

        public void SetDeathCamera(bool dead)
        {
            targetZoomBias = dead ? -4f : 0f;
        }

        private void LateUpdate()
        {
            if (player == null)
                return;

            Vector3 desired = player.transform.position + baseOffset;
            followPosition = Vector3.SmoothDamp(followPosition, desired, ref smoothVelocity, 0.1f);

            float shake = ScreenShakeEnabled ? trauma * trauma : 0f;
            float time = Time.unscaledTime * 32f;
            Vector3 shakeOffset = new Vector3(
                Mathf.PerlinNoise(time, seed) - 0.5f,
                Mathf.PerlinNoise(time, seed + 13.1f) - 0.5f,
                0f) * (shake * 0.85f);

            transform.position = followPosition + shakeOffset;
            Quaternion look = Quaternion.LookRotation(lookOffset - baseOffset, Vector3.up);
            float roll = (Mathf.PerlinNoise(time * 0.8f, seed + 31.7f) - 0.5f) * shake * 3.4f;
            transform.rotation = look * Quaternion.Euler(0f, 0f, roll);

            if (Cam != null)
            {
                float dashFov = player.IsDashing ? 3.2f : 0f;
                zoomBias = Mathf.Lerp(zoomBias, targetZoomBias, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
                float targetFov = baseFov + dashFov + fovPunch + zoomBias;
                currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
                Cam.fieldOfView = currentFov;
            }

            fovPunch = Mathf.MoveTowards(fovPunch, 0f, Time.unscaledDeltaTime * 22f);
            trauma = Mathf.MoveTowards(trauma, 0f, Time.unscaledDeltaTime * 1.9f);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
