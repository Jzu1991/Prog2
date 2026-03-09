using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UIManager - Gestiona todos los elementos de la interfaz de usuario.
/// Demuestra: UI (Canvas, Slider, Text), Singleton, Corrutinas para animaciones.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    // ── HUD principal ─────────────────────────────────────────────────────────
    [Header("HUD - Vida")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Image healthBarFill;

    [Header("HUD - Puntuación")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI enemiesText;

    [Header("HUD - Indicador de puntaje flotante")]
    [SerializeField] private GameObject floatingTextPrefab;
    [SerializeField] private Canvas gameCanvas;

    // ── Paneles ───────────────────────────────────────────────────────────────
    [Header("Paneles")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    // ── Pantalla de GameOver ──────────────────────────────────────────────────
    [Header("Game Over")]
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private TextMeshProUGUI gameOverCoinsText;

    // ── Pantalla de Victoria ──────────────────────────────────────────────────
    [Header("Victoria")]
    [SerializeField] private TextMeshProUGUI victoryScoreText;
    [SerializeField] private TextMeshProUGUI victoryTimeText;
    [SerializeField] private TextMeshProUGUI victoryCoinsText;

    // ── Colores de la barra de vida ────────────────────────────────────────────
    [Header("Colores Barra de Vida")]
    [SerializeField] private Color healthHighColor = Color.green;
    [SerializeField] private Color healthMidColor = Color.yellow;
    [SerializeField] private Color healthLowColor = Color.red;

    // ── Estado interno ────────────────────────────────────────────────────────
    private int displayedScore = 0;
    private Coroutine scoreAnimCoroutine;

    // ── Configuración programática (llamado por UIBuilder) ────────────────────
    /// <summary>
    /// Asigna todas las referencias de UI en tiempo de ejecución.
    /// Permite construir el Canvas completamente por código sin el Inspector.
    /// </summary>
    public void SetupReferences(
        Slider            hBar,    TextMeshProUGUI hText,  Image hFill,
        TextMeshProUGUI   score,   TextMeshProUGUI coins,  TextMeshProUGUI enemies,
        GameObject        floatPrefab, Canvas canvas,
        GameObject        hud,     GameObject menu,   GameObject pause,
        GameObject        gameOver,GameObject victory,
        TextMeshProUGUI   goScore, TextMeshProUGUI goCoins,
        TextMeshProUGUI   vScore,  TextMeshProUGUI vTime,  TextMeshProUGUI vCoins)
    {
        healthBar      = hBar;      healthText    = hText;   healthBarFill   = hFill;
        scoreText      = score;     coinsText     = coins;   enemiesText     = enemies;
        floatingTextPrefab = floatPrefab; gameCanvas = canvas;
        hudPanel       = hud;       mainMenuPanel = menu;    pausePanel      = pause;
        gameOverPanel  = gameOver;  victoryPanel  = victory;
        gameOverScoreText = goScore; gameOverCoinsText = goCoins;
        victoryScoreText  = vScore;  victoryTimeText   = vTime;  victoryCoinsText = vCoins;
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Suscribirse a eventos del GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged += UpdateScore;
            GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
            GameManager.Instance.OnEnemiesChanged += UpdateEnemiesCounter;
        }

        ShowMainMenu();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= UpdateScore;
            GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
            GameManager.Instance.OnEnemiesChanged -= UpdateEnemiesCounter;
        }
    }

    // ── Gestión de paneles ────────────────────────────────────────────────────
    private void HideAllPanels()
    {
        hudPanel?.SetActive(false);
        mainMenuPanel?.SetActive(false);
        pausePanel?.SetActive(false);
        gameOverPanel?.SetActive(false);
        victoryPanel?.SetActive(false);
    }

    public void ShowMainMenu()
    {
        HideAllPanels();
        mainMenuPanel?.SetActive(true);
    }

    public void ShowHUD()
    {
        HideAllPanels();
        hudPanel?.SetActive(true);
    }

    public void ShowPause()
    {
        pausePanel?.SetActive(true);
    }

    public void HidePause()
    {
        pausePanel?.SetActive(false);
    }

    public void ShowGameOver()
    {
        HideAllPanels();
        gameOverPanel?.SetActive(true);

        if (GameManager.Instance != null)
        {
            if (gameOverScoreText) gameOverScoreText.text = $"Puntuación Final: {GameManager.Instance.Score}";
            if (gameOverCoinsText) gameOverCoinsText.text = $"Monedas: {GameManager.Instance.CoinsCollected}";
        }

        StartCoroutine(AnimatePanel(gameOverPanel));
    }

    public void ShowVictory()
    {
        HideAllPanels();
        victoryPanel?.SetActive(true);

        if (GameManager.Instance != null)
        {
            if (victoryScoreText) victoryScoreText.text = $"Puntuación: {GameManager.Instance.Score}";
            if (victoryCoinsText) victoryCoinsText.text = $"Monedas: {GameManager.Instance.CoinsCollected}";

            int minutes = Mathf.FloorToInt(GameManager.Instance.ElapsedTime / 60f);
            int seconds = Mathf.FloorToInt(GameManager.Instance.ElapsedTime % 60f);
            if (victoryTimeText) victoryTimeText.text = $"Tiempo: {minutes:00}:{seconds:00}";
        }

        StartCoroutine(AnimatePanel(victoryPanel));
    }

    // ── Actualización de HUD ──────────────────────────────────────────────────
    public void UpdateHealthBar(float currentHP, float maxHP)
    {
        if (healthBar == null) return;

        float ratio = currentHP / maxHP;
        healthBar.value = ratio;

        // Cambiar color según nivel de vida
        if (healthBarFill != null)
        {
            if (ratio > 0.6f)
                healthBarFill.color = healthHighColor;
            else if (ratio > 0.3f)
                healthBarFill.color = healthMidColor;
            else
                healthBarFill.color = healthLowColor;
        }

        if (healthText != null)
            healthText.text = $"{Mathf.CeilToInt(currentHP)} / {Mathf.CeilToInt(maxHP)}";
    }

    private void UpdateScore(int newScore)
    {
        // Animación de contador de puntaje con corrutina
        if (scoreAnimCoroutine != null)
            StopCoroutine(scoreAnimCoroutine);
        scoreAnimCoroutine = StartCoroutine(AnimateScore(displayedScore, newScore));
    }

    private IEnumerator AnimateScore(int from, int to)
    {
        float duration = 0.4f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            int displayed = Mathf.RoundToInt(Mathf.Lerp(from, to, elapsed / duration));
            if (scoreText) scoreText.text = $"Puntos: {displayed}";
            yield return null;
        }

        displayedScore = to;
        if (scoreText) scoreText.text = $"Puntos: {to}";
    }

    public void UpdateCoins(int coins)
    {
        if (coinsText) coinsText.text = $"Monedas: {coins}";
    }

    private void UpdateEnemiesCounter(int killed, int total)
    {
        if (enemiesText) enemiesText.text = $"Enemigos: {killed}/{total}";
    }

    // ── Texto flotante de puntaje ──────────────────────────────────────────────
    public void ShowFloatingText(string text, Vector3 worldPos, Color color)
    {
        if (floatingTextPrefab == null || gameCanvas == null) return;

        GameObject floatObj = Instantiate(floatingTextPrefab, gameCanvas.transform);
        Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        floatObj.GetComponent<RectTransform>().position = screenPos;

        TextMeshProUGUI tmp = floatObj.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = text;
            tmp.color = color;
        }

        StartCoroutine(AnimateFloatingText(floatObj));
    }

    private IEnumerator AnimateFloatingText(GameObject obj)
    {
        float duration = 1.2f;
        float elapsed = 0f;
        RectTransform rt = obj.GetComponent<RectTransform>();
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        Vector2 startPos = rt.anchoredPosition;
        Color startColor = tmp != null ? tmp.color : Color.white;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Sube hacia arriba
            if (rt) rt.anchoredPosition = startPos + Vector2.up * (60f * t);

            // Fade out al final
            if (tmp)
            {
                Color c = startColor;
                c.a = 1f - Mathf.Pow(t, 2f);
                tmp.color = c;
            }

            yield return null;
        }

        Destroy(obj);
    }

    // ── Animación de entrada de paneles ────────────────────────────────────────
    private IEnumerator AnimatePanel(GameObject panel)
    {
        if (panel == null) yield break;

        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();

        cg.alpha = 0f;
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = elapsed / duration;
            yield return null;
        }
        cg.alpha = 1f;
    }

    // ── Respuesta a cambio de estado del juego ─────────────────────────────────
    private void OnGameStateChanged(GameManager.GameState state)
    {
        switch (state)
        {
            case GameManager.GameState.Menu:
                ShowMainMenu();
                break;
            case GameManager.GameState.Playing:
                ShowHUD();
                HidePause();
                break;
            case GameManager.GameState.Paused:
                ShowPause();
                break;
        }
    }

    // ── Botones del menú (llamados desde el Inspector) ─────────────────────────
    public void OnPlayButton() => GameManager.Instance?.StartGame();
    public void OnResumeButton() => GameManager.Instance?.ResumeGame();
    public void OnRestartButton() => GameManager.Instance?.RestartGame();
    public void OnMainMenuButton() => GameManager.Instance?.GoToMenu();
    public void OnQuitButton() => Application.Quit();
    public void OnPauseButton() => GameManager.Instance?.PauseGame();
}
