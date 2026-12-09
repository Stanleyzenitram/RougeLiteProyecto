using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RogueLiteDemo
{
    /// <summary>
    /// Entire HUD is constructed at runtime with generated sprites. It polls the
    /// game state so it has no hard event ordering requirements.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private class FloatingNumber
        {
            public Text Text;
            public RectTransform Rect;
            public Vector2 Start;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Scale;
            public bool Active;
            public Color Color;
        }

        private static readonly Color PanelFill = new Color(0.035f, 0.043f, 0.06f, 0.86f);
        private static readonly Color PanelBorder = UIFactory.Hex("#C9A227");
        private static readonly Color Ivory = UIFactory.Hex("#E8E0D0");
        private static readonly Color Muted = UIFactory.Hex("#9AA0AE");
        private static readonly Color Gold = UIFactory.Hex("#E7C255");
        private static readonly Color Crimson = UIFactory.Hex("#E0485C");

        private GameManager game;
        private Canvas canvas;
        private RectTransform canvasRect;

        private RectTransform hpFillRect;
        private Image hpFillImage;
        private Text hpText;
        private readonly List<Image> dashPips = new List<Image>();
        private Image dashPipTemplate;

        private CanvasGroup enemyGroup;
        private RectTransform enemyFillRect;
        private Image enemyFillImage;
        private Text enemyNameText;
        private Text enemyHpText;

        private Image powerOverlay;
        private RectTransform powerIconRect;
        private Text powerTimeText;
        private Text powerStatusText;

        private Text waveText;
        private Text killsText;
        private Text coinsText;

        private CanvasGroup shopGroup;
        private Text shopCoinsText;
        private Text shopHintText;
        private Text shopTitleText;
        private readonly Text[] shopNames = new Text[MetaProgress.UpgradeCount];
        private readonly Text[] shopLevels = new Text[MetaProgress.UpgradeCount];
        private readonly Text[] shopCosts = new Text[MetaProgress.UpgradeCount];
        private readonly Image[] shopRows = new Image[MetaProgress.UpgradeCount];

        private Image damageFlash;
        private Image lowHealthVignette;
        private Image screenFlash;
        private Color screenFlashColor = Color.white;
        private float screenFlashAlpha;

        private CanvasGroup introGroup;
        private CanvasGroup deathGroup;
        private Text deathTitle;
        private Text deathSubtitle;
        private Text deathStats;
        private CanvasGroup toastGroup;
        private Text toastText;
        private Coroutine toastRoutine;

        private readonly List<FloatingNumber> numbers = new List<FloatingNumber>();
        private RectTransform numbersRoot;

        private float hpDisplay = 1f;
        private float enemyHpDisplay = 1f;
        private float enemyAlpha;
        private float damageFlashAlpha;
        private float introTime;
        private bool deathShown;
        private float deathFade;

        public static HUD Create(Transform parent)
        {
            GameObject go = new GameObject("HUD");
            go.transform.SetParent(parent, false);
            return go.AddComponent<HUD>();
        }

        public void Initialize(GameManager owner)
        {
            game = owner;
            BuildCanvas();
            BuildOverlays();
            BuildPlayerPanel();
            BuildEnemyPanel();
            BuildPowerPanel();
            BuildTopRight();
            BuildControls();
            BuildNumbers();
            BuildToast();
            BuildIntro();
            BuildDeath();
            BuildScreenFlash();
        }

        // ------------------------------------------------------------- build

        private void BuildCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasRect = go.GetComponent<RectTransform>();
        }

        private void BuildOverlays()
        {
            lowHealthVignette = UIFactory.Image(canvas.transform, "LowHealthVignette", UIFactory.Vignette,
                new Color(0.75f, 0.02f, 0.04f, 0f));
            UIFactory.Stretch(lowHealthVignette.rectTransform, 0f, 0f, 0f, 0f);

            damageFlash = UIFactory.Image(canvas.transform, "DamageFlash", UIFactory.Rounded,
                new Color(0.85f, 0.05f, 0.07f, 0f));
            UIFactory.Stretch(damageFlash.rectTransform, -20f, -20f, -20f, -20f);
        }

        private void BuildPlayerPanel()
        {
            RectTransform panel = UIFactory.Panel(canvas.transform, "PlayerPanel", new Vector2(392f, 136f),
                PanelFill, new Color(PanelBorder.r, PanelBorder.g, PanelBorder.b, 0.85f), 2f);
            UIFactory.Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -34f), new Vector2(392f, 136f));

            Image accent = UIFactory.Image(panel, "Accent", UIFactory.Rounded, new Color(Gold.r, Gold.g, Gold.b, 0.85f), true);
            UIFactory.Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(11f, -14f), new Vector2(4f, 108f));

            Text name = UIFactory.Text(panel, "Name", "ESTUDIANTE", 26, Ivory, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -8f), new Vector2(280f, 32f));

            Text subtitle = UIFactory.Text(panel, "Subtitle", "INGENIERÍA EN SISTEMAS", 11, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -38f), new Vector2(280f, 16f));

            UIFactory.Bar(panel, "HealthBar", new Vector2(348f, 24f),
                new Color(0.015f, 0.018f, 0.026f, 0.9f), UIFactory.Hex("#C33A4B"), out hpFillRect);
            RectTransform barRect = hpFillRect.parent.GetComponent<RectTransform>();
            UIFactory.Place(barRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -56f), new Vector2(348f, 24f));
            hpFillImage = hpFillRect.parent.GetComponent<Image>();

            hpText = UIFactory.Text(hpFillRect.parent, "HpText", "100 / 100", 13, Ivory, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Stretch(hpText.rectTransform, 0f, 0f, 0f, 0f);

            Text dashLabel = UIFactory.Text(panel, "DashLabel", "IMPULSO", 10, Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(dashLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -90f), new Vector2(100f, 20f));

            dashPipTemplate = UIFactory.Image(panel, "DashPip0", UIFactory.Diamond, Gold);
            UIFactory.Place(dashPipTemplate.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -88f), new Vector2(19f, 19f));
            dashPips.Add(dashPipTemplate);

            for (int i = 1; i < 4; i++)
            {
                Image pip = UIFactory.Image(panel, "DashPip" + i, UIFactory.Diamond, Gold);
                UIFactory.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(116f + i * 24f, -88f), new Vector2(19f, 19f));
                dashPips.Add(pip);
            }

            Text hint = UIFactory.Text(panel, "DashHint", "ESPACIO", 9, new Color(0.6f, 0.63f, 0.7f, 0.8f), TextAnchor.MiddleLeft);
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(222f, -90f), new Vector2(100f, 20f));
        }

        private void BuildEnemyPanel()
        {
            RectTransform panel = UIFactory.Panel(canvas.transform, "EnemyPanel", new Vector2(540f, 68f),
                PanelFill, new Color(PanelBorder.r, PanelBorder.g, PanelBorder.b, 0.6f), 1.5f);
            UIFactory.Place(panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(540f, 68f));
            enemyGroup = panel.gameObject.AddComponent<CanvasGroup>();
            enemyGroup.alpha = 0f;

            Text name = UIFactory.Text(panel, "EnemyName", "ESPECTRO ERRANTE", 18, new Color(1f, 0.78f, 0.55f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(500f, 24f));
            enemyNameText = name;

            enemyHpText = UIFactory.Text(panel, "EnemyHp", "180", 11, Muted, TextAnchor.MiddleRight);
            UIFactory.Place(enemyHpText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(80f, 18f));

            UIFactory.Bar(panel, "EnemyHealthBar", new Vector2(500f, 10f),
                new Color(0.015f, 0.018f, 0.026f, 0.9f), UIFactory.Hex("#E76A32"), out enemyFillRect);
            RectTransform barRect = enemyFillRect.parent.GetComponent<RectTransform>();
            UIFactory.Place(barRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(500f, 10f));
            enemyFillImage = enemyFillRect.GetComponent<Image>();
        }

        private void BuildPowerPanel()
        {
            RectTransform panel = UIFactory.Panel(canvas.transform, "PowerPanel", new Vector2(188f, 194f),
                PanelFill, new Color(PanelBorder.r, PanelBorder.g, PanelBorder.b, 0.85f), 2f);
            UIFactory.Place(panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 32f), new Vector2(188f, 194f));

            Text label = UIFactory.Text(panel, "PowerLabel", "PODER", 10, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(120f, 16f));

            Image ring = UIFactory.Image(panel, "PowerRing", UIFactory.Circle, new Color(Gold.r, Gold.g, Gold.b, 0.9f));
            UIFactory.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(116f, 116f));

            Image inner = UIFactory.Image(panel, "PowerInner", UIFactory.Circle, new Color(0.02f, 0.025f, 0.04f, 0.95f));
            UIFactory.Place(inner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(104f, 104f));

            Image icon = UIFactory.Image(panel, "PowerIcon", UIFactory.Bolt, Gold);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(44f, 44f));
            icon.preserveAspect = true;
            powerIconRect = icon.rectTransform;

            powerOverlay = UIFactory.Image(panel, "PowerCooldown", UIFactory.Circle, new Color(0f, 0f, 0f, 0.72f));
            UIFactory.Place(powerOverlay.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(104f, 104f));
            powerOverlay.type = Image.Type.Filled;
            powerOverlay.fillMethod = Image.FillMethod.Radial360;
            powerOverlay.fillOrigin = 2;
            powerOverlay.fillClockwise = true;
            powerOverlay.fillAmount = 0f;

            powerTimeText = UIFactory.Text(panel, "PowerTime", "", 20, Ivory, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(powerTimeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -79f), new Vector2(90f, 30f));

            powerStatusText = UIFactory.Text(panel, "PowerStatus", "CASTIGO", 13, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(powerStatusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(160f, 18f));

            Text key = UIFactory.Text(panel, "PowerKey", "E  ·  CLIC DERECHO", 9, Muted, TextAnchor.MiddleCenter);
            UIFactory.Place(key.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(160f, 16f));
        }

        private void BuildTopRight()
        {
            waveText = UIFactory.Text(canvas.transform, "WaveText", "ZONA 01 / 05", 22, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UIFactory.Place(waveText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-38f, -26f), new Vector2(620f, 30f));

            killsText = UIFactory.Text(canvas.transform, "KillsText", "VÍCTIMAS 00  ·  OBJETIVO 0/3", 11, Muted, TextAnchor.MiddleRight);
            UIFactory.Place(killsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-38f, -54f), new Vector2(620f, 18f));

            coinsText = UIFactory.Text(canvas.transform, "CoinsText", "MONEDAS 000", 12, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UIFactory.Place(coinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-38f, -76f), new Vector2(620f, 18f));

            Image line = UIFactory.Image(canvas.transform, "WaveLine", UIFactory.Rounded, new Color(Gold.r, Gold.g, Gold.b, 0.65f), true);
            UIFactory.Place(line.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-38f, -98f), new Vector2(180f, 2f));
        }

        private void BuildControls()
        {
            string text =
                "<color=#E7C255>WASD / FLECHAS</color> Mover     " +
                "<color=#E7C255>CLIC IZQ / J</color> Atacar     " +
                "<color=#E7C255>ESPACIO / SHIFT</color> Esquivar     " +
                "<color=#E7C255>E / CLIC DER</color> Poder\n" +
                "<color=#9AA0AE>ESC / P</color> Pausa     <color=#9AA0AE>M</color> Sonido     " +
                "<color=#9AA0AE>R</color> Reiniciar     " +
                "Sala de mejoras: <color=#E7C255>1-7</color> comprar";

            Text controls = UIFactory.Text(canvas.transform, "Controls", text, 11,
                new Color(0.64f, 0.67f, 0.74f), TextAnchor.LowerLeft);
            UIFactory.Place(controls.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 26f), new Vector2(1200f, 44f));
        }

        private void BuildNumbers()
        {
            numbersRoot = UIFactory.Rect(canvas.transform, "DamageNumbers");
            UIFactory.Stretch(numbersRoot, 0f, 0f, 0f, 0f);

            for (int i = 0; i < 24; i++)
            {
                Text text = UIFactory.Text(numbersRoot, "Number" + i, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                text.rectTransform.sizeDelta = new Vector2(180f, 44f);
                text.gameObject.SetActive(false);
                numbers.Add(new FloatingNumber { Text = text, Rect = text.rectTransform });
            }
        }

        private void BuildToast()
        {
            GameObject go = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UIFactory.Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(900f, 36f));
            toastGroup = go.GetComponent<CanvasGroup>();
            toastGroup.alpha = 0f;

            toastText = UIFactory.Text(go.transform, "ToastText", "", 18, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Stretch(toastText.rectTransform, 0f, 0f, 0f, 0f);
        }

        private void BuildIntro()
        {
            GameObject go = new GameObject("Intro", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UIFactory.Stretch(rt, 0f, 0f, 0f, 0f);
            introGroup = go.GetComponent<CanvasGroup>();
            introGroup.alpha = 1f;

            Image backdrop = UIFactory.Image(go.transform, "IntroBackdrop", UIFactory.Rounded,
                new Color(0.01f, 0.015f, 0.025f, 0.35f));
            UIFactory.Place(backdrop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(900f, 300f));

            Text title = UIFactory.Text(go.transform, "Title", "SOBREVIVIENDO A LA CARRERA", 46, Ivory, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(1200f, 78f));

            Image line = UIFactory.Image(go.transform, "Line", UIFactory.Rounded, new Color(Gold.r, Gold.g, Gold.b, 0.9f), true);
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(320f, 2f));

            Text subtitle = UIFactory.Text(go.transform, "Subtitle", "UTESA  ·  INGENIERÍA EN SISTEMAS COMPUTACIONALES", 14,
                Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 22f));

            Text hint = UIFactory.Text(go.transform, "Hint",
                "Cruza las 5 zonas del campus, derrota a los profesores\ny gasta las monedas en mejoras permanentes.",
                13, Muted, TextAnchor.MiddleCenter);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(900f, 46f));
        }

        private void BuildDeath()
        {
            GameObject go = new GameObject("RunEnd", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UIFactory.Stretch(rt, 0f, 0f, 0f, 0f);
            deathGroup = go.GetComponent<CanvasGroup>();
            deathGroup.alpha = 0f;
            go.SetActive(false);

            Image black = UIFactory.Image(go.transform, "Black", UIFactory.Rounded, new Color(0.008f, 0.01f, 0.018f, 0.86f));
            UIFactory.Stretch(black.rectTransform, -10f, -10f, -10f, -10f);

            Image red = UIFactory.Image(go.transform, "RedVignette", UIFactory.Vignette, new Color(0.55f, 0.02f, 0.04f, 0.45f));
            UIFactory.Stretch(red.rectTransform, 0f, 0f, 0f, 0f);

            deathTitle = UIFactory.Text(go.transform, "DeathTitle", "HAS CAÍDO", 62, Crimson, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(deathTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 385f), new Vector2(1200f, 80f));

            deathSubtitle = UIFactory.Text(go.transform, "DeathSubtitle", "", 15, Ivory, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(deathSubtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1100f, 24f));

            deathStats = UIFactory.Text(go.transform, "DeathStats", "", 13, Muted, TextAnchor.MiddleCenter);
            UIFactory.Place(deathStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 298f), new Vector2(1100f, 22f));

            RectTransform panel = UIFactory.Panel(go.transform, "ShopPanel", new Vector2(940f, 700f),
                PanelFill, new Color(PanelBorder.r, PanelBorder.g, PanelBorder.b, 0.9f), 2f);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(940f, 700f));
            shopGroup = panel.gameObject.AddComponent<CanvasGroup>();

            shopTitleText = UIFactory.Text(panel, "ShopTitle", "SALA DE MEJORAS", 24, Gold,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Place(shopTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -12f), new Vector2(420f, 30f));

            shopCoinsText = UIFactory.Text(panel, "ShopCoins", "MONEDAS DISPONIBLES: 0", 14, Ivory,
                TextAnchor.MiddleRight, FontStyle.Bold);
            UIFactory.Place(shopCoinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -16f), new Vector2(420f, 24f));

            for (int i = 0; i < MetaProgress.UpgradeCount; i++)
            {
                float y = -52f - i * 60f;

                Image row = UIFactory.Image(panel, "ShopRow" + i, UIFactory.Rounded,
                    new Color(0.055f, 0.065f, 0.095f, 0.9f), true);
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(880f, 50f));
                shopRows[i] = row;
                UpgradeType type = (UpgradeType)i;
                UIFactory.MakeButton(row, () => game.TryBuy(type));

                Image badge = UIFactory.Image(row.transform, "Key", UIFactory.Rounded,
                    new Color(Gold.r, Gold.g, Gold.b, 0.9f), true);
                UIFactory.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(14f, 0f), new Vector2(30f, 30f));

                Text key = UIFactory.Text(badge.transform, "KeyText", (i + 1).ToString(), 15,
                    new Color(0.06f, 0.05f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIFactory.Stretch(key.rectTransform, 0f, 0f, 0f, 0f);

                shopNames[i] = UIFactory.Text(row.transform, "Name", MetaProgress.Name((UpgradeType)i), 15, Ivory,
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                UIFactory.Place(shopNames[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(58f, -4f), new Vector2(280f, 20f));

                Text description = UIFactory.Text(row.transform, "Description",
                    MetaProgress.Description((UpgradeType)i), 9, Muted, TextAnchor.MiddleLeft);
                UIFactory.Place(description.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(58f, -25f), new Vector2(380f, 15f));

                shopLevels[i] = UIFactory.Text(row.transform, "Level", "NIVEL 0/5", 12, Muted,
                    TextAnchor.MiddleRight, FontStyle.Bold);
                UIFactory.Place(shopLevels[i].rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-210f, -8f), new Vector2(170f, 22f));

                shopCosts[i] = UIFactory.Text(row.transform, "Cost", "0 MONEDAS", 13, Gold,
                    TextAnchor.MiddleRight, FontStyle.Bold);
                UIFactory.Place(shopCosts[i].rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-22f, -8f), new Vector2(180f, 22f));
            }

            UIFactory.ActionButton(panel, "Volver a la sala segura [Enter]", 0, -245, 400, game.EnterSafeRoom);
            shopHintText = UIFactory.Text(panel, "ShopHint",
                "PULSA 1-7 PARA COMPRAR  ·  R / ENTER PARA SALIR", 11, Muted,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Place(shopHintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(900f, 18f));
        }

        private void BuildScreenFlash()
        {
            screenFlash = UIFactory.Image(canvas.transform, "ScreenFlash", null, new Color(1f, 1f, 1f, 0f));
            UIFactory.Stretch(screenFlash.rectTransform, 0f, 0f, 0f, 0f);
        }

        // ------------------------------------------------------------- runtime

        private void Update()
        {
            if (game == null)
                return;

            UpdateNumbers(Time.unscaledDeltaTime);
            UpdateIntro(Time.unscaledDeltaTime);
            UpdateDeath(Time.unscaledDeltaTime);

            PlayerController player = game.Player;
            if (player == null)
                return;

            float dt = Time.deltaTime;

            float hpTarget = player.Health != null ? player.Health.Normalized : 0f;
            hpDisplay = Mathf.Lerp(hpDisplay, hpTarget, 1f - Mathf.Exp(-13f * dt));
            if (hpFillRect != null)
                hpFillRect.anchorMax = new Vector2(Mathf.Max(0.015f, hpDisplay), 1f);
            if (hpFillImage != null)
                hpFillImage.color = Color.Lerp(UIFactory.Hex("#8E2030"), UIFactory.Hex("#D84155"), Mathf.InverseLerp(0.05f, 0.6f, hpDisplay));
            if (hpText != null && player.Health != null)
                hpText.text = $"{Mathf.CeilToInt(player.Health.Current)} / {Mathf.RoundToInt(player.Health.Max)}";

            for (int i = 0; i < dashPips.Count; i++)
            {
                bool charged = i < player.DashCharges;
                float alpha = charged ? 1f : 0.18f;
                if (!charged && i == player.DashCharges)
                    alpha = 0.2f + 0.72f * player.DashRecharge01;
                Color c = Color.Lerp(new Color(0.22f, 0.2f, 0.14f, alpha), new Color(Gold.r, Gold.g, Gold.b, alpha), charged ? 1f : 0.35f);
                dashPips[i].color = c;
                float scale = charged ? 1f : 0.84f;
                dashPips[i].rectTransform.localScale = Vector3.one * scale;
            }

            Health activeHealth = game.ActiveEnemyHealth;
            bool showEnemy = activeHealth != null && !activeHealth.IsDead;
            enemyAlpha = Mathf.MoveTowards(enemyAlpha, showEnemy ? 1f : 0f, dt * 5f);
            if (enemyGroup != null)
                enemyGroup.alpha = enemyAlpha;

            if (showEnemy)
            {
                bool boss = game.ActiveEnemyIsBoss;
                if (enemyNameText != null)
                {
                    enemyNameText.text = game.ActiveEnemyName;
                    ZoneDefinition zone = game.CurrentZone;
                    enemyNameText.color = boss
                        ? (zone != null ? zone.Accent : Gold)
                        : new Color(1f, 0.78f, 0.55f);
                }

                if (enemyFillImage != null)
                    enemyFillImage.color = boss ? UIFactory.Hex("#D84155") : UIFactory.Hex("#E76A32");

                enemyHpDisplay = Mathf.Lerp(enemyHpDisplay, activeHealth.Normalized, 1f - Mathf.Exp(-13f * dt));
                if (enemyFillRect != null)
                    enemyFillRect.anchorMax = new Vector2(Mathf.Max(0.012f, enemyHpDisplay), 1f);
                if (enemyHpText != null)
                    enemyHpText.text = $"{Mathf.CeilToInt(activeHealth.Current)} / {Mathf.RoundToInt(activeHealth.Max)}";
            }
            else
            {
                enemyHpDisplay = 1f;
            }

            float cooldown = player.PowerCooldown;
            float maxCooldown = PlayerController.PowerCooldownMax;
            bool ready = cooldown <= 0.001f;
            if (powerOverlay != null)
                powerOverlay.fillAmount = Mathf.Clamp01(cooldown / maxCooldown);
            if (powerTimeText != null)
                powerTimeText.text = ready ? string.Empty :
                    (cooldown >= 3f ? Mathf.CeilToInt(cooldown).ToString() : cooldown.ToString("0.0"));
            if (powerStatusText != null)
            {
                powerStatusText.text = ready ? "CASTIGO" : "RECARGANDO";
                powerStatusText.color = ready ? Gold : Muted;
            }
            if (powerIconRect != null)
            {
                float pulse = ready ? 1f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.035f : 0.9f;
                powerIconRect.localScale = Vector3.one * pulse;
            }

            ZoneDefinition currentZone = game.CurrentZone;
            if (waveText != null)
            {
                waveText.text = currentZone == null
                    ? "PREPARANDO CARRERA"
                    : $"ZONA {game.ZoneIndex + 1:00} / {game.ZoneCount:00}  ·  {currentZone.ShortName}";
            }

            if (killsText != null)
            {
                if (game.Phase == RunPhase.Boss)
                    killsText.text = $"JEFE  ·  {game.ActiveEnemyName}";
                else if (game.Phase == RunPhase.Clear)
                    killsText.text = "ZONA SUPERADA";
                else
                    killsText.text = $"VÍCTIMAS {game.Kills:00}  ·  OBJETIVO {game.ZoneKills}/{game.ZoneQuota}";
            }

            if (coinsText != null)
                coinsText.text = $"MONEDAS {MetaProgress.Coins:000}  ·  ESTA CARRERA +{game.CoinsEarned}";

            if (lowHealthVignette != null)
            {
                float low = Mathf.InverseLerp(0.38f, 0.05f, hpTarget);
                float pulse = 0.75f + Mathf.Sin(Time.unscaledTime * 5.5f) * 0.25f;
                lowHealthVignette.color = new Color(0.72f, 0.02f, 0.04f, low * pulse * 0.5f);
            }

            damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.unscaledDeltaTime * 3.2f);
            if (damageFlash != null)
                damageFlash.color = new Color(0.85f, 0.05f, 0.07f, damageFlashAlpha * 0.4f);

            screenFlashAlpha = Mathf.MoveTowards(screenFlashAlpha, 0f, Time.unscaledDeltaTime * 4.2f);
            if (screenFlash != null)
            {
                Color c = screenFlashColor;
                c.a = screenFlashAlpha * 0.6f;
                screenFlash.color = c;
            }
        }

        private void UpdateIntro(float dt)
        {
            if (introGroup == null)
                return;

            introTime += dt;
            if (introTime < 2.6f)
                return;

            float alpha = 1f - Mathf.Clamp01((introTime - 2.6f) / 0.8f);
            introGroup.alpha = alpha;
            if (alpha <= 0f)
                introGroup.gameObject.SetActive(false);
        }

        private void UpdateDeath(float dt)
        {
            if (!deathShown || deathGroup == null)
                return;

            deathFade = Mathf.MoveTowards(deathFade, 1f, dt * 1.6f);
            deathGroup.alpha = deathFade;
        }

        private void UpdateNumbers(float dt)
        {
            for (int i = 0; i < numbers.Count; i++)
            {
                FloatingNumber number = numbers[i];
                if (!number.Active)
                    continue;

                number.Age += dt;
                float t = number.Age / number.Life;
                if (t >= 1f)
                {
                    number.Active = false;
                    number.Text.gameObject.SetActive(false);
                    continue;
                }

                Vector2 position = number.Start + number.Velocity * number.Age +
                                   new Vector2(0f, -110f * number.Age * number.Age);
                number.Rect.anchoredPosition = position;

                float scale = number.Scale * (1f + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.18f);
                number.Rect.localScale = new Vector3(scale, scale, 1f);

                Color c = number.Color;
                c.a = 1f - t * t;
                number.Text.color = c;
            }
        }

        public void ShowDamage(Vector3 worldPosition, float amount, bool heavy = false, bool playerDamage = false)
        {
            Color color;
            if (playerDamage)
                color = UIFactory.Hex("#FF6B72");
            else if (heavy)
                color = UIFactory.Hex("#FFD45C");
            else
                color = UIFactory.Hex("#FBEFD8");

            ShowFloatingText(worldPosition, Mathf.RoundToInt(amount).ToString(), color,
                heavy ? 30 : 25, heavy ? 1.45f : 1f, heavy ? 0.95f : 0.8f);
        }

        public void ShowCoinGain(Vector3 worldPosition, int amount)
        {
            ShowFloatingText(worldPosition, "+" + amount, UIFactory.Hex("#FFD45C"), 20, 1f, 1.1f);
        }

        private void ShowFloatingText(Vector3 worldPosition, string content, Color color,
            int fontSize, float scale, float life)
        {
            if (numbers.Count == 0)
                return;

            Camera cam = game != null && game.CameraRig != null ? game.CameraRig.Cam : Camera.main;
            if (cam == null)
                return;

            Vector3 screen = cam.WorldToScreenPoint(worldPosition + Vector3.up * 0.2f);
            if (screen.z < 0f)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
                return;

            FloatingNumber number = null;
            for (int i = 0; i < numbers.Count; i++)
            {
                if (!numbers[i].Active)
                {
                    number = numbers[i];
                    break;
                }
            }

            if (number == null)
            {
                number = numbers[0];
                for (int i = 1; i < numbers.Count; i++)
                    if (numbers[i].Age > number.Age)
                        number = numbers[i];
            }

            number.Active = true;
            number.Age = 0f;
            number.Life = life;
            number.Scale = scale;
            number.Start = local + new Vector2(Random.Range(-14f, 14f), Random.Range(-4f, 10f));
            number.Velocity = new Vector2(Random.Range(-28f, 28f), Random.Range(105f, 140f));
            number.Color = color;

            number.Text.text = content;
            number.Text.fontSize = fontSize;
            number.Text.gameObject.SetActive(true);
            number.Rect.anchoredPosition = number.Start;
        }

        public void FlashDamage(float strength)
        {
            damageFlashAlpha = Mathf.Max(damageFlashAlpha, Mathf.Clamp01(strength));
        }

        public void FlashScreen(Color color, float strength)
        {
            if (strength <= 0f)
                return;

            screenFlashColor = color;
            screenFlashAlpha = Mathf.Max(screenFlashAlpha, Mathf.Clamp01(strength));
        }

        public void ResetRun(bool showIntro = false)
        {
            deathShown = false;
            deathFade = 0f;
            if (deathGroup != null)
            {
                deathGroup.alpha = 0f;
                deathGroup.gameObject.SetActive(false);
            }

            damageFlashAlpha = 0f;
            screenFlashAlpha = 0f;
            hpDisplay = 1f;
            enemyHpDisplay = 1f;
            enemyAlpha = 0f;

            for (int i = 0; i < numbers.Count; i++)
            {
                numbers[i].Active = false;
                if (numbers[i].Text != null)
                    numbers[i].Text.gameObject.SetActive(false);
            }

            if (toastRoutine != null)
            {
                StopCoroutine(toastRoutine);
                toastRoutine = null;
            }

            if (toastGroup != null)
                toastGroup.alpha = 0f;

            if (introGroup != null)
            {
                introTime = showIntro ? 0f : 99f;
                introGroup.alpha = showIntro ? 1f : 0f;
                introGroup.gameObject.SetActive(showIntro);
            }
        }

        public void ShowToast(string message, float duration = 2f, Color? color = null)
        {
            if (toastText == null)
                return;

            toastText.text = message;
            toastText.color = color ?? Gold;

            if (toastRoutine != null)
                StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(duration));
        }

        private IEnumerator ToastRoutine(float duration)
        {
            if (toastGroup != null)
            {
                toastGroup.alpha = 0f;
                float t = 0f;
                while (t < 0.18f)
                {
                    t += Time.unscaledDeltaTime;
                    toastGroup.alpha = Mathf.Clamp01(t / 0.18f);
                    yield return null;
                }
                toastGroup.alpha = 1f;
            }

            yield return new WaitForSecondsRealtime(duration);

            float fade = 0f;
            while (fade < 0.35f)
            {
                fade += Time.unscaledDeltaTime;
                if (toastGroup != null)
                    toastGroup.alpha = 1f - Mathf.Clamp01(fade / 0.35f);
                yield return null;
            }

            if (toastGroup != null)
                toastGroup.alpha = 0f;
        }

        public void ShowZoneBanner(ZoneDefinition zone, int index, int count)
        {
            if (zone == null)
                return;

            ShowToast($"ZONA {index + 1}/{count}  ·  {zone.Name}", 2.5f, zone.Accent);
        }

        public void ShowBossBanner(ZoneDefinition zone)
        {
            if (zone == null)
                return;

            ShowToast($"JEFE  ·  {zone.BossName}  ·  {zone.Subject}", 2.8f, zone.Accent);
        }

        public void ShowRunEnd(bool victory)
        {
            if (deathShown || deathGroup == null)
                return;

            deathShown = true;
            deathFade = 0f;
            deathGroup.gameObject.SetActive(true);
            deathGroup.alpha = 0f;

            ZoneDefinition zone = game != null ? game.CurrentZone : null;
            int zoneNumber = game != null ? game.ZoneIndex + 1 : 0;
            int zoneCount = game != null ? game.ZoneCount : 0;

            if (deathTitle != null)
            {
                deathTitle.text = victory ? "CARRERA COMPLETADA" : "HAS CAÍDO";
                deathTitle.color = victory ? Gold : Crimson;
            }

            if (deathSubtitle != null)
            {
                deathSubtitle.text = victory
                    ? "TODAS LAS ZONAS DEL CAMPUS SUPERADAS"
                    : $"CAÍDO EN {zone?.Name ?? "EL CAMPUS"}  ·  ZONA {zoneNumber}/{zoneCount}";
            }

            if (deathStats != null && game != null)
            {
                string best = SaveManager.Data != null ? MenuUI.FormatTime(game.RunTime) : "--:--";
                deathStats.text =
                    $"TIEMPO {best}     ·     VÍCTIMAS {game.Kills:00}     ·     " +
                    $"JEFES {game.BossesDefeated}/{game.ZoneCount}     ·     " +
                    $"ZONA {zoneNumber}/{zoneCount}     ·     MONEDAS +{game.CoinsEarned}";
            }

            if (shopTitleText != null)
                shopTitleText.text = victory ? "SALA DE MEJORAS  ·  RECOMPENSA" : "SALA DE MEJORAS";

            if (shopHintText != null)
            {
                shopHintText.text = victory
                    ? "PULSA 1-7 PARA COMPRAR  ·  R / ENTER PARA VOLVER A LA SALA SEGURA"
                    : "PULSA 1-7 PARA COMPRAR  ·  R / ENTER PARA VOLVER A LA SALA SEGURA";
            }

            RefreshShop();

            if (shopGroup != null)
                shopGroup.alpha = 1f;
        }

        public void RefreshShop()
        {
            int coins = MetaProgress.Coins;
            if (shopCoinsText != null)
                shopCoinsText.text = $"MONEDAS DISPONIBLES: {coins}";

            for (int i = 0; i < MetaProgress.UpgradeCount; i++)
            {
                UpgradeType type = (UpgradeType)i;
                int level = MetaProgress.Level(type);

                if (shopLevels[i] != null)
                    shopLevels[i].text = $"NIVEL {level}/{MetaProgress.MaxLevel}";

                int cost = MetaProgress.Cost(type);
                bool affordable = cost >= 0 && coins >= cost;

                if (shopCosts[i] != null)
                {
                    shopCosts[i].text = cost < 0 ? "MÁXIMO" : $"{cost} MONEDAS";
                    shopCosts[i].color = cost < 0
                        ? Gold
                        : (affordable ? UIFactory.Hex("#7DFFB2") : UIFactory.Hex("#E0485C"));
                }

                if (shopLevels[i] != null)
                    shopLevels[i].color = level > 0 ? Gold : Muted;

                if (shopRows[i] != null)
                {
                    shopRows[i].color = affordable
                        ? new Color(0.075f, 0.115f, 0.11f, 0.95f)
                        : new Color(0.055f, 0.065f, 0.095f, 0.9f);
                }
            }
        }
    }
}
