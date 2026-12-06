using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Entry point used by the generated demo scene. Everything else is built at
    /// runtime so the scene file stays tiny and easy to regenerate.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class DemoBootstrap : MonoBehaviour
    {
        [SerializeField] private bool buildOnStart = true;

        private void Start()
        {
            if (!buildOnStart || GameManager.Instance != null)
                return;

            GameManager.Create(transform);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Application.targetFrameRate = 144;
        }
    }
}
