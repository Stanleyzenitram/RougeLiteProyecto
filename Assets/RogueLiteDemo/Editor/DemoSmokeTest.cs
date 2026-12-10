using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Development-only smoke test. Opens the generated scene, enters Play mode,
    /// walks the new menu -> run -> room -> boss -> zone -> death -> restart
    /// flow, grabs a frame and exits with a non-zero code if any error or
    /// exception was logged. The JSON profile on disk is backed up and restored
    /// afterwards so manual progress is never lost.
    /// </summary>
    public static class DemoSmokeTest
    {
        private const string OutputDirectory = @"C:\Users\stanl\AppData\Local\Temp\opencode";
        private const int TestSeed = 20260608;

        private static int errorCount;
        private static string firstError;
        private static double startTime;
        private static double stepStart;
        private static int step;
        private static bool finished;
        private static readonly List<string> failures = new List<string>();

        // Raw profile backup so the test can write to disk freely.
        private static bool hadSaveFile;
        private static bool hadBackupFile;
        private static byte[] savedSaveFile;
        private static byte[] savedBackupFile;

        private static double StepElapsed => EditorApplication.timeSinceStartup - stepStart;

        private static int initialCoins;
        private static int coinsAfterEnemy;
        private static int coinsAfterBoss;
        private static ZoneDefinition firstZone;

        // Full-run tour fields.
        private static int tourKilledBossZone = -1;
        private static int coinsBeforeVictory;
        private static int initialBosses;

        [MenuItem("RogueLite/Demo/Run Smoke Test")]
        public static void RunFromMenu()
        {
            Start();
        }

        public static void RunBatch()
        {
            Start();
        }

        private static void Start()
        {
            errorCount = 0;
            firstError = null;
            step = 0;
            finished = false;
            failures.Clear();
            initialCoins = 0;
            coinsAfterEnemy = 0;
            coinsAfterBoss = 0;
            firstZone = null;
            tourKilledBossZone = -1;
            coinsBeforeVictory = 0;
            initialBosses = 0;

            BackupProfile();

            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene(DemoSceneBuilder.ScenePath);

            startTime = EditorApplication.timeSinceStartup;
            stepStart = startTime;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void BeginStep(int next)
        {
            step = next;
            stepStart = EditorApplication.timeSinceStartup;
        }

        private static void Tick()
        {
            if (finished || !EditorApplication.isPlaying)
                return;

            GameManager game = GameManager.Instance;

            switch (step)
            {
                case 0:
                    if (game == null || game.Player == null || game.Menu == null)
                    {
                        if (StepElapsed > 12.0)
                        {
                            BeginStep(1);
                            Record("GameManager/Menu/Player were never created");
                            Finish();
                        }
                        return;
                    }

                    if (game.Phase != RunPhase.Menu)
                        return;

                    ValidateMainMenu(game);
                    BeginStep(13);
                    ClickVisible(game.Menu, "MenuRow0");
                    break;

                case 13:
                    if (game != null && game.Phase == RunPhase.SafeRoom && game.Menu.IsSafeRoomOpen)
                    {
                        ValidateSafeRoom(game);
                        ClickVisible(game.Menu, "Profesores");
                        BeginStep(14);
                    }
                    else if (StepElapsed > 8.0)
                    {
                        Record($"Safe room was not reached (phase {game?.Phase})");
                        BeginStep(1);
                        Finish();
                    }
                    break;

                case 14:
                    if (StepElapsed < 0.15) break;
                    ClickVisible(game.Menu, "Volver a la sala segura");
                    BeginStep(15);
                    break;

                case 15:
                    if (StepElapsed < 0.15) break;
                    ClickVisible(game.Menu, "Configuración");
                    BeginStep(16);
                    break;

                case 16:
                    if (StepElapsed < 0.15) break;
                    ClickVisible(game.Menu, "Volver");
                    if (!game.Menu.IsSafeRoomOpen)
                        Record("Configuración no devolvió al jugador a la sala segura");
                    BeginStep(1);
                    game.StartRunFromSafeRoom(TestSeed);
                    break;

                case 1:
                    if (game == null)
                    {
                        Record("GameManager disappeared after starting a run");
                        BeginStep(2);
                        return;
                    }

                    if (game.Phase == RunPhase.Playing && game.Enemy != null)
                    {
                        BeginStep(2);
                        ValidateRunStart();
                        DriveCombat();
                        LogState("RunStart");
                    }
                    else if (StepElapsed > 12.0)
                    {
                        BeginStep(2);
                        Record("Enemy never spawned at the start of the run");
                    }
                    break;

                case 2:
                    if (StepElapsed > 0.6)
                    {
                        BeginStep(3);
                        CaptureWorld();
                    }
                    break;

                case 3:
                    if (StepElapsed > 0.4)
                    {
                        BeginStep(4);
                        KillEnemy();
                    }
                    break;

                case 4:
                    // Wait for the dropped coin to reach the player instead of
                    // assuming an instant reward.
                    if (MetaProgress.Coins <= initialCoins && StepElapsed < 4.0)
                        break;

                    BeginStep(5);
                    ValidateEnemyReward();
                    if (game != null)
                        Invoke(game, "CompleteRoom");
                    break;

                case 5:
                    if (game != null && game.Phase == RunPhase.Upgrade)
                    {
                        BeginStep(6);
                        ValidateTemporaryOffer(game);
                        game.ChooseUpgrade(0);
                        ValidateTemporaryUpgradeApplied();
                    }
                    else if (StepElapsed > 6.0)
                    {
                        BeginStep(6);
                        Record($"Room reward did not open (phase {game?.Phase})");
                    }
                    break;

                case 6:
                    if (game != null && game.RoomIndex == 1 && game.Phase == RunPhase.Playing)
                    {
                        BeginStep(7);
                        ValidateSecondRoom(game);
                        Invoke(game, "SpawnBoss");
                    }
                    else if (StepElapsed > 6.0)
                    {
                        BeginStep(7);
                        Record($"Second room did not start (room {game?.RoomIndex}, phase {game?.Phase})");
                    }
                    break;

                case 7:
                    if (game != null && game.Boss != null && game.Boss.State != BossState.Spawning)
                    {
                        BeginStep(8);
                        ValidateBossSpawn();
                    }
                    else if (StepElapsed > 8.0)
                    {
                        BeginStep(8);
                        ValidateBossSpawn();
                    }
                    break;

                case 8:
                    if (StepElapsed > 0.4)
                    {
                        BeginStep(9);
                        KillBoss();
                    }
                    break;

                case 9:
                    if (game != null && game.Phase == RunPhase.Upgrade)
                    {
                        BeginStep(10);
                        ValidateBossReward();
                        game.ChooseUpgrade(0);
                    }
                    else if (StepElapsed > 6.0)
                    {
                        BeginStep(10);
                        Record($"Boss reward did not open (phase {game?.Phase}, boss {(game?.Boss != null)})");
                    }
                    break;

                case 10:
                    if (game != null && game.ZoneIndex >= 1 && game.Phase == RunPhase.Playing)
                    {
                        BeginStep(11);
                        ValidateZoneAdvanced();
                        KillPlayer();
                    }
                    else if (StepElapsed > 10.0)
                    {
                        BeginStep(11);
                        Record($"Zone did not advance after the boss (index {game?.ZoneIndex}, phase {game?.Phase})");
                    }
                    break;

                case 11:
                    if (game != null && game.Phase == RunPhase.Dead)
                    {
                        BeginStep(12);
                        ValidateDeath();
                        game.RestartRun();
                    }
                    else if (StepElapsed > 5.0)
                    {
                        BeginStep(12);
                        Record($"Player death did not open the run-end screen (phase {game?.Phase})");
                    }
                    break;

                case 12:
                    if (game != null && game.Phase == RunPhase.Playing && game.Player != null &&
                        !game.Player.IsDead)
                    {
                        ValidateRestart();
                        coinsBeforeVictory = MetaProgress.Coins;
                        tourKilledBossZone = -1;
                        BeginStep(20);
                        Debug.Log("[RogueLiteDemo] Starting full-run tour to the victory screen.");
                    }
                    else if (StepElapsed > 6.0)
                    {
                        Record($"Restart did not begin a fresh run (phase {game?.Phase})");
                        Finish();
                    }
                    break;

                case 20:
                    TourTick(game);
                    break;
            }
        }

        /// <summary>
        /// Fast-forwards a second, complete run through all five zones without
        /// relying on player skill: it forces room completion, picks the first
        /// temporary upgrade, kills the boss once it is targetable and finally
        /// requires the victory screen. This exercises the whole zone order,
        /// boss loop and lifetime victory persistence.
        /// </summary>
        private static void TourTick(GameManager game)
        {
            if (game == null)
            {
                Record("GameManager disappeared during the full-run tour");
                Finish();
                return;
            }

            if (StepElapsed > 120.0)
            {
                Record($"Full-run tour stalled at zone {game.ZoneIndex}, room {game.RoomIndex}, " +
                       $"phase {game.Phase}");
                Finish();
                return;
            }

            switch (game.Phase)
            {
                case RunPhase.Playing:
                    Invoke(game, "CompleteRoom");
                    break;

                case RunPhase.Upgrade:
                    // Take the first offer; the follow-up (next room, boss,
                    // zone or victory) runs synchronously inside ChooseUpgrade.
                    game.ChooseUpgrade(0);
                    break;

                case RunPhase.Boss:
                    if (game.Boss != null && game.Boss.State != BossState.Spawning &&
                        game.Boss.State != BossState.PhaseShift &&
                        tourKilledBossZone != game.ZoneIndex)
                    {
                        tourKilledBossZone = game.ZoneIndex;
                        if (game.Boss.Zone.WaitForPreviousSummons)
                        {
                            if (game.CanSummonMinions) game.SpawnBossMinions(2);
                            int before = game.GetComponentsInChildren<EnemyController>().Length;
                            game.SpawnBossMinions(2);
                            if (before == 0 || game.CanSummonMinions ||
                                game.GetComponentsInChildren<EnemyController>().Length != before)
                                Record("Iván acumuló invocaciones durante el encuentro");
                        }
                        KillBoss();
                    }
                    break;

                case RunPhase.Victory:
                    ValidateVictory(game);
                    Finish();
                    break;

                case RunPhase.Dead:
                    Record($"Player died during the full-run tour at zone {game.ZoneIndex + 1}, " +
                           $"room {game.RoomIndex + 1}");
                    Finish();
                    break;
            }
        }

        // ------------------------------------------------------------- validations

        private static void ClickVisible(MenuUI menu, string name)
        {
            Canvas.ForceUpdateCanvases();
            var events = UnityEngine.EventSystems.EventSystem.current;
            foreach (var button in menu.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                if (button.name != name) continue;
                RectTransform rect = (RectTransform)button.transform;
                var pointer = new UnityEngine.EventSystems.PointerEventData(events);
                pointer.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                events.RaycastAll(pointer, hits);
                if (hits.Count > 0 && hits[0].gameObject == button.gameObject)
                {
                    UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, pointer,
                        UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                    return;
                }
            }
            Record("No se pudo pulsar: " + name);
        }

        private static void ValidateMainMenu(GameManager game)
        {
            if (!game.Menu.IsMainMenuOpen)
                Record("Main menu is not visible on startup");

            if (game.ZoneOrder != null && game.ZoneOrder.Count != 0)
                Record("Zone order should be empty before the run starts");

            initialBosses = SaveManager.Data != null ? SaveManager.Data.bossesDefeated : 0;
        }

        private static void ValidateSafeRoom(GameManager game)
        {
            if (game.Phase != RunPhase.SafeRoom)
                Record($"Safe room phase expected, got {game.Phase}");

            if (game.Enemy != null || game.Boss != null)
                Record("Safe room should not contain enemies");

            if (game.ZoneOrder != null && game.ZoneOrder.Count != 0)
                Record("A run was generated before starting from the safe room");

            if (game.Menu.IsMainMenuOpen)
                Record("Main menu is still visible while in the safe room");
        }

        private static void ValidateRunStart()
        {
            LogState("RunStart");
            GameManager game = GameManager.Instance;
            if (game == null)
            {
                Record("GameManager was not created");
                return;
            }

            if (game.ZoneOrder == null || game.ZoneOrder.Count != ZoneDefinition.All.Length)
            {
                Record($"Expected {ZoneDefinition.All.Length} zones, got {game.ZoneOrder?.Count ?? 0}");
                return;
            }

            HashSet<ZoneDefinition> unique = new HashSet<ZoneDefinition>(game.ZoneOrder);
            if (unique.Count != game.ZoneOrder.Count)
                Record("Zone order contains duplicated zones");

            ZoneDefinition last = game.ZoneOrder[game.ZoneOrder.Count - 1];
            if (!last.IsFinal)
                Record("The final amphitheater zone is not last in the run order");

            for (int i = 0; i < game.ZoneOrder.Count - 1; i++)
            {
                if (game.ZoneOrder[i].IsFinal)
                    Record("The final zone appears before the end of the run order");
            }

            if (game.ZoneIndex != 0 || game.Phase != RunPhase.Playing)
                Record($"Run did not start at zone 1 (index {game.ZoneIndex}, phase {game.Phase})");

            if (game.RunSeed != TestSeed)
                Record($"Run seed was not stored (expected {TestSeed}, got {game.RunSeed})");

            List<ZoneDefinition> expected = ZoneDefinition.CreateRunOrder(TestSeed);
            bool sameOrder = expected.Count == game.ZoneOrder.Count;
            for (int i = 0; sameOrder && i < expected.Count; i++)
            {
                if (!ReferenceEquals(expected[i], game.ZoneOrder[i]))
                    sameOrder = false;
            }

            if (!sameOrder)
                Record("The seeded zone order could not be reproduced from the same seed");

            if (game.CurrentZone == null)
                Record("CurrentZone is null at run start");

            if (game.RoomIndex != 0)
                Record($"Run did not start in room 1 (room index {game.RoomIndex})");

            firstZone = game.CurrentZone;
            initialCoins = MetaProgress.Coins;
        }

        private static void DriveCombat()
        {
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            EnemyController enemy = UnityEngine.Object.FindFirstObjectByType<EnemyController>();
            if (player == null)
            {
                Record("PlayerController was not created");
                return;
            }

            if (enemy != null)
            {
                Vector3 front = player.transform.position + player.transform.forward * 2.1f;
                enemy.transform.position = new Vector3(front.x, 0f, front.z);

                // Keep the target alive while every player action is exercised.
                enemy.Health.Setup(100000f);
            }

            Invoke(player, "BeginDash", new Vector2(1f, 0f));
            Invoke(player, "BeginAttack", 0);
            Invoke(player, "PerformAttackHit");
            Invoke(player, "BeginAttack", 2);
            Invoke(player, "PerformAttackHit");
            Invoke(player, "FirePower");
            player.Heal(6f);

            if (enemy != null)
                enemy.TakeDamage(12f, enemy.transform.position + Vector3.up, Vector3.forward, 2f, 0.1f, false);
        }

        private static void KillEnemy()
        {
            LogState("KillEnemy");
            EnemyController enemy = UnityEngine.Object.FindFirstObjectByType<EnemyController>();
            if (enemy == null)
            {
                Record("No enemy to kill");
                return;
            }

            enemy.TakeDamage(999999f, enemy.transform.position + Vector3.up,
                Vector3.forward, 4f, 0.2f, true);
        }

        private static void ValidateEnemyReward()
        {
            LogState("EnemyReward");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            coinsAfterEnemy = MetaProgress.Coins;
            if (coinsAfterEnemy <= initialCoins)
                Record($"Coins did not increase after a kill ({initialCoins} -> {coinsAfterEnemy})");

            if (!File.Exists(SaveManager.SavePath))
                Record("JSON save file was not written after earning coins");
        }

        private static void ValidateTemporaryOffer(GameManager game)
        {
            if (!game.Menu.IsOfferOpen)
                Record("Temporary upgrade offer screen is not visible");

            FieldInfo offersField = typeof(GameManager).GetField("upgradeOffers",
                BindingFlags.NonPublic | BindingFlags.Instance);
            System.Collections.IList offers = offersField?.GetValue(game) as System.Collections.IList;
            if (offers == null || offers.Count == 0)
                Record("No temporary upgrade offers were rolled");
        }

        private static void ValidateTemporaryUpgradeApplied()
        {
            if (TotalTemporaryStacks() <= 0)
                Record("Choosing a temporary upgrade did not apply any stack");
        }

        private static void ValidateSecondRoom(GameManager game)
        {
            if (TotalTemporaryStacks() <= 0)
                Record("Temporary upgrades were lost between rooms");

            if (game.RoomRadius <= 0f)
                Record("Second room has no combat radius");

            if (SaveManager.Data != null && SaveManager.Data.coins != MetaProgress.Coins)
                Record("In-memory coins diverged from the saved profile");
        }

        private static void SpawnBoss()
        {
            LogState("SpawnBoss");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            if (game.Phase != RunPhase.Playing)
                return;

            Invoke(game, "SpawnBoss");
        }

        private static void ValidateBossSpawn()
        {
            LogState("BossSpawn");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            if (game.Boss == null)
            {
                Record("Boss was not spawned");
                return;
            }

            if (game.Boss.Zone != game.CurrentZone)
                Record("Boss zone does not match the current zone");

            if (game.Phase != RunPhase.Boss)
                Record($"Phase should be Boss after spawning, got {game.Phase}");

            if (game.Boss.Health == null || game.Boss.Health.Max <= 0f)
                Record("Boss has no health");

            if (game.CurrentZone == null || game.CurrentZone.Abilities == null ||
                game.CurrentZone.Abilities.Length < 1)
                Record("Boss zone has no configured abilities");

            if (game.CurrentZone != null && game.CurrentZone.BossName == "GIOBERTY")
            {
                BossAbility[] abilities = game.CurrentZone.Abilities;
                if (Array.IndexOf(abilities, BossAbility.PacketStorm) < 0 ||
                    Array.IndexOf(abilities, BossAbility.LagSpike) < 0)
                    Record("Gioberty no usa ataques temáticos de redes");
            }

            if (game.ObstacleCount < 5)
                Record($"Los props del mapa no registraron colisiones ({game.ObstacleCount})");
        }

        private static void KillBoss()
        {
            LogState("KillBoss");
            GameManager game = GameManager.Instance;
            if (game == null || game.Boss == null)
            {
                Record("No boss to kill");
                return;
            }

            BossController boss = game.Boss;
            boss.TakeDamage(999999f, boss.transform.position + Vector3.up,
                Vector3.forward, 4f, 0.2f, true);
        }

        private static void ValidateBossReward()
        {
            LogState("BossReward");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            coinsAfterBoss = MetaProgress.Coins;
            if (coinsAfterBoss <= coinsAfterEnemy)
                Record($"Coins did not increase after the boss ({coinsAfterEnemy} -> {coinsAfterBoss})");

            if (game.BossesDefeated < 1)
                Record("Boss kill was not recorded in the run statistics");
        }

        private static void ValidateZoneAdvanced()
        {
            LogState("ZoneAdvanced");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            if (game.ZoneIndex != 1)
                Record($"Zone did not advance after the boss (index {game.ZoneIndex})");

            if (game.Phase != RunPhase.Playing)
                Record($"Phase should be Playing in the next zone, got {game.Phase}");

            if (game.CurrentZone == firstZone)
                Record("The current zone did not change after clearing the first one");

            if (MetaProgress.Coins != coinsAfterBoss)
                Record($"Coins changed while advancing zones ({coinsAfterBoss} -> {MetaProgress.Coins})");

            if (game.RoomIndex != 0)
                Record($"Next zone did not start in room 1 (room index {game.RoomIndex})");
        }

        private static void KillPlayer()
        {
            LogState("KillPlayer");
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Record("PlayerController disappeared");
                return;
            }

            Invoke(player, "Die");
        }

        private static void ValidateDeath()
        {
            LogState("Death");
            GameManager game = GameManager.Instance;
            if (game == null)
                return;

            if (game.Phase != RunPhase.Dead)
                Record($"Phase should be Dead after dying, got {game.Phase}");

            if (!game.IsShopOpen)
                Record("Upgrade shop did not open after death");

            if (MetaProgress.Coins != coinsAfterBoss)
                Record($"Coins were lost on death ({coinsAfterBoss} -> {MetaProgress.Coins})");

            if (SaveManager.Data != null && SaveManager.Data.coins != MetaProgress.Coins)
                Record("Saved coins do not match the coins shown after death");
        }

        private static void ValidateRestart()
        {
            LogState("Restart");
            GameManager game = GameManager.Instance;
            if (game == null)
            {
                Record("GameManager disappeared after restart");
                return;
            }

            if (game.Phase != RunPhase.Playing)
                Record($"Restart did not return to Playing, got {game.Phase}");

            if (game.ZoneIndex != 0)
                Record($"Restart did not return to the first zone (index {game.ZoneIndex})");

            if (game.RoomIndex != 0)
                Record($"Restart did not return to the first room (room index {game.RoomIndex})");

            if (game.ZoneOrder == null || game.ZoneOrder.Count != ZoneDefinition.All.Length)
                Record("Restart lost the zone order");

            if (MetaProgress.Coins != coinsAfterBoss)
                Record($"Coins were not kept after restart ({coinsAfterBoss} -> {MetaProgress.Coins})");

            if (game.Player == null || game.Player.IsDead)
                Record("Player was not revived for the new run");

            int expectedCoins = MetaProgress.Coins;
            MetaProgress.ReloadFromDisk();
            if (MetaProgress.Coins != expectedCoins)
                Record($"Coins did not persist through a disk reload ({expectedCoins} -> {MetaProgress.Coins})");

            if (!File.Exists(SaveManager.SavePath))
                Record("JSON save file is missing at the end of the run");
        }

        private static void ValidateVictory(GameManager game)
        {
            LogState("Victory");
            if (game == null)
                return;

            if (game.Phase != RunPhase.Victory)
                Record($"Phase should be Victory after the final boss, got {game.Phase}");

            if (!game.IsShopOpen)
                Record("The victory/graduation run-end screen did not open");

            if (game.ZoneOrder == null || game.ZoneOrder.Count != ZoneDefinition.All.Length)
                Record("Victory was reached without a complete zone order");
            else if (game.ZoneIndex != game.ZoneOrder.Count - 1)
                Record($"Victory was reached before the last zone (index {game.ZoneIndex})");

            if (game.BossesDefeated != ZoneDefinition.All.Length)
                Record($"Completed the run with {game.BossesDefeated} bosses instead of " +
                       $"{ZoneDefinition.All.Length}");

            if (MetaProgress.Coins <= coinsBeforeVictory)
                Record($"Coins did not increase during the full run " +
                       $"({coinsBeforeVictory} -> {MetaProgress.Coins})");

            SaveData data = SaveManager.Data;
            if (data == null)
            {
                Record("Save profile is missing after victory");
            }
            else
            {
                if (data.victories < 1)
                    Record("Victory was not recorded in the save profile");
                if (data.highestZone < ZoneDefinition.All.Length)
                    Record($"Highest zone was not updated to {ZoneDefinition.All.Length} " +
                           $"(got {data.highestZone})");

                int expectedBosses = initialBosses + 1 + ZoneDefinition.All.Length;
                if (data.bossesDefeated != expectedBosses)
                    Record($"Lifetime boss count is {data.bossesDefeated}, expected " +
                           $"{expectedBosses} (possible double counting)");

                if (data.coins != MetaProgress.Coins)
                    Record($"Saved coins do not match the coins shown after victory " +
                           $"({data.coins} vs {MetaProgress.Coins})");
            }

            if (!File.Exists(SaveManager.SavePath))
                Record("JSON save file is missing after victory");

            int expectedCoins = MetaProgress.Coins;
            MetaProgress.ReloadFromDisk();
            if (MetaProgress.Coins != expectedCoins)
                Record($"Coins did not persist through a disk reload after victory " +
                       $"({expectedCoins} -> {MetaProgress.Coins})");

            if (SaveManager.Data == null || SaveManager.Data.victories < 1)
                Record("The recorded victory did not survive a disk reload");
            else
                Debug.Log($"[RogueLiteDemo] Victory persistence confirmed: " +
                          $"{SaveManager.Data.victories} victoria(s), " +
                          $"{SaveManager.Data.bossesDefeated} jefe(s), " +
                          $"{SaveManager.Data.coins} moneda(s).");
        }

        private static int TotalTemporaryStacks()
        {
            int total = 0;
            for (int i = 0; i < TemporaryUpgradeCatalog.All.Count; i++)
                total += RunModifiers.Stacks(TemporaryUpgradeCatalog.All[i].Type);
            return total;
        }

        // ------------------------------------------------------------- helpers

        private static void LogState(string stage)
        {
            GameManager game = GameManager.Instance;
            if (game == null)
            {
                Debug.Log($"[SmokeState] {stage}: no GameManager");
                return;
            }

            Debug.Log($"[SmokeState] {stage}: time={Time.time:0.00} unscaled={Time.unscaledTime:0.00} " +
                $"scale={Time.timeScale:0.00} dt={Time.deltaTime:0.000} phase={game.Phase} " +
                $"zone={game.ZoneIndex} room={game.RoomIndex} enemy={(game.Enemy != null)} " +
                $"boss={(game.Boss != null)} coins={MetaProgress.Coins}");
        }

        private static void CaptureWorld()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Record("Camera.main was not created");
                return;
            }

            Directory.CreateDirectory(OutputDirectory);
            const int width = 1280;
            const int height = 720;
            RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(OutputDirectory, "roguelite-world.png"), texture.EncodeToPNG());

            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(target);
        }

        private static void Invoke(object target, string method, params object[] args)
        {
            try
            {
                MethodInfo info = target.GetType().GetMethod(method,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (info == null)
                {
                    Record($"Missing method {method}");
                    return;
                }

                info.Invoke(target, args);
            }
            catch (Exception exception)
            {
                Record($"Invoke {method} failed: {exception}");
            }
        }

        private static void Finish()
        {
            if (finished)
                return;

            finished = true;
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;

            EditorApplication.delayCall += () =>
            {
                Application.logMessageReceived -= OnLog;
                RestoreProfile();

                if (errorCount > 0)
                {
                    Debug.LogError($"[RogueLiteDemo] Smoke test failed with {errorCount} error(s). First: {firstError}");
                    for (int i = 0; i < failures.Count; i++)
                        Debug.LogError($"[RogueLiteDemo] Check {i + 1}: {failures[i]}");
                }
                else
                    Debug.Log("[RogueLiteDemo] Smoke test passed.");

                if (Application.isBatchMode)
                    EditorApplication.Exit(errorCount > 0 ? 1 : 0);
            };
        }

        private static void BackupProfile()
        {
            try
            {
                string savePath = SaveManager.SavePath;
                string backupPath = SaveManager.BackupPath;

                hadSaveFile = File.Exists(savePath);
                savedSaveFile = hadSaveFile ? File.ReadAllBytes(savePath) : null;

                hadBackupFile = File.Exists(backupPath);
                savedBackupFile = hadBackupFile ? File.ReadAllBytes(backupPath) : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RogueLiteDemo] Could not back up the JSON profile: " + error.Message);
            }
        }

        private static void RestoreProfile()
        {
            try
            {
                string savePath = SaveManager.SavePath;
                string backupPath = SaveManager.BackupPath;

                if (hadSaveFile)
                    File.WriteAllBytes(savePath, savedSaveFile);
                else if (File.Exists(savePath))
                    File.Delete(savePath);

                if (hadBackupFile)
                    File.WriteAllBytes(backupPath, savedBackupFile);
                else if (File.Exists(backupPath))
                    File.Delete(backupPath);

                string temp = savePath + ".tmp";
                if (File.Exists(temp))
                    File.Delete(temp);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RogueLiteDemo] Could not restore the JSON profile: " + error.Message);
            }

            SaveManager.Reload();
            FieldInfo loaded = typeof(MetaProgress).GetField("loaded",
                BindingFlags.NonPublic | BindingFlags.Static);
            loaded?.SetValue(null, false);
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorCount++;
                if (firstError == null)
                    firstError = condition + "\n" + stackTrace;
            }
        }

        private static void Record(string message)
        {
            errorCount++;
            failures.Add(message);
            Debug.LogWarning("[RogueLiteDemo] Smoke check failed: " + message);
            if (firstError == null)
                firstError = message;
        }
    }
}
