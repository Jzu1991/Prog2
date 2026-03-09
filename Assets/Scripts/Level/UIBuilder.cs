using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UIBuilder - Construye toda la interfaz de usuario en tiempo de ejecución.
/// Crea Canvas, paneles, textos, barras de vida y botones sin prefabs.
/// </summary>
public static class UIBuilder
{
    // Colores de UI
    private static readonly Color PanelBG     = new Color(0.05f, 0.05f, 0.12f, 0.92f);
    private static readonly Color AccentBlue  = new Color(0.15f, 0.40f, 0.90f);
    private static readonly Color AccentGreen = new Color(0.10f, 0.75f, 0.40f);
    private static readonly Color AccentRed   = new Color(0.85f, 0.15f, 0.15f);
    private static readonly Color AccentGold  = new Color(1.00f, 0.80f, 0.10f);
    private static readonly Color TextWhite   = new Color(0.95f, 0.95f, 0.95f);
    private static readonly Color TextGray    = new Color(0.70f, 0.70f, 0.70f);

    public static void Build()
    {
        // Canvas principal (Screen Space Overlay)
        Canvas canvas = CreateCanvas("MainCanvas");
        GameObject canvasGO = canvas.gameObject;

        // ── HUD (activo durante el juego) ─────────────────────────────────────
        GameObject hudPanel = CreatePanel(canvasGO.transform, "HUD_Panel",
            new Color(0,0,0,0), // transparente
            new Vector2(0f, 0f), new Vector2(1f, 1f));

        BuildHUD(hudPanel.transform);

        // ── Menú Principal ────────────────────────────────────────────────────
        GameObject mainMenuPanel = CreatePanel(canvasGO.transform, "MainMenu_Panel",
            PanelBG, Vector2.zero, Vector2.one);
        BuildMainMenu(mainMenuPanel.transform);

        // ── Pausa ─────────────────────────────────────────────────────────────
        GameObject pausePanel = CreatePanel(canvasGO.transform, "Pause_Panel",
            new Color(0f, 0f, 0f, 0.75f), Vector2.zero, Vector2.one);
        BuildPauseMenu(pausePanel.transform);
        pausePanel.SetActive(false);

        // ── Game Over ─────────────────────────────────────────────────────────
        GameObject gameOverPanel = CreatePanel(canvasGO.transform, "GameOver_Panel",
            PanelBG, Vector2.zero, Vector2.one);
        BuildGameOver(gameOverPanel.transform);
        gameOverPanel.SetActive(false);

        // ── Victoria ──────────────────────────────────────────────────────────
        GameObject victoryPanel = CreatePanel(canvasGO.transform, "Victory_Panel",
            PanelBG, Vector2.zero, Vector2.one);
        BuildVictory(victoryPanel.transform);
        victoryPanel.SetActive(false);

        // ── Prefab de texto flotante ──────────────────────────────────────────
        GameObject floatTextPrefab = CreateFloatingTextPrefab();
        floatTextPrefab.SetActive(false);

        // ── Registrar referencias en UIManager ────────────────────────────────
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetupReferences(
                hudPanel.transform.Find("HealthSection/HealthBar")?.GetComponent<Slider>(),
                hudPanel.transform.Find("HealthSection/HealthText")?.GetComponent<TextMeshProUGUI>(),
                hudPanel.transform.Find("HealthSection/HealthBar/Fill Area/Fill")?.GetComponent<Image>(),
                hudPanel.transform.Find("ScoreText")?.GetComponent<TextMeshProUGUI>(),
                hudPanel.transform.Find("CoinsText")?.GetComponent<TextMeshProUGUI>(),
                hudPanel.transform.Find("EnemiesText")?.GetComponent<TextMeshProUGUI>(),
                floatTextPrefab,
                canvas,
                hudPanel,
                mainMenuPanel,
                pausePanel,
                gameOverPanel,
                victoryPanel,
                gameOverPanel.transform.Find("ScoreText")?.GetComponent<TextMeshProUGUI>(),
                gameOverPanel.transform.Find("CoinsText")?.GetComponent<TextMeshProUGUI>(),
                victoryPanel.transform.Find("ScoreText")?.GetComponent<TextMeshProUGUI>(),
                victoryPanel.transform.Find("TimeText")?.GetComponent<TextMeshProUGUI>(),
                victoryPanel.transform.Find("CoinsText")?.GetComponent<TextMeshProUGUI>()
            );
        }
    }

    // ── HUD ───────────────────────────────────────────────────────────────────
    private static void BuildHUD(Transform parent)
    {
        // ─ Sección de vida (esquina superior izquierda) ─
        GameObject healthSection = CreateAnchoredPanel(parent, "HealthSection",
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(10f, -10f), new Vector2(260f, 65f));
        healthSection.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        RoundCorners(healthSection);

        // Icono de vida
        GameObject heartIcon = new GameObject("HeartIcon");
        heartIcon.transform.SetParent(healthSection.transform, false);
        RectTransform heartRT = heartIcon.AddComponent<RectTransform>();
        heartRT.anchorMin = heartRT.anchorMax = new Vector2(0f, 0.5f);
        heartRT.pivot = new Vector2(0f, 0.5f);
        heartRT.anchoredPosition = new Vector2(8f, 0f);
        heartRT.sizeDelta = new Vector2(28f, 28f);
        Image heartImg = heartIcon.AddComponent<Image>();
        // Corazón usando color rojo (ícono simplificado)
        heartImg.color = AccentRed;

        // Texto "HP"
        GameObject hpLabel = CreateText(healthSection.transform, "HPLabel", "HP",
            new Vector2(10f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(40f, 30f), 16, AccentRed, FontStyles.Bold);

        // Barra de vida
        GameObject healthBar = CreateHealthBar(healthSection.transform);
        RectTransform hbRT = healthBar.GetComponent<RectTransform>();
        hbRT.anchorMin = new Vector2(0f, 0.5f);
        hbRT.anchorMax = new Vector2(1f, 0.5f);
        hbRT.pivot = new Vector2(0.5f, 0.5f);
        hbRT.anchoredPosition = new Vector2(5f, -14f);
        hbRT.sizeDelta = new Vector2(-20f, 16f);
        healthBar.name = "HealthBar";

        // Texto de vida numérica
        GameObject healthText = CreateText(healthSection.transform, "HealthText", "100 / 100",
            new Vector2(5f, 16f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(240f, 22f), 13, TextWhite);

        // ─ Puntuación (esquina superior derecha) ─
        GameObject scoreObj = CreateAnchoredPanel(parent, "ScoreSection",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-10f, -10f), new Vector2(200f, 45f));
        scoreObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        RoundCorners(scoreObj);

        // Ajustar pivot
        scoreObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        CreateText(scoreObj.transform, "ScoreText", "Puntos: 0",
            Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(190f, 38f), 18, AccentGold, FontStyles.Bold);

        // ─ Monedas ─
        GameObject coinsObj = CreateAnchoredPanel(parent, "CoinsSection",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-10f, -65f), new Vector2(180f, 38f));
        coinsObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.50f);
        coinsObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        CreateText(coinsObj.transform, "CoinsText", "Monedas: 0",
            Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(170f, 32f), 15, AccentGold);

        // ─ Contador de enemigos ─
        GameObject enemiesObj = CreateAnchoredPanel(parent, "EnemiesSection",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-10f, -113f), new Vector2(180f, 38f));
        enemiesObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.50f);
        enemiesObj.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);

        CreateText(enemiesObj.transform, "EnemiesText", "Enemigos: 0/0",
            Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(170f, 32f), 15, AccentRed);

        // ─ Botón de pausa ─
        GameObject pauseBtn = CreateButton(parent, "PauseBtn", "II",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -10f), new Vector2(50f, 40f),
            new Color(0f, 0f, 0f, 0.6f), TextWhite, 18);
        pauseBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnPauseButton());
    }

    // ── Barra de vida ─────────────────────────────────────────────────────────
    private static GameObject CreateHealthBar(Transform parent)
    {
        GameObject sliderGO = new GameObject("HealthBar");
        sliderGO.transform.SetParent(parent, false);
        RectTransform sliderRT = sliderGO.AddComponent<RectTransform>();

        Slider slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        // Background
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderGO.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGO.transform, false);
        RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
        fillAreaRT.anchorMin = Vector2.zero; fillAreaRT.anchorMax = Vector2.one;
        fillAreaRT.offsetMin = new Vector2(3f, 3f);
        fillAreaRT.offsetMax = new Vector2(-3f, -3f);

        // Fill
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = new Vector2(1f, 1f);
        fillRT.sizeDelta = Vector2.zero;
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = AccentGreen;

        slider.fillRect = fillRT;
        return sliderGO;
    }

    // ── Menú Principal ────────────────────────────────────────────────────────
    private static void BuildMainMenu(Transform parent)
    {
        // Fondo decorativo con degradado
        CreateText(parent, "GameTitle", "METAL CODE",
            new Vector2(0f, 120f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(600f, 90f), 64, AccentGold, FontStyles.Bold | FontStyles.Italic);

        CreateText(parent, "Subtitle", "2D SHOOTER",
            new Vector2(0f, 55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(400f, 45f), 32, AccentBlue, FontStyles.Bold);

        CreateText(parent, "PressStart", "Presioná ENTER para comenzar",
            new Vector2(0f, -30f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(500f, 40f), 20, TextGray);

        // Botón JUGAR
        GameObject playBtn = CreateButton(parent, "PlayButton", "JUGAR",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -120f), new Vector2(250f, 65f),
            AccentBlue, Color.white, 28, FontStyles.Bold);
        playBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnPlayButton());

        // Botón SALIR
        GameObject quitBtn = CreateButton(parent, "QuitButton", "SALIR",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -200f), new Vector2(200f, 55f),
            new Color(0.3f, 0.1f, 0.1f), TextGray, 22);
        quitBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnQuitButton());

        // Instrucciones
        string instructions =
            "← → : Moverse    |    ESPACIO: Saltar    |    Z / X / Click: Disparar    |    ESC: Pausa";
        CreateText(parent, "Instructions", instructions,
            new Vector2(0f, -300f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(700f, 30f), 14, TextGray);
    }

    // ── Menú de Pausa ─────────────────────────────────────────────────────────
    private static void BuildPauseMenu(Transform parent)
    {
        // Panel centrado
        GameObject box = CreateAnchoredPanel(parent, "PauseBox",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(350f, 380f));
        box.GetComponent<Image>().color = PanelBG;
        box.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

        CreateText(box.transform, "Title", "PAUSA",
            new Vector2(0f, 140f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(300f, 55f), 42, AccentBlue, FontStyles.Bold);

        float btnY = 60f;
        string[][] buttons = {
            new[]{"ResumeBtn",  "CONTINUAR"},
            new[]{"RestartBtn", "REINICIAR"},
            new[]{"MenuBtn",    "MENÚ"},
        };
        System.Action[] actions = {
            () => UIManager.Instance?.OnResumeButton(),
            () => UIManager.Instance?.OnRestartButton(),
            () => UIManager.Instance?.OnMainMenuButton(),
        };

        for (int i = 0; i < buttons.Length; i++)
        {
            GameObject btn = CreateButton(box.transform, buttons[i][0], buttons[i][1],
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, btnY - i * 80f), new Vector2(240f, 60f),
                i == 0 ? AccentGreen : new Color(0.2f, 0.2f, 0.3f), Color.white, 22);
            int idx = i;
            btn.GetComponent<Button>().onClick.AddListener(() => actions[idx]());
        }
    }

    // ── Pantalla de Game Over ──────────────────────────────────────────────────
    private static void BuildGameOver(Transform parent)
    {
        CreateText(parent, "Title", "GAME OVER",
            new Vector2(0f, 150f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(600f, 100f), 72, AccentRed, FontStyles.Bold);

        CreateText(parent, "ScoreText", "Puntuación Final: 0",
            new Vector2(0f, 50f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(500f, 50f), 28, AccentGold);

        CreateText(parent, "CoinsText", "Monedas: 0",
            new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(400f, 40f), 22, TextWhite);

        GameObject restartBtn = CreateButton(parent, "RestartButton", "REINTENTAR",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -100f), new Vector2(280f, 65f),
            AccentRed, Color.white, 26, FontStyles.Bold);
        restartBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnRestartButton());

        GameObject menuBtn = CreateButton(parent, "MenuButton", "MENÚ PRINCIPAL",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -185f), new Vector2(280f, 55f),
            new Color(0.2f, 0.2f, 0.3f), TextGray, 20);
        menuBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnMainMenuButton());
    }

    // ── Pantalla de Victoria ───────────────────────────────────────────────────
    private static void BuildVictory(Transform parent)
    {
        CreateText(parent, "Title", "¡VICTORIA!",
            new Vector2(0f, 170f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(600f, 100f), 72, AccentGold, FontStyles.Bold);

        CreateText(parent, "Subtitle", "¡Nivel completado!",
            new Vector2(0f, 100f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(500f, 45f), 26, TextWhite);

        CreateText(parent, "ScoreText", "Puntuación: 0",
            new Vector2(0f, 40f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(450f, 45f), 26, AccentGold);

        CreateText(parent, "TimeText", "Tiempo: 00:00",
            new Vector2(0f, -10f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(350f, 38f), 22, TextWhite);

        CreateText(parent, "CoinsText", "Monedas: 0",
            new Vector2(0f, -55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(300f, 38f), 22, AccentGold);

        GameObject restartBtn = CreateButton(parent, "RestartButton", "JUGAR DE NUEVO",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-90f, -150f), new Vector2(260f, 60f),
            AccentGreen, Color.white, 22, FontStyles.Bold);
        restartBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnRestartButton());

        GameObject menuBtn = CreateButton(parent, "MenuButton", "MENÚ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(90f, -150f), new Vector2(180f, 60f),
            new Color(0.2f, 0.2f, 0.3f), TextGray, 20);
        menuBtn.GetComponent<Button>().onClick.AddListener(
            () => UIManager.Instance?.OnMainMenuButton());
    }

    // ── Texto flotante prefab ──────────────────────────────────────────────────
    private static GameObject CreateFloatingTextPrefab()
    {
        GameObject obj = new GameObject("FloatingText");

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(150f, 40f);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = "+100";
        tmp.fontSize = 22;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.yellow;
        tmp.alignment = TextAlignmentOptions.Center;

        return obj;
    }

    // ── Constructores auxiliares ───────────────────────────────────────────────
    private static Canvas CreateCanvas(string name)
    {
        GameObject obj = new GameObject(name);
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        obj.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static GameObject CreatePanel(Transform parent, string name,
                                           Color color,
                                           Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static GameObject CreateAnchoredPanel(Transform parent, string name,
                                                   Vector2 anchorMin, Vector2 anchorMax,
                                                   Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = obj.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.6f);
        return obj;
    }

    private static GameObject CreateText(Transform parent, string name, string text,
                                          Vector2 anchoredPos,
                                          Vector2 anchorMin, Vector2 anchorMax,
                                          Vector2 sizeDelta,
                                          int fontSize, Color color,
                                          FontStyles style = FontStyles.Normal)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;

        return obj;
    }

    private static GameObject CreateButton(Transform parent, string name, string label,
                                            Vector2 anchorMin, Vector2 anchorMax,
                                            Vector2 anchoredPos, Vector2 sizeDelta,
                                            Color bgColor, Color textColor,
                                            int fontSize = 20,
                                            FontStyles style = FontStyles.Normal)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = obj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = bgColor;
        cb.highlightedColor = new Color(bgColor.r + 0.15f, bgColor.g + 0.15f, bgColor.b + 0.15f);
        cb.pressedColor    = new Color(bgColor.r - 0.15f, bgColor.g - 0.15f, bgColor.b - 0.15f);
        btn.colors = cb;

        CreateText(obj.transform, "Text", label,
            Vector2.zero, Vector2.zero, Vector2.one,
            Vector2.zero, fontSize, textColor, style);

        return obj;
    }

    private static void RoundCorners(GameObject obj)
    {
        // Unity UI no tiene bordes redondeados built-in sin un shader especial.
        // Por simplicidad lo dejamos cuadrado; se podría agregar un shader de mask.
    }
}
