using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Owns the whole run: builds the demo, spawns waves, restarts and keeps the
    /// shared systems (materials, camera, audio, HUD, effects) together.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const float ArenaRadius = 15f;

        public MaterialLibrary Mat { get; private set; }
        public Transform FxRoot { get; private set; }
        public CameraRig CameraRig { get; private set; }
        public DemoAudio Audio { get; private set; }
        public HUD Hud { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyController Enemy { get; private set; }

        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public bool IsGameOver { get; private set; }

        private float spawnTimer;
        private float hitStopTimer;

        public static GameManager Create(Transform parent)
        {
            if (Instance != null)
                return Instance;

            GameObject go = new GameObject("GameManager");
            go.transform.SetParent(parent, false);
            GameManager manager = go.AddComponent<GameManager>();
            manager.Initialize();
            return manager;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Initialize()
        {
            Mat = new MaterialLibrary();
            ArenaBuilder.Build(transform, Mat);

            GameObject fx = new GameObject("FX");
            fx.transform.SetParent(transform, false);
            FxRoot = fx.transform;

            Audio = DemoAudio.Create(transform);
            CameraRig = RogueLiteDemo.CameraRig.Create(transform);
            Hud = HUD.Create(transform);
            Hud.Initialize(this);

            GameObject playerGo = new GameObject("Player");
            playerGo.transform.SetParent(transform, false);
            playerGo.transform.position = Vector3.zero;
            Player = playerGo.AddComponent<PlayerController>();
            Player.Initialize(this, CameraRig);
            CameraRig.Setup(Player);

            Wave = 0;
            Kills = 0;
            IsGameOver = false;
            spawnTimer = 1.5f;
            Hud.ShowToast("SOBREVIVE AL DESCENSO", 2.2f, UIFactory.Hex("#E7C255"));
        }

        private void Update()
        {
            InputSnapshot input = GameInput.Read();

            if (input.MutePressed && Audio != null)
            {
                bool muted = Audio.ToggleMute();
                if (Hud != null)
                    Hud.ShowToast(muted ? "SONIDO SILENCIADO" : "SONIDO ACTIVADO", 1.2f,
                        muted ? UIFactory.Hex("#9AA0AE") : UIFactory.Hex("#E7C255"));
            }

            if (input.RestartPressed)
            {
                RestartRun();
                return;
            }

            UpdateHitStop();

            if (IsGameOver)
                return;

            if (Enemy == null)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                    SpawnEnemy();
            }
        }

        private void SpawnEnemy()
        {
            Wave = Mathf.Max(1, Kills + 1);

            GameObject go = new GameObject("Enemy_" + Wave);
            go.transform.SetParent(transform, false);
            go.transform.position = PickSpawnPoint();

            Enemy = go.AddComponent<EnemyController>();
            Enemy.Initialize(this, Wave);

            if (Hud != null)
                Hud.ShowToast($"OLEADA {Wave:00}  ·  ESPECTRO ERRANTE", 1.8f, UIFactory.Hex("#FFB066"));
        }

        private Vector3 PickSpawnPoint()
        {
            Vector3 origin = Player != null ? Player.transform.position : Vector3.zero;

            for (int attempt = 0; attempt < 16; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(8f, 12.8f);
                Vector3 point = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (Vector3.Distance(point, origin) > 4.5f)
                    return point;
            }

            return new Vector3(0f, 0f, -10f);
        }

        public void OnEnemyKilled(EnemyController enemy)
        {
            if (enemy == null || enemy != Enemy)
                return;

            Enemy = null;
            Kills++;

            if (Player != null && !Player.IsDead && Kills % 3 == 0)
                Player.Heal(10f);

            spawnTimer = 1.4f;
        }

        public void OnPlayerDeath()
        {
            if (IsGameOver)
                return;

            IsGameOver = true;
            if (CameraRig != null)
                CameraRig.SetDeathCamera(true);
            if (Hud != null)
                Hud.ShowDeath(Wave, Kills);
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            hitStopTimer = 0f;
            IsGameOver = false;

            if (Enemy != null)
            {
                Destroy(Enemy.gameObject);
                Enemy = null;
            }

            if (FxRoot != null)
            {
                for (int i = FxRoot.childCount - 1; i >= 0; i--)
                    Destroy(FxRoot.GetChild(i).gameObject);
            }

            Kills = 0;
            Wave = 0;
            spawnTimer = 1.3f;

            if (Player != null)
                Player.ResetForRun(Vector3.zero);

            if (CameraRig != null)
            {
                CameraRig.SetDeathCamera(false);
                CameraRig.Setup(Player);
            }

            if (Hud != null)
            {
                Hud.ResetRun(false);
                Hud.ShowToast("DESCIENDE DE NUEVO", 1.7f, UIFactory.Hex("#E7C255"));
            }

            if (Audio != null)
                Audio.Play(Sfx.Wave, 0.55f);
        }

        public void HitStop(float duration, float scale)
        {
            if (duration <= 0f)
                return;

            hitStopTimer = Mathf.Max(hitStopTimer, duration);
            Time.timeScale = Mathf.Clamp(scale, 0.02f, 1f);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }

        private void UpdateHitStop()
        {
            if (hitStopTimer <= 0f)
                return;

            hitStopTimer -= Time.unscaledDeltaTime;
            if (hitStopTimer <= 0f)
            {
                hitStopTimer = 0f;
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
            DemoAssets.DisposeAll();
            Geo.ReleaseGeneratedMeshes();
            UIFactory.ResetCache();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            if (Instance == this)
                Instance = null;
        }
    }
}
