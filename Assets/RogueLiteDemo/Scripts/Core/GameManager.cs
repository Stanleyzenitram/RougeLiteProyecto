using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    public enum RunPhase
    {
        Menu,
        SafeRoom,
        Playing,
        Boss,
        Clear,
        Upgrade,
        Paused,
        Dead,
        Victory
    }

    /// <summary>
    /// Owns the whole roguelite loop: main menu, safe room, shuffled zones,
    /// modular combat rooms with sealed exits, temporary upgrade rewards, the
    /// professor boss of each zone and the final graduation screen.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const float ArenaRadius = 32f;
        public const int RoomsPerZone = 3;

        public MaterialLibrary Mat { get; private set; }
        public ArenaTheme Theme { get; private set; }
        public Transform ArenaRoot { get; private set; }
        public Transform FxRoot { get; private set; }
        public CameraRig CameraRig { get; private set; }
        public DemoAudio Audio { get; private set; }
        public HUD Hud { get; private set; }
        public MenuUI Menu { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyController Enemy { get; private set; }
        public BossController Boss { get; private set; }

        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public int RunNumber { get; private set; }
        public int RunSeed { get; private set; }
        public int ZoneIndex { get; private set; }
        public int ZoneQuota { get; private set; }
        public int ZoneKills { get; private set; }
        public int RoomIndex { get; private set; }
        public int RoomKills { get; private set; }
        public int RoomQuota { get; private set; }
        public int RoomsCleared { get; private set; }
        public int BossesDefeated { get; private set; }
        public int CoinsEarned { get; private set; }
        public float RunTime => DifficultyManager.RunTime;
        public RunPhase Phase { get; private set; }

        public List<ZoneDefinition> ZoneOrder { get; private set; } = new List<ZoneDefinition>();
        public int ZoneCount => ZoneOrder.Count;
        public ZoneDefinition CurrentZone => ZoneOrder.Count == 0
            ? null
            : ZoneOrder[Mathf.Clamp(ZoneIndex, 0, ZoneOrder.Count - 1)];

        public bool IsGameOver => Phase == RunPhase.Dead || Phase == RunPhase.Victory;
        public bool IsShopOpen => IsGameOver;
        public bool IsMenuPhase => Phase == RunPhase.Menu || Phase == RunPhase.SafeRoom ||
                                   Phase == RunPhase.Upgrade || Phase == RunPhase.Paused;
        public bool IsCombatPhase => Phase == RunPhase.Playing || Phase == RunPhase.Boss;

        public Vector3 RoomCenter => roomCenter;
        public float RoomRadius => roomRadius;
        public int ObstacleCount => staticObstacles.Count + zoneObstacles.Count;

        public Health ActiveEnemyHealth
        {
            get
            {
                if (Boss != null && Boss.Health != null && !Boss.Health.IsDead)
                    return Boss.Health;

                EnemyController nearest = NearestEnemy();
                return nearest != null && nearest.Health != null && !nearest.Health.IsDead
                    ? nearest.Health
                    : null;
            }
        }

        public Transform ActiveTarget
        {
            get
            {
                if (Boss != null && Boss.Health != null && !Boss.Health.IsDead)
                    return Boss.transform;

                EnemyController nearest = NearestEnemy();
                return nearest != null ? nearest.transform : null;
            }
        }

        public bool ActiveEnemyIsBoss => Boss != null && Boss.Health != null && !Boss.Health.IsDead;

        public string ActiveEnemyName
        {
            get
            {
                if (ActiveEnemyIsBoss)
                    return Boss.DisplayName;

                EnemyController nearest = NearestEnemy();
                if (nearest == null || nearest.Definition == null)
                    return "ESPECTRO ERRANTE";

                return nearest.IsElite
                    ? nearest.Definition.displayName + "  ·  ÉLITE"
                    : nearest.Definition.displayName;
            }
        }

        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<TemporaryUpgrade> upgradeOffers = new List<TemporaryUpgrade>();

        private Vector3 roomCenter;
        private const float CombatRoomRadius = 14.5f;
        private const float BossRoomRadius = 18.5f;
        private float roomRadius = CombatRoomRadius;
        private float spawnTimer;
        private float hitStopTimer;
        private bool roomCombatActive;
        private bool runRecorded;
        private Action afterUpgrade;
        private RunPhase pausedPhase;
        private bool settingsFromPause;
        private bool settingsFromSafeRoom;

        private GameObject roomMarkerRoot;
        private Material roomMarkerMaterial;
        private Material roomGateMaterial;
        private readonly List<GameObject> roomGates = new List<GameObject>();

        private struct Obstacle
        {
            public Vector3 Center;
            public float Radius;
        }

        // Static furniture survives zone rebuilds; zone props are replaced with
        // every ZoneProps.Rebuild call.
        private readonly List<Obstacle> staticObstacles = new List<Obstacle>();
        private readonly List<Obstacle> zoneObstacles = new List<Obstacle>();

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
            Theme = ArenaBuilder.Build(transform, Mat);
            ArenaRoot = Theme.transform;

            GameObject fx = new GameObject("FX");
            fx.transform.SetParent(transform, false);
            FxRoot = fx.transform;

            Audio = DemoAudio.Create(transform);
            Audio.SetMuted(SaveManager.Data.masterMuted);

            CameraRig = RogueLiteDemo.CameraRig.Create(transform);
            CameraRig.ScreenShakeEnabled = SaveManager.Data.screenShake;

            Hud = HUD.Create(transform);
            Hud.Initialize(this);

            Menu = MenuUI.Create(transform);
            Menu.Initialize(this);

            GameObject playerGo = new GameObject("Player");
            playerGo.transform.SetParent(transform, false);
            playerGo.transform.position = Vector3.zero;
            Player = playerGo.AddComponent<PlayerController>();
            Player.Initialize(this, CameraRig);
            CameraRig.Setup(Player);

            EnterMainMenu();
        }

        private void Update()
        {
            InputSnapshot input = GameInput.Read();

            if (input.MutePressed)
                ToggleMute();

            UpdateHitStop();

            if (Menu.IsSettingsOpen)
            {
                HandleSettingsInput(input);
                return;
            }

            if (Menu.IsCreditsOpen)
            {
                if (input.BackPressed || input.ConfirmPressed || input.Upgrade1Pressed)
                    Menu.ShowMainMenu(MetaProgress.HasProgress);
                return;
            }

            if (Menu.IsProfessorsOpen)
            {
                if (input.BackPressed || input.ConfirmPressed || input.Upgrade1Pressed ||
                    input.InfoPressed)
                {
                    Menu.ShowSafeRoom();
                    Phase = RunPhase.SafeRoom;
                }
                return;
            }

            switch (Phase)
            {
                case RunPhase.Menu:
                    HandleMainMenuInput(input);
                    return;
                case RunPhase.SafeRoom:
                    HandleSafeRoomInput(input);
                    return;
                case RunPhase.Paused:
                    HandlePauseInput(input);
                    return;
                case RunPhase.Upgrade:
                    HandleUpgradeInput(input);
                    return;
                case RunPhase.Dead:
                case RunPhase.Victory:
                    HandleRunEndInput(input);
                    return;
            }

            DifficultyManager.Tick(Time.deltaTime);

            if (input.PausePressed && IsCombatPhase)
            {
                TogglePause();
                return;
            }

            if (Phase != RunPhase.Playing)
                return;

            if (enemies.Count == 0 && Boss == null && roomCombatActive)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    if (RoomKills >= RoomQuota)
                        CompleteRoom();
                    else
                        SpawnEnemy();
                }
            }
        }

        // ------------------------------------------------------------- menu flow

        private void HandleMainMenuInput(InputSnapshot input)
        {
            if (input.Upgrade1Pressed || input.ConfirmPressed)
            {
                EnterSafeRoom();
                return;
            }

            if (input.Upgrade2Pressed)
            {
                if (MetaProgress.HasProgress)
                    EnterSafeRoom();
                else
                    Hud.ShowToast("TODAVÍA NO HAY PROGRESO GUARDADO", 1.4f, UIFactory.Hex("#E0485C"));
                return;
            }

            if (input.Upgrade3Pressed)
            {
                OpenSettings();
                return;
            }

            if (input.Upgrade4Pressed)
            {
                Menu.ShowCredits();
                return;
            }

            if (input.Upgrade5Pressed)
                QuitGame();
        }

        private void HandleSafeRoomInput(InputSnapshot input)
        {
            if (input.ConfirmPressed)
            {
                StartRunFromSafeRoom();
                return;
            }

            if (input.BackPressed || input.PausePressed)
            {
                EnterMainMenu();
                return;
            }

            if (input.InfoPressed)
            {
                Menu.ShowProfessors();
                return;
            }

            if (input.SettingsShortcutPressed)
            {
                OpenSettings();
                return;
            }

            UpgradeType? requested = RequestedUpgrade(input);
            if (requested.HasValue)
            {
                TryBuy(requested.Value);
            }
        }

        private void HandlePauseInput(InputSnapshot input)
        {
            if (input.Upgrade1Pressed || input.PausePressed || input.BackPressed)
            {
                ResumeRun();
                return;
            }

            if (input.Upgrade2Pressed)
            {
                OpenSettings();
                return;
            }

            if (input.Upgrade3Pressed)
            {
                EnterSafeRoom();
                return;
            }

            if (input.Upgrade4Pressed)
                EnterMainMenu();
        }

        internal void OpenSettings()
        {
            settingsFromSafeRoom = Phase == RunPhase.SafeRoom;
            settingsFromPause = Phase == RunPhase.Paused;
            Menu.ShowSettings();
        }

        private void HandleSettingsInput(InputSnapshot input)
        {
            if (input.Upgrade1Pressed)
            {
                ToggleMute();
                return;
            }

            if (input.Upgrade2Pressed)
            {
                ToggleScreenShake();
                return;
            }

            if (input.BackPressed || input.ConfirmPressed || input.PausePressed ||
                input.Upgrade3Pressed)
                CloseSettings();
        }

        internal void CloseSettings()
        {
            if (settingsFromSafeRoom)
                Menu.ShowSafeRoom();
            else if (settingsFromPause)
                Menu.ShowPause();
            else
                Menu.ShowMainMenu(MetaProgress.HasProgress);
            settingsFromSafeRoom = false;
            settingsFromPause = false;
        }

        private void HandleUpgradeInput(InputSnapshot input)
        {
            if (input.Upgrade1Pressed || input.ConfirmPressed)
                ChooseUpgrade(0);
            else if (input.Upgrade2Pressed)
                ChooseUpgrade(1);
            else if (input.Upgrade3Pressed)
                ChooseUpgrade(2);
        }

        private void HandleRunEndInput(InputSnapshot input)
        {
            UpgradeType? requested = RequestedUpgrade(input);
            if (requested.HasValue)
            {
                TryBuy(requested.Value);
                Hud.RefreshShop();
                return;
            }

            if (input.ConfirmPressed || input.RestartPressed || input.BackPressed)
                EnterSafeRoom();
        }

        private static UpgradeType? RequestedUpgrade(InputSnapshot input)
        {
            if (input.Upgrade1Pressed) return UpgradeType.Health;
            if (input.Upgrade2Pressed) return UpgradeType.Damage;
            if (input.Upgrade3Pressed) return UpgradeType.Defense;
            if (input.Upgrade4Pressed) return UpgradeType.Speed;
            if (input.Upgrade5Pressed) return UpgradeType.Dash;
            if (input.Upgrade6Pressed) return UpgradeType.Crit;
            if (input.Upgrade7Pressed) return UpgradeType.Special;
            return null;
        }

        public void EnterMainMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            hitStopTimer = 0f;

            ClearEnemies();
            ClearEffects();
            ClearRoomMarkers();

            RunModifiers.Reset();
            runRecorded = false;

            if (Player != null)
                Player.ResetForRun(Vector3.zero);

            Phase = RunPhase.Menu;
            pausedPhase = RunPhase.Playing;
            settingsFromPause = false;
            settingsFromSafeRoom = false;

            if (CameraRig != null)
            {
                CameraRig.SetDeathCamera(false);
                CameraRig.Setup(Player);
            }

            if (Hud != null)
                Hud.ResetRun(false);

            Menu.ShowMainMenu(MetaProgress.HasProgress);
        }

        public void EnterSafeRoom()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            hitStopTimer = 0f;

            ClearEnemies();
            ClearEffects();
            ClearRoomMarkers();

            RunModifiers.Reset();

            if (Player != null)
                Player.ResetForRun(Vector3.zero);

            Phase = RunPhase.SafeRoom;
            pausedPhase = RunPhase.Playing;
            settingsFromPause = false;
            settingsFromSafeRoom = false;

            if (CameraRig != null)
            {
                CameraRig.SetDeathCamera(false);
                CameraRig.Setup(Player);
            }

            if (Hud != null)
                Hud.ResetRun(false);

            Menu.ShowSafeRoom();
        }

        public void StartRunFromSafeRoom()
        {
            int seed = unchecked((int)System.DateTime.UtcNow.Ticks & 0x7FFFFFFF);
            if (seed == 0)
                seed = 1;

            StartRunFromSafeRoom(seed);
        }

        /// <summary>
        /// Starts a run with an explicit seed. The same seed reproduces the zone
        /// order, the procedural props and the enemy spawn rolls, which makes
        /// testing and bug reports repeatable.
        /// </summary>
        public void StartRunFromSafeRoom(int seed)
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            hitStopTimer = 0f;

            ClearEnemies();
            ClearEffects();
            ClearRoomMarkers();

            RunModifiers.Reset();
            MetaProgress.RecordRunStart();

            if (Player != null)
                Player.ResetForRun(Vector3.zero);

            RunNumber++;
            RunSeed = seed;
            UnityEngine.Random.InitState(seed);
            ZoneOrder = ZoneDefinition.CreateRunOrder(seed);
            Kills = 0;
            Wave = 0;
            BossesDefeated = 0;
            CoinsEarned = 0;
            RoomsCleared = 0;
            runRecorded = false;

            Debug.Log($"[RogueLiteDemo] Run {RunNumber} · semilla {RunSeed} · " +
                      string.Join(" > ", ZoneOrder.ConvertAll(zone => zone.ShortName)));

            DifficultyManager.ResetRun();

            Phase = RunPhase.Playing;

            if (Menu != null)
                Menu.HideAll();

            if (CameraRig != null)
            {
                CameraRig.SetDeathCamera(false);
                CameraRig.Setup(Player);
            }

            if (Hud != null)
            {
                Hud.ResetRun(true);
                Hud.ShowToast("SOBREVIVIENDO A LA CARRERA", 2.2f, UIFactory.Hex("#E7C255"));
            }

            BuildZone(0, true);

            if (Audio != null)
                Audio.Play(Sfx.Wave, 0.6f);
        }

        public void RestartRun()
        {
            StartRunFromSafeRoom();
        }

        public void TogglePause()
        {
            if (!IsCombatPhase)
                return;

            pausedPhase = Phase;
            Phase = RunPhase.Paused;
            Time.timeScale = 0f;
            Menu.ShowPause();
        }

        internal void ResumeRun()
        {
            if (Phase != RunPhase.Paused)
                return;

            Phase = pausedPhase;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Menu.HideAll();
        }

        internal void ToggleMute()
        {
            bool muted = Audio.ToggleMute();
            Menu.RefreshSettings();
            MetaProgress.RecordSettings(muted, SaveManager.Data.masterVolume, SaveManager.Data.screenShake);
            Hud.ShowToast(muted ? "SONIDO SILENCIADO" : "SONIDO ACTIVADO", 1.2f,
                muted ? UIFactory.Hex("#9AA0AE") : UIFactory.Hex("#E7C255"));
        }

        internal void ToggleScreenShake()
        {
            SaveData data = SaveManager.Data;
            data.screenShake = !data.screenShake;
            SaveManager.Save();
            CameraRig.ScreenShakeEnabled = data.screenShake;
            Menu.RefreshSettings();
            MetaProgress.RecordSettings(data.masterMuted, data.masterVolume, data.screenShake);
        }

        internal void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------- run / zones

        private void BuildZone(int index, bool newRun)
        {
            ZoneIndex = Mathf.Clamp(index, 0, Mathf.Max(0, ZoneOrder.Count - 1));
            ZoneQuota = RoomsPerZone * RoomQuotaForZone(ZoneIndex);
            ZoneKills = 0;
            Phase = RunPhase.Playing;

            ClearEffects();
            ClearEnemies();
            ClearRoomMarkers();

            ZoneDefinition zone = CurrentZone;
            if (Theme != null && zone != null)
            {
                Theme.Apply(zone);
                if (Theme.Props != null)
                    Theme.Props.Rebuild(Mat, zone, unchecked(RunSeed * 31 + ZoneIndex * 7));
            }

            if (!newRun && Player != null)
                Player.HealPercent(0.32f);

            if (CameraRig != null)
                CameraRig.SetDeathCamera(false);

            if (Hud != null && zone != null)
                Hud.ShowZoneBanner(zone, ZoneIndex, ZoneCount);

            BeginRoom(0);
        }

        private int RoomQuotaForZone(int zoneIndex)
        {
            return 2 + Mathf.Clamp(zoneIndex, 0, 4) / 2;
        }

        private void BeginRoom(int index)
        {
            ClearEnemies();
            ClearRoomMarkers();

            RoomIndex = Mathf.Clamp(index, 0, RoomsPerZone - 1);
            RoomKills = 0;
            RoomQuota = RoomQuotaForZone(ZoneIndex);
            ZoneKills = RoomIndex * RoomQuota;

            roomCenter = RoomCenterFor(RoomIndex);
            roomRadius = CombatRoomRadius;
            roomCombatActive = true;
            spawnTimer = 1.25f;
            Phase = RunPhase.Playing;

            DifficultyManager.SetContext(ZoneIndex, RoomIndex, RoomsPerZone);
            BuildRoomMarkers(false);
            SetRoomOpen(false);

            if (Player != null)
                Player.Teleport(roomCenter + new Vector3(0f, 0f, -2.5f));

            if (CameraRig != null)
                CameraRig.Setup(Player);

            ZoneDefinition zone = CurrentZone;
            if (Hud != null)
            {
                Hud.ShowToast($"SALA {RoomIndex + 1}/{RoomsPerZone}  ·  {zone?.ShortName}", 1.6f,
                    zone != null ? zone.Accent : UIFactory.Hex("#E7C255"));
            }

            if (zone != null)
                GameFx.Ring(roomCenter, 0.4f, roomRadius, zone.Accent, 0.7f, 0.2f);

            if (Audio != null)
                Audio.Play(Sfx.Wave, 0.4f);
        }

        private static Vector3 RoomCenterFor(int roomIndex)
        {
            switch (roomIndex)
            {
                case 1:
                    return new Vector3(-16f, 0f, 11f);
                case 2:
                    return new Vector3(16f, 0f, -11f);
                default:
                    return Vector3.zero;
            }
        }

        private void CompleteRoom()
        {
            if (Phase != RunPhase.Playing || !roomCombatActive)
                return;

            roomCombatActive = false;
            RoomsCleared++;
            Phase = RunPhase.Clear;
            SetRoomOpen(true);

            if (Hud != null)
            {
                Hud.ShowToast($"SALA {RoomIndex + 1}/{RoomsPerZone} DESPEJADA", 1.5f,
                    UIFactory.Hex("#7DFFB2"));
            }

            if (Audio != null)
                Audio.Play(Sfx.Heal, 0.5f);

            if (RoomIndex < RoomsPerZone - 1)
                StartCoroutine(RoomTransitionRoutine());
            else
                StartCoroutine(BossIntroRoutine());
        }

        private IEnumerator RoomTransitionRoutine()
        {
            yield return new WaitForSeconds(1.0f);

            if (Phase == RunPhase.Dead || Phase == RunPhase.Victory)
                yield break;

            ShowUpgradeChoice(() =>
            {
                if (Phase == RunPhase.Dead || Phase == RunPhase.Victory)
                    return;

                if (Player != null)
                    Player.HealPercent(0.12f);

                BeginRoom(RoomIndex + 1);
            });
        }

        private IEnumerator BossIntroRoutine()
        {
            yield return new WaitForSeconds(1.2f);

            if (Phase == RunPhase.Dead || Phase == RunPhase.Victory)
                yield break;

            SpawnBoss();
        }

        private IEnumerator ZoneClearRoutine()
        {
            Phase = RunPhase.Clear;

            if (Hud != null)
            {
                Hud.ShowToast($"ZONA COMPLETADA  ·  {CurrentZone?.ShortName}", 2.2f,
                    UIFactory.Hex("#E7C255"));
            }

            yield return new WaitForSeconds(1.8f);

            if (Phase == RunPhase.Dead)
                yield break;

            BuildZone(ZoneIndex + 1, false);

            if (Audio != null)
                Audio.Play(Sfx.Heal, 0.7f);
        }

        private IEnumerator VictoryRoutine()
        {
            Phase = RunPhase.Clear;

            if (Hud != null)
                Hud.ShowToast("CARRERA COMPLETADA", 2.6f, UIFactory.Hex("#FFD45C"));

            if (CameraRig != null)
            {
                CameraRig.AddTrauma(0.6f);
                CameraRig.PunchFov(4f);
            }

            if (Audio != null)
                Audio.Play(Sfx.Power, 1f);

            GameFx.Ring(Vector3.zero, 0.5f, 16f, UIFactory.Hex("#FFD45C"), 1.4f, 0.3f);
            GameFx.CameraFlash(0.5f, UIFactory.Hex("#FFD877"));

            yield return new WaitForSeconds(2.1f);

            if (Phase == RunPhase.Dead)
                yield break;

            Phase = RunPhase.Victory;
            RecordRunEnd(true);

            if (CameraRig != null)
                CameraRig.SetDeathCamera(true);

            if (Hud != null)
                Hud.ShowRunEnd(true);
        }

        public void OnPlayerDeath()
        {
            if (IsGameOver)
                return;

            Phase = RunPhase.Dead;
            SetRoomOpen(true);
            RecordRunEnd(false);

            if (CameraRig != null)
                CameraRig.SetDeathCamera(true);

            if (Hud != null)
                Hud.ShowRunEnd(false);
        }

        private void RecordRunEnd(bool victory)
        {
            if (runRecorded)
                return;

            runRecorded = true;
            MetaProgress.RecordRunEnd(victory, RunTime, ZoneIndex + 1, Kills,
                BossesDefeated, CoinsEarned);
        }

        // ------------------------------------------------------------- spawning

        private void SpawnEnemy()
        {
            if (Phase != RunPhase.Playing || !roomCombatActive)
                return;

            Wave = Kills + 1;

            GameObject go = new GameObject("Enemy_" + Wave);
            go.transform.SetParent(transform, false);
            go.transform.position = PickSpawnPoint();

            EnemyController enemy = go.AddComponent<EnemyController>();
            EnemyDefinition definition = EnemyDefinition.Pick(ZoneIndex);
            bool elite = UnityEngine.Random.value < DifficultyManager.EliteChance;
            enemy.Initialize(this, definition, Wave, ZoneIndex, ZoneKills, elite);

            enemies.Add(enemy);
            RefreshPrimaryEnemy();
            spawnTimer = 0.9f;
        }

        private void SpawnBoss()
        {
            if (Boss != null || CurrentZone == null || Phase == RunPhase.Dead ||
                Phase == RunPhase.Victory)
                return;

            ClearEnemies();

            Phase = RunPhase.Boss;
            roomCenter = Vector3.zero;
            roomRadius = BossRoomRadius;
            roomCombatActive = false;
            BuildRoomMarkers(true);
            SetRoomOpen(false);

            if (Player != null)
                Player.Teleport(new Vector3(0f, 0f, -7f));

            GameObject go = new GameObject("Boss_" + CurrentZone.ShortName);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0f, 7.5f);

            Boss = go.AddComponent<BossController>();
            Boss.Initialize(this, CurrentZone, ZoneIndex, RunNumber);

            if (Hud != null)
                Hud.ShowBossBanner(CurrentZone);

            if (CameraRig != null)
            {
                CameraRig.AddTrauma(0.35f);
                CameraRig.PunchFov(3f);
            }

            if (Audio != null)
                Audio.Play(Sfx.Wave, 1f);
        }

        // SpawnBoss clears the room first; during this encounter every tracked enemy is a summon.
        public bool CanSummonMinions => Boss != null &&
            (!Boss.Zone.WaitForPreviousSummons || enemies.Count == 0);

        public void SpawnBossMinions(int count)
        {
            if (count <= 0 || !CanSummonMinions)
                return;

            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Minion_" + (Wave + 1));
                go.transform.SetParent(transform, false);

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float distance = UnityEngine.Random.Range(3.2f, 5.6f);
                Vector3 point = Boss.transform.position +
                                new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                go.transform.position = ClampCombat(point, 1.2f);

                EnemyController enemy = go.AddComponent<EnemyController>();
                EnemyDefinition definition = EnemyDefinition.Pick(ZoneIndex);
                enemy.Initialize(this, definition, Wave + 1, ZoneIndex, ZoneKills, false);
                enemies.Add(enemy);
            }

            RefreshPrimaryEnemy();
        }

        private Vector3 PickSpawnPoint()
        {
            Vector3 origin = Player != null ? Player.transform.position : roomCenter;

            for (int attempt = 0; attempt < 28; attempt++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float distance = UnityEngine.Random.Range(roomRadius * 0.35f, roomRadius * 0.82f);
                Vector3 point = roomCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                if (Vector3.Distance(point, origin) > 5.5f)
                    return ClampCombat(point, 0.8f);
            }

            return ClampCombat(roomCenter + Vector3.forward * (roomRadius * 0.6f), 1.5f);
        }

        // ------------------------------------------------------------- rewards

        public void OnEnemyKilled(EnemyController enemy)
        {
            if (enemy == null)
                return;

            bool tracked = enemies.Remove(enemy);
            if (!tracked)
                return;

            Vector3 position = enemy.transform.position;
            RefreshPrimaryEnemy();

            Kills++;
            ZoneKills++;
            RoomKills++;

            int coins = Mathf.Max(1, Mathf.RoundToInt(enemy.CoinReward * PlayerStats.CoinMultiplier));
            CoinPickup.Spawn(this, position + Vector3.up * 0.9f, coins, Mat.Gold);

            if (Player != null && !Player.IsDead)
                Player.Heal(1.5f + ZoneIndex * 0.5f);

            if (Phase == RunPhase.Playing && roomCombatActive && Boss == null &&
                RoomKills >= RoomQuota && enemies.Count == 0)
            {
                CompleteRoom();
            }
            else
            {
                spawnTimer = Mathf.Min(spawnTimer, 0.65f);
            }
        }

        public void OnBossKilled(BossController boss)
        {
            if (boss == null || boss != Boss)
                return;

            Vector3 position = boss.transform.position;
            Boss = null;
            Kills++;
            BossesDefeated++;

            ClearEnemies();
            AwardCoins(20 + ZoneIndex * 8, position + Vector3.up * 2.8f);
            MetaProgress.RecordBossDefeated();
            SetRoomOpen(true);

            if (ZoneIndex >= ZoneOrder.Count - 1)
            {
                StartCoroutine(VictoryRoutine());
                return;
            }

            ShowUpgradeChoice(() => StartCoroutine(ZoneClearRoutine()));
        }

        private void AwardCoins(int amount, Vector3 worldPosition)
        {
            CollectCoin(amount, worldPosition);
        }

        /// <summary>
        /// Adds coins exactly once. Enemy coins travel to the player through
        /// CoinPickup and call this on arrival; boss rewards call it directly.
        /// </summary>
        public void CollectCoin(int amount, Vector3 worldPosition)
        {
            if (amount <= 0)
                return;

            MetaProgress.AddCoins(amount);
            CoinsEarned += amount;

            if (Hud != null)
                Hud.ShowCoinGain(worldPosition, amount);

            if (Audio != null)
                Audio.Play(Sfx.Coin, 0.45f, 0.12f);
        }

        // ------------------------------------------------------------- upgrades

        private void ShowUpgradeChoice(Action after)
        {
            upgradeOffers.Clear();
            upgradeOffers.AddRange(RunModifiers.RollOffers(3));
            afterUpgrade = after;

            if (upgradeOffers.Count == 0)
            {
                Phase = RunPhase.Playing;
                afterUpgrade = null;
                after?.Invoke();
                return;
            }

            Phase = RunPhase.Upgrade;
            Menu.ShowUpgradeChoice(upgradeOffers);

            if (Audio != null)
                Audio.Play(Sfx.Heal, 0.6f);
        }

        public void ChooseUpgrade(int index)
        {
            if (Phase != RunPhase.Upgrade || index < 0 || index >= upgradeOffers.Count)
                return;

            TemporaryUpgrade upgrade = upgradeOffers[index];
            bool wasMaxHealth = upgrade.Type == TempUpgradeType.MaxHealth;

            RunModifiers.Apply(upgrade);
            upgradeOffers.Clear();

            // A new max-health roll also heals the player a little.
            if (wasMaxHealth && Player != null && !Player.IsDead)
                Player.HealPercent(0.2f);

            if (Hud != null)
                Hud.ShowToast($"{upgrade.Name} ADQUIRIDA", 1.8f, upgrade.Color);

            if (Audio != null)
                Audio.Play(Sfx.Heal, 0.8f);

            Menu.HideAll();
            Phase = RunPhase.Playing;

            Action followUp = afterUpgrade;
            afterUpgrade = null;
            followUp?.Invoke();
        }

        internal void TryBuy(UpgradeType type)
        {
            if (MetaProgress.IsMaxed(type))
            {
                if (Hud != null)
                    Hud.ShowToast("MEJORA AL MÁXIMO", 1.1f, UIFactory.Hex("#9AA0AE"));
                return;
            }

            if (!MetaProgress.CanBuy(type))
            {
                if (Hud != null)
                    Hud.ShowToast("MONEDAS INSUFICIENTES", 1.1f, UIFactory.Hex("#E0485C"));
                if (Audio != null)
                    Audio.Play(Sfx.Hurt, 0.35f);
                return;
            }

            if (!MetaProgress.Buy(type))
                return;
            if (Phase == RunPhase.SafeRoom)
                Menu.RefreshSafeRoom();

            if (Hud != null)
            {
                Hud.RefreshShop();
                Hud.ShowToast("MEJORA PERMANENTE COMPRADA", 1.3f, UIFactory.Hex("#7DFFB2"));
            }

            if (Audio != null)
                Audio.Play(Sfx.Heal, 0.7f);
        }

        // ------------------------------------------------------------- combat API

        public void DamageActiveEnemy(float damage, Vector3 hitPoint, Vector3 knock,
            float knockForce, float stun, bool heavy)
        {
            if (Boss != null && Boss.Health != null && !Boss.Health.IsDead)
            {
                Boss.TakeDamage(damage, hitPoint, knock, knockForce, stun, heavy);
                return;
            }

            EnemyController target = NearestEnemy();
            if (target != null && target.Health != null && !target.Health.IsDead)
                target.TakeDamage(damage, hitPoint, knock, knockForce, stun, heavy);
        }

        public bool StrikeSwordArc(Vector3 center, Vector3 forward, float radius, float halfAngle,
            float damage, bool heavy)
        {
            bool hit = false;
            void Strike(Health health, EnemyController enemy, BossController boss)
            {
                if (health == null || health.IsDead) return;
                Vector3 offset = health.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > radius * radius ||
                    (offset.sqrMagnitude > 1.44f && Vector3.Angle(forward, offset) > halfAngle)) return;
                Vector3 point = health.transform.position + Vector3.up * (boss != null ? 1.9f : 1.15f);
                Vector3 knock = offset.sqrMagnitude > 0.001f ? offset.normalized : forward;
                float force = heavy ? 9f : 5.5f;
                float stun = heavy ? 0.42f : 0.16f;
                if (boss != null) boss.TakeDamage(damage, point, knock, force, stun, heavy);
                else enemy.TakeDamage(damage, point, knock, force, stun, heavy);
                GameFx.HitSpark(point, UIFactory.Hex(heavy ? "#FFD45C" : "#A9F1FF"), heavy);
                Hud.ShowDamage(point, damage, heavy);
                hit = true;
            }
            foreach (var enemy in enemies.ToArray())
                if (enemy != null) Strike(enemy.Health, enemy, null);
            if (Boss != null) Strike(Boss.Health, null, Boss);
            return hit;
        }

        public void DamageArea(Vector3 center, float radius, float damage, float knockForce,
            float stun, bool heavy, bool critical)
        {
            bool hitAny = false;

            if (Boss != null && Boss.Health != null && !Boss.Health.IsDead)
            {
                float distance = Vector3.Distance(center, Boss.transform.position);
                if (distance <= radius)
                {
                    Vector3 knock = (Boss.transform.position - center).normalized;
                    Boss.TakeDamage(damage, Boss.transform.position + Vector3.up * 1.9f,
                        knock, knockForce, stun, heavy);
                    Hud.ShowDamage(Boss.transform.position + Vector3.up * 2.1f, damage, true);
                    hitAny = true;
                }
            }

            EnemyController[] snapshot = enemies.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                EnemyController enemy = snapshot[i];
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                    continue;

                float distance = Vector3.Distance(center, enemy.transform.position);
                if (distance > radius)
                    continue;

                Vector3 knock = (enemy.transform.position - center).normalized;
                if (knock.sqrMagnitude < 0.01f)
                    knock = Vector3.forward;

                enemy.TakeDamage(damage, enemy.transform.position + Vector3.up * 1.15f,
                    knock, knockForce, stun, heavy);
                Hud.ShowDamage(enemy.transform.position + Vector3.up * 1.4f, damage, heavy);
                hitAny = true;
            }

            if (hitAny && CameraRig != null)
                CameraRig.AddTrauma(0.2f);
        }

        // ------------------------------------------------------------- helpers

        private EnemyController NearestEnemy()
        {
            EnemyController nearest = null;
            float best = float.MaxValue;
            Vector3 origin = Player != null ? Player.transform.position : Vector3.zero;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                    continue;

                float distance = (enemy.transform.position - origin).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        private void RefreshPrimaryEnemy()
        {
            Enemy = NearestEnemy();
        }

        public Vector3 ClampPlayerPosition(Vector3 position)
        {
            return ClampCombat(position, 0.55f);
        }

        public Vector3 ClampEnemyPosition(Vector3 position, float margin = 0.35f)
        {
            return ClampCombat(position, margin);
        }

        public void ClearZoneObstacles()
        {
            zoneObstacles.Clear();
        }

        public void RegisterObstacle(Vector3 center, float radius, bool persistent = false)
        {
            if (radius <= 0.01f)
                return;

            Obstacle obstacle = new Obstacle
            {
                Center = new Vector3(center.x, 0f, center.z),
                Radius = radius
            };
            (persistent ? staticObstacles : zoneObstacles).Add(obstacle);
        }

        private Vector3 ClampCombat(Vector3 position, float margin)
        {
            bool inRoom = (Phase == RunPhase.Playing || Phase == RunPhase.Boss ||
                           Phase == RunPhase.Clear || Phase == RunPhase.Upgrade) && roomRadius > 0.5f;
            Vector3 center = inRoom ? roomCenter : Vector3.zero;
            float radius = Mathf.Max(1f, (inRoom ? roomRadius : ArenaRadius) - margin);

            for (int pass = 0; pass < 2; pass++)
            {
                position = ClampCircle(position, center, radius);
                position = ResolveObstacles(position, 0.42f);
            }

            return ClampCircle(position, center, radius);
        }

        private Vector3 ResolveObstacles(Vector3 position, float bodyRadius)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = PushOut(staticObstacles, ref position, bodyRadius);
                moved |= PushOut(zoneObstacles, ref position, bodyRadius);
                if (!moved)
                    break;
            }

            return position;
        }

        private static bool PushOut(List<Obstacle> obstacles, ref Vector3 position, float bodyRadius)
        {
            bool moved = false;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle obstacle = obstacles[i];
                float dx = position.x - obstacle.Center.x;
                float dz = position.z - obstacle.Center.z;
                float minimum = obstacle.Radius + bodyRadius;
                float sqr = dx * dx + dz * dz;
                if (sqr >= minimum * minimum)
                    continue;

                float distance = Mathf.Sqrt(sqr);
                if (distance < 0.001f)
                {
                    dx = 1f;
                    dz = 0f;
                    distance = 1f;
                }

                position.x = obstacle.Center.x + dx / distance * minimum;
                position.z = obstacle.Center.z + dz / distance * minimum;
                moved = true;
            }

            return moved;
        }

        private static Vector3 ClampCircle(Vector3 position, Vector3 center, float radius)
        {
            Vector2 delta = new Vector2(position.x - center.x, position.z - center.z);
            if (delta.sqrMagnitude > radius * radius)
                delta = delta.normalized * radius;
            return new Vector3(center.x + delta.x, 0f, center.z + delta.y);
        }

        // ------------------------------------------------------------- room markers

        private void BuildRoomMarkers(bool bossArena)
        {
            ClearRoomMarkers();

            ZoneDefinition zone = CurrentZone;
            Color accent = zone != null ? zone.Accent : UIFactory.Hex("#E7C255");
            Color gateColor = bossArena ? UIFactory.Hex("#E0485C") : accent;

            roomMarkerRoot = new GameObject(bossArena ? "BossArena" : "RoomMarkers");
            roomMarkerRoot.transform.SetParent(transform, false);
            roomMarkerRoot.transform.position = roomCenter;
            if (bossArena && zone != null && zone.IsFinal)
                ArenaBuilder.BuildAmphitheater(roomMarkerRoot.transform, Mat, roomRadius);

            roomMarkerMaterial = Mat.GlowInstance(Mat.GoldGlow, accent, 1.8f, 0.55f);
            Geo.MeshObject("RoomRing", roomMarkerRoot.transform, Geo.RingMesh(roomRadius - 0.22f, roomRadius, 72),
                roomMarkerMaterial, new Vector3(0f, 0.06f, 0f), Vector3.one);

            roomGateMaterial = Mat.GlowInstance(Mat.WhiteGlow, gateColor, 2.2f, 0.32f);

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 local = rotation * Vector3.forward * roomRadius;
                Vector3 tangent = rotation * Vector3.right;

                GameObject gate = new GameObject("Door_" + i);
                gate.transform.SetParent(roomMarkerRoot.transform, false);
                gate.transform.localPosition = local;
                gate.transform.localRotation = rotation;

                Geo.Primitive("GateWall", gate.transform, PrimitiveType.Cube, roomGateMaterial,
                    Vector3.zero, new Vector3(3.4f, 2.6f, 0.2f));

                Geo.Primitive("GatePillarL", gate.transform, PrimitiveType.Cylinder, Mat.Gold,
                    -tangent * 1.9f + Vector3.up * 1.3f, new Vector3(0.22f, 1.3f, 0.22f));
                Geo.Primitive("GatePillarR", gate.transform, PrimitiveType.Cylinder, Mat.Gold,
                    tangent * 1.9f + Vector3.up * 1.3f, new Vector3(0.22f, 1.3f, 0.22f));

                Geo.MeshObject("GateLamp", gate.transform, Geo.OctahedronMesh(1f), roomGateMaterial,
                    Vector3.up * 2.9f, new Vector3(0.26f, 0.26f, 0.26f));

                roomGates.Add(gate);
            }
        }

        private void SetRoomOpen(bool open)
        {
            for (int i = 0; i < roomGates.Count; i++)
            {
                if (roomGates[i] != null)
                    roomGates[i].SetActive(!open);
            }

            if (roomMarkerMaterial != null)
            {
                Color color = open ? UIFactory.Hex("#7DFFB2") :
                    (CurrentZone != null ? CurrentZone.Accent : UIFactory.Hex("#E7C255"));
                roomMarkerMaterial.SetColor("_Color", color);
                roomMarkerMaterial.SetColor("_EmissionColor", color);
            }
        }

        private void ClearRoomMarkers()
        {
            if (roomMarkerRoot != null)
                Destroy(roomMarkerRoot);

            roomMarkerRoot = null;
            roomGates.Clear();

            if (roomMarkerMaterial != null)
            {
                DemoAssets.Release(roomMarkerMaterial);
                roomMarkerMaterial = null;
            }

            if (roomGateMaterial != null)
            {
                DemoAssets.Release(roomGateMaterial);
                roomGateMaterial = null;
            }
        }

        // ------------------------------------------------------------- cleanup

        private void ClearEnemies()
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null)
                    Destroy(enemies[i].gameObject);
            }

            enemies.Clear();
            Enemy = null;

            if (Boss != null)
            {
                Destroy(Boss.gameObject);
                Boss = null;
            }
        }

        private void ClearEffects()
        {
            if (FxRoot == null)
                return;

            for (int i = FxRoot.childCount - 1; i >= 0; i--)
                Destroy(FxRoot.GetChild(i).gameObject);
        }

        public void HitStop(float duration, float scale)
        {
            if (duration <= 0f || Phase == RunPhase.Paused)
                return;

            hitStopTimer = Mathf.Max(hitStopTimer, duration);
            Time.timeScale = Mathf.Clamp(scale, 0.02f, 1f);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }

        private void UpdateHitStop()
        {
            if (hitStopTimer <= 0f || Phase == RunPhase.Paused)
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
            CampusSprites.ResetCache();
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
