using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RogueLiteDemo
{
    /// <summary>
    /// Out-of-combat UI: main menu, safe room, pause, settings, credits and the
    /// three-card temporary upgrade selection. Built at runtime with the same
    /// generated sprites as the HUD so no prefabs are required.
    /// </summary>
    public class MenuUI : MonoBehaviour
    {
        private static readonly Color PanelFill = new Color(0.035f, 0.043f, 0.06f, 0.97f);
        private static readonly Color PanelBorder = UIFactory.Hex("#C9A227");
        private static readonly Color Ivory = UIFactory.Hex("#E8E0D0");
        private static readonly Color Muted = UIFactory.Hex("#9AA0AE");
        private static readonly Color Gold = UIFactory.Hex("#E7C255");
        private static readonly Color Green = UIFactory.Hex("#7DFFB2");
        private static readonly Color Crimson = UIFactory.Hex("#E0485C");

        private GameManager game;
        private Canvas canvas;

        private CanvasGroup mainGroup;
        private CanvasGroup safeGroup;
        private CanvasGroup pauseGroup;
        private CanvasGroup offerGroup;
        private CanvasGroup settingsGroup;
        private CanvasGroup creditsGroup;
        private CanvasGroup professorsGroup;

        private Text mainContinueText;
        private Text safeCoinsText;
        private Text safeStatsText;
        private Text safePowerText;
        private readonly Text[] upgradeNames = new Text[MetaProgress.UpgradeCount];
        private readonly Text[] upgradeDetails = new Text[MetaProgress.UpgradeCount];
        private readonly Text[] upgradeCosts = new Text[MetaProgress.UpgradeCount];
        private readonly Image[] upgradeRows = new Image[MetaProgress.UpgradeCount];

        private readonly Text[] offerNames = new Text[3];
        private readonly Text[] offerDescriptions = new Text[3];
        private readonly Text[] offerStacks = new Text[3];
        private readonly Image[] offerRows = new Image[3];

        private Text soundLabel;
        private Text shakeLabel;

        public static MenuUI Create(Transform parent)
        {
            GameObject go = new GameObject("MenuUI");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MenuUI>();
        }

        public void Initialize(GameManager owner)
        {
            game = owner;
            UIFactory.EnsurePointerInput(transform);
            BuildCanvas();
            BuildMainMenu();
            BuildSafeRoom();
            BuildPause();
            BuildOffers();
            BuildSettings();
            BuildCredits();
            BuildProfessors();
            HideAll();
        }

        // ------------------------------------------------------------- build

        private void BuildCanvas()
        {
            GameObject go = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private CanvasGroup BuildOverlay(string name, float alpha = 0.94f)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            UIFactory.Stretch(rect, 0f, 0f, 0f, 0f);

            CanvasGroup group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            Image backdrop = UIFactory.Image(go.transform, "Backdrop", UIFactory.Rounded,
                new Color(0.008f, 0.011f, 0.02f, alpha));
            UIFactory.Stretch(backdrop.rectTransform, -20f, -20f, -20f, -20f);

            go.SetActive(false);
            return group;
        }

        private RectTransform BuildPanel(CanvasGroup group, string name, Vector2 size)
        {
            RectTransform panel = UIFactory.Panel(group.transform, name, size, PanelFill,
                new Color(PanelBorder.r, PanelBorder.g, PanelBorder.b, 0.9f), 2f);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return panel;
        }

        private static Text Label(Transform parent, string name, string content, int size,
            Color color, Vector2 position, Vector2 rectSize, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            Text text = UIFactory.Text(parent, name, content, size, color, anchor, style);
            UIFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                position, rectSize);
            return text;
        }

        private void AddTitle(RectTransform panel, string title, string subtitle)
        {
            Text titleText = Label(panel, "Title", title, 44, Ivory, new Vector2(0f, 270f),
                new Vector2(1100f, 60f), TextAnchor.MiddleCenter, FontStyle.Bold);
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Image line = UIFactory.Image(panel, "TitleLine", UIFactory.Rounded,
                new Color(Gold.r, Gold.g, Gold.b, 0.9f), true);
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 234f), new Vector2(360f, 2f));

            Label(panel, "Subtitle", subtitle, 14, Gold, new Vector2(0f, 210f),
                new Vector2(1100f, 22f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildMainMenu()
        {
            mainGroup = BuildOverlay("MainMenu");

            RectTransform panel = BuildPanel(mainGroup, "MenuPanel", new Vector2(880f, 640f));
            AddTitle(panel, "SOBREVIVIENDO A LA CARRERA", "UTESA  ·  INGENIERÍA EN SISTEMAS COMPUTACIONALES");

            string[] options =
            {
                "1   NUEVA PARTIDA",
                "2   CONTINUAR",
                "3   CONFIGURACIÓN",
                "4   CRÉDITOS",
                "5   SALIR"
            };

            System.Action[] actions = { game.EnterSafeRoom, game.EnterSafeRoom, game.OpenSettings, ShowCredits, game.QuitGame };
            for (int i = 0; i < options.Length; i++)
            {
                float y = 130f - i * 66f;
                Image row = UIFactory.Image(panel, "MenuRow" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.85f), true);
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(620f, 54f));

                Text text = Label(row.transform, "Label", options[i], 22, Ivory,
                    new Vector2(28f, 0f), new Vector2(540f, 44f), TextAnchor.MiddleLeft, FontStyle.Bold);
                text.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                text.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                text.rectTransform.pivot = new Vector2(0f, 0.5f);

                if (i == 1)
                    mainContinueText = text;
                UIFactory.MakeButton(row, actions[i]);
            }

            Label(panel, "Hint",
                "HAZ CLIC EN UNA OPCIÓN O USA LAS TECLAS 1–5",
                11, Muted, new Vector2(0f, -276f), new Vector2(800f, 20f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            Label(panel, "Version", "PROTOTIPO DE ACCIÓN ROGUELITE  ·  v0.9", 9,
                new Color(0.5f, 0.53f, 0.6f, 0.8f), new Vector2(0f, -300f), new Vector2(800f, 16f),
                TextAnchor.MiddleCenter);
        }

        private void BuildSafeRoom()
        {
            safeGroup = BuildOverlay("SafeRoom", 0.97f);

            RectTransform panel = BuildPanel(safeGroup, "SafePanel", new Vector2(1180f, 780f));
            AddTitle(panel, "SALA SEGURA  ·  CAMPUS UTESA", "PLAZA CENTRAL  ·  NO HAY ENEMIGOS");

            safeCoinsText = Label(panel, "Coins", "MONEDAS 0", 20, Gold, new Vector2(0f, 176f),
                new Vector2(1100f, 26f), TextAnchor.MiddleCenter, FontStyle.Bold);

            safeStatsText = Label(panel, "Stats", "", 11, Muted, new Vector2(0f, 154f),
                new Vector2(1100f, 20f), TextAnchor.MiddleCenter);

            safePowerText = Label(panel, "Power", "", 10, Muted, new Vector2(0f, 128f),
                new Vector2(1100f, 34f), TextAnchor.MiddleCenter);

            for (int i = 0; i < MetaProgress.UpgradeCount; i++)
            {
                float y = 90f - i * 48f;
                Image row = UIFactory.Image(panel, "UpgradeRow" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.9f), true);
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(1060f, 42f));
                upgradeRows[i] = row;
                UpgradeType type = (UpgradeType)i;
                UIFactory.MakeButton(row, () => game.TryBuy(type));

                Image badge = UIFactory.Image(row.transform, "Key", UIFactory.Rounded,
                    new Color(Gold.r, Gold.g, Gold.b, 0.9f), true);
                UIFactory.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(14f, 0f), new Vector2(28f, 28f));

                Text key = UIFactory.Text(badge.transform, "KeyText", (i + 1).ToString(), 15,
                    new Color(0.06f, 0.05f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIFactory.Stretch(key.rectTransform, 0f, 0f, 0f, 0f);

                upgradeNames[i] = Label(row.transform, "Name", MetaProgress.Name((UpgradeType)i), 16,
                    Ivory, new Vector2(56f, 0f), new Vector2(280f, 20f), TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                upgradeNames[i].rectTransform.anchorMin = new Vector2(0f, 0.5f);
                upgradeNames[i].rectTransform.anchorMax = new Vector2(0f, 0.5f);
                upgradeNames[i].rectTransform.pivot = new Vector2(0f, 0.5f);

                upgradeDetails[i] = Label(row.transform, "Detail", "", 10, Muted,
                    new Vector2(330f, 0f), new Vector2(440f, 18f), TextAnchor.MiddleLeft);
                upgradeDetails[i].rectTransform.anchorMin = new Vector2(0f, 0.5f);
                upgradeDetails[i].rectTransform.anchorMax = new Vector2(0f, 0.5f);
                upgradeDetails[i].rectTransform.pivot = new Vector2(0f, 0.5f);

                upgradeCosts[i] = Label(row.transform, "Cost", "", 15, Gold,
                    new Vector2(-22f, 0f), new Vector2(220f, 20f), TextAnchor.MiddleRight,
                    FontStyle.Bold);
                upgradeCosts[i].rectTransform.anchorMin = new Vector2(1f, 0.5f);
                upgradeCosts[i].rectTransform.anchorMax = new Vector2(1f, 0.5f);
                upgradeCosts[i].rectTransform.pivot = new Vector2(1f, 0.5f);
            }

            UIFactory.ActionButton(panel, "Iniciar carrera [Enter]", -400, -314, 245, game.StartRunFromSafeRoom);
            UIFactory.ActionButton(panel, "Profesores [8]", -130, -314, 245, ShowProfessors);
            UIFactory.ActionButton(panel, "Configuración [9]", 140, -314, 245, game.OpenSettings);
            UIFactory.ActionButton(panel, "Menú [Esc]", 410, -314, 225, game.EnterMainMenu);
        }

        private void BuildPause()
        {
            pauseGroup = BuildOverlay("PauseMenu");

            RectTransform panel = BuildPanel(pauseGroup, "PausePanel", new Vector2(700f, 560f));
            AddTitle(panel, "PAUSA", "EL CAMPUS ESPERA");

            string[] options =
            {
                "1   CONTINUAR CARRERA",
                "2   CONFIGURACIÓN",
                "3   ABANDONAR CARRERA",
                "4   VOLVER AL MENÚ PRINCIPAL"
            };

            System.Action[] actions = { game.ResumeRun, game.OpenSettings, game.EnterSafeRoom, game.EnterMainMenu };
            for (int i = 0; i < options.Length; i++)
            {
                float y = 90f - i * 66f;
                Image row = UIFactory.Image(panel, "PauseRow" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.85f), true);
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(540f, 54f));
                Label(row.transform, "Label", options[i], 19, Ivory, new Vector2(22f, 0f),
                    new Vector2(480f, 44f), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIFactory.MakeButton(row, actions[i]);
            }

            Label(panel, "Hint", "LOS ENEMIGOS Y EL TIEMPO ESTÁN DETENIDOS", 11, Muted,
                new Vector2(0f, -238f), new Vector2(620f, 20f), TextAnchor.MiddleCenter,
                FontStyle.Bold);
        }

        private void BuildOffers()
        {
            offerGroup = BuildOverlay("UpgradeOffer", 0.9f);

            RectTransform panel = BuildPanel(offerGroup, "OfferPanel", new Vector2(1320f, 680f));
            AddTitle(panel, "MEJORA TEMPORAL", "ELIGE UNA RECOMPENSA PARA ESTA CARRERA");

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 410f;
                Image card = UIFactory.Image(panel, "OfferCard" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.95f), true);
                UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, -20f), new Vector2(380f, 380f));
                offerRows[i] = card;
                int index = i;
                UIFactory.MakeButton(card, () => game.ChooseUpgrade(index));

                Image badge = UIFactory.Image(card.transform, "Key", UIFactory.Rounded,
                    new Color(Gold.r, Gold.g, Gold.b, 0.92f), true);
                UIFactory.Place(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -18f), new Vector2(44f, 44f));

                Text key = UIFactory.Text(badge.transform, "KeyText", (i + 1).ToString(), 22,
                    new Color(0.06f, 0.05f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIFactory.Stretch(key.rectTransform, 0f, 0f, 0f, 0f);

                offerNames[i] = Label(card.transform, "Name", "MEJORA", 20, Ivory,
                    new Vector2(0f, 114f), new Vector2(330f, 48f), TextAnchor.MiddleCenter,
                    FontStyle.Bold);

                offerDescriptions[i] = Label(card.transform, "Description", "", 13, Muted,
                    new Vector2(0f, 10f), new Vector2(310f, 90f), TextAnchor.MiddleCenter);
                offerDescriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;

                offerStacks[i] = Label(card.transform, "Stacks", "", 11, Gold,
                    new Vector2(0f, -128f), new Vector2(310f, 24f), TextAnchor.MiddleCenter,
                    FontStyle.Bold);
            }

            Label(panel, "Hint", "PULSA 1, 2 O 3 PARA ELEGIR  ·  LA MEJORA SE PIERDE AL TERMINAR LA CARRERA",
                12, Green, new Vector2(0f, -288f), new Vector2(1100f, 22f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildSettings()
        {
            settingsGroup = BuildOverlay("Settings");

            RectTransform panel = BuildPanel(settingsGroup, "SettingsPanel", new Vector2(760f, 500f));
            AddTitle(panel, "CONFIGURACIÓN", "AJUSTES BÁSICOS");

            soundLabel = UIFactory.ActionButton(panel, "Sonido", 0, 65, 480, game.ToggleMute);
            shakeLabel = UIFactory.ActionButton(panel, "Sacudida de cámara", 0, -5, 480, game.ToggleScreenShake);
            UIFactory.ActionButton(panel, "Volver [Esc]", 0, -160, 240, game.CloseSettings);
        }

        private void BuildCredits()
        {
            creditsGroup = BuildOverlay("Credits");

            RectTransform panel = BuildPanel(creditsGroup, "CreditsPanel", new Vector2(860f, 620f));
            AddTitle(panel, "CRÉDITOS", "SOBREVIVIENDO A LA CARRERA");

            Label(panel, "Body",
                "Un roguelite de acción ambientado en una universidad ficticia.\n" +
                "Cada zona representa un edificio del campus y cada jefe es un\n" +
                "profesor con un patrón de ataque distinto.\n\n" +
                "DISEÑO Y PROGRAMACIÓN  ·  PROYECTO UTESA\n" +
                "MOTOR  ·  UNITY\n" +
                "ARTE  ·  PLACEHOLDERS GENERADOS EN TIEMPO DE EJECUCIÓN\n\n" +
                "Gracias por jugar. La carrera recién empieza.",
                15, Ivory, new Vector2(0f, -10f), new Vector2(760f, 330f),
                TextAnchor.MiddleCenter);

            UIFactory.ActionButton(panel, "Volver [Esc]", 0, -248, 240, () => ShowMainMenu(MetaProgress.HasProgress));
        }

        private void BuildProfessors()
        {
            professorsGroup = BuildOverlay("Professors");

            RectTransform panel = BuildPanel(professorsGroup, "ProfessorsPanel", new Vector2(1180f, 800f));
            AddTitle(panel, "PROFESORES DEL CAMPUS", "RIVALES POR ZONA  ·  DOS FASES CADA UNO");

            for (int i = 0; i < ZoneDefinition.All.Length; i++)
            {
                ZoneDefinition zone = ZoneDefinition.All[i];
                float y = 150f - i * 84f;

                Image row = UIFactory.Image(panel, "ProfessorRow" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.9f), true);
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(1090f, 72f));

                string abilities = "";
                for (int a = 0; a < zone.Abilities.Length; a++)
                {
                    if (a > 0)
                        abilities += "  ·  ";
                    abilities += ZoneDefinition.AbilityName(zone.Abilities[a]);
                }

                Text name = Label(row.transform, "Name",
                    $"{zone.Name.ToUpperInvariant()}  ·  {zone.BossName}", 17, zone.Accent,
                    new Vector2(24f, 16f), new Vector2(1020f, 22f), TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                name.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                name.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                name.rectTransform.pivot = new Vector2(0f, 0.5f);

                Text detail = Label(row.transform, "Detail",
                    $"{zone.Subject}  ·  HABILIDADES: {abilities}", 11, Muted,
                    new Vector2(24f, -16f), new Vector2(1020f, 22f), TextAnchor.MiddleLeft);
                detail.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                detail.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                detail.rectTransform.pivot = new Vector2(0f, 0.5f);
            }

            UIFactory.ActionButton(panel, "Volver a la sala segura [Esc]", 0, -336, 360, ShowSafeRoom);
        }

        // ------------------------------------------------------------- show / hide

        public void HideAll()
        {
            SetGroup(mainGroup, false);
            SetGroup(safeGroup, false);
            SetGroup(pauseGroup, false);
            SetGroup(offerGroup, false);
            SetGroup(settingsGroup, false);
            SetGroup(creditsGroup, false);
            SetGroup(professorsGroup, false);
        }

        private static void SetGroup(CanvasGroup group, bool visible)
        {
            if (group == null)
                return;

            group.gameObject.SetActive(visible);
            group.alpha = visible ? 1f : 0f;
        }

        public void ShowMainMenu(bool hasProgress)
        {
            HideAll();
            SetGroup(mainGroup, true);

            if (mainContinueText != null)
            {
                mainContinueText.GetComponentInParent<Button>().interactable = hasProgress;
                mainContinueText.color = hasProgress ? Ivory : new Color(0.42f, 0.45f, 0.52f, 0.8f);
            }
        }

        public void ShowSafeRoom()
        {
            HideAll();
            SetGroup(safeGroup, true);
            RefreshSafeRoom();
        }

        public void ShowPause()
        {
            HideAll();
            SetGroup(pauseGroup, true);
        }

        public void ShowSettings()
        {
            HideAll();
            SetGroup(settingsGroup, true);
            RefreshSettings();
        }

        public void ShowCredits()
        {
            HideAll();
            SetGroup(creditsGroup, true);
        }

        public void ShowProfessors()
        {
            HideAll();
            SetGroup(professorsGroup, true);
        }

        public bool IsSettingsOpen => settingsGroup != null && settingsGroup.gameObject.activeSelf;
        public bool IsMainMenuOpen => mainGroup != null && mainGroup.gameObject.activeSelf;
        public bool IsSafeRoomOpen => safeGroup != null && safeGroup.gameObject.activeSelf;
        public bool IsPauseOpen => pauseGroup != null && pauseGroup.gameObject.activeSelf;
        public bool IsOfferOpen => offerGroup != null && offerGroup.gameObject.activeSelf;
        public bool IsCreditsOpen => creditsGroup != null && creditsGroup.gameObject.activeSelf;
        public bool IsProfessorsOpen => professorsGroup != null && professorsGroup.gameObject.activeSelf;

        public void ShowUpgradeChoice(List<TemporaryUpgrade> offers)
        {
            HideAll();
            SetGroup(offerGroup, true);

            for (int i = 0; i < 3; i++)
            {
                bool exists = offers != null && i < offers.Count;
                if (offerRows[i] != null)
                    offerRows[i].gameObject.SetActive(exists);
                if (!exists)
                    continue;

                TemporaryUpgrade upgrade = offers[i];
                int stacks = RunModifiers.Stacks(upgrade.Type);
                Color color = upgrade.Color;

                if (offerNames[i] != null)
                {
                    offerNames[i].text = upgrade.Name;
                    offerNames[i].color = color;
                }

                if (offerDescriptions[i] != null)
                    offerDescriptions[i].text = upgrade.Description;

                if (offerStacks[i] != null)
                    offerStacks[i].text = stacks > 0
                        ? $"ACUMULADO: {stacks}/{upgrade.MaxStacks}"
                        : $"MÁXIMO: {upgrade.MaxStacks} ACUMULACIONES";

                if (offerRows[i] != null)
                    offerRows[i].color = new Color(color.r * 0.16f, color.g * 0.16f, color.b * 0.16f, 0.95f);
            }
        }

        // ------------------------------------------------------------- refresh

        public void RefreshSafeRoom()
        {
            int coins = MetaProgress.Coins;
            if (safeCoinsText != null)
                safeCoinsText.text = $"MONEDAS DISPONIBLES: {coins}";

            if (safeStatsText != null && SaveManager.Data != null)
            {
                SaveData data = SaveManager.Data;
                string best = data.bestTime > 0f ? FormatTime(data.bestTime) : "--:--";
                safeStatsText.text =
                    $"CARRERAS {data.runsPlayed}   ·   VICTORIAS {data.victories}   ·   " +
                    $"JEFES {data.bossesDefeated}   ·   MEJOR TIEMPO {best}";
            }

            if (safePowerText != null)
            {
                safePowerText.text =
                    $"VIDA {PlayerStats.MaxHealth:0}   ·   DAÑO x{PlayerStats.DamageMultiplier:0.00}   ·   " +
                    $"DEFENSA {PlayerStats.Defense * 100f:0}%   ·   VELOCIDAD x{PlayerStats.MoveSpeedMultiplier:0.00}   ·   " +
                    $"CRÍTICO {PlayerStats.CritChance * 100f:0}%   ·   IMPULSO x{PlayerStats.DashRechargeMultiplier:0.00}   ·   " +
                    $"ESPECIAL x{PlayerStats.SpecialDamageMultiplier:0.00}";
            }

            for (int i = 0; i < MetaProgress.UpgradeCount; i++)
            {
                UpgradeType type = (UpgradeType)i;
                int level = MetaProgress.Level(type);
                int cost = MetaProgress.Cost(type);
                bool affordable = cost >= 0 && coins >= cost;

                if (upgradeNames[i] != null)
                    upgradeNames[i].color = level > 0 ? Gold : Ivory;

                if (upgradeDetails[i] != null)
                    upgradeDetails[i].text = $"{MetaProgress.Description(type)}   ·   NIVEL {level}/{MetaProgress.MaxLevel}";

                if (upgradeCosts[i] != null)
                {
                    upgradeCosts[i].text = cost < 0 ? "MÁXIMO" : $"{cost} MONEDAS";
                    upgradeCosts[i].color = cost < 0 ? Gold : (affordable ? Green : Crimson);
                }

                if (upgradeRows[i] != null)
                {
                    upgradeRows[i].color = affordable
                        ? new Color(0.075f, 0.115f, 0.11f, 0.95f)
                        : new Color(0.055f, 0.065f, 0.095f, 0.9f);
                }
            }
        }

        public void RefreshSettings()
        {
            if (soundLabel == null || shakeLabel == null)
                return;

            bool muted = game != null && game.Audio != null && game.Audio.Muted;
            bool shake = SaveManager.Data == null || SaveManager.Data.screenShake;

            soundLabel.text = $"[1] Sonido: {(muted ? "silenciado" : "activado")}";
            shakeLabel.text = $"[2] Sacudida de cámara: {(shake ? "activada" : "desactivada")}";
        }

        public void RefreshOfferStacks()
        {
            // The offer screen only updates when re-shown; kept for symmetry.
        }

        public static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int minutes = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds % 60f);
            return $"{minutes:00}:{secs:00}";
        }
    }
}
