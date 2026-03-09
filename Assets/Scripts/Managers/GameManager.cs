using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GameManager - Singleton que controla el estado global del juego.
/// Demuestra: Singleton, Enumerados (estado), Listas, UI, Corrutinas.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Estados del juego ────────────────────────────────────────────────────
    public enum GameState { Menu, Playing, Paused, GameOver, Victory }
    public GameState CurrentState { get; private set; } = GameState.Menu;

    // ── Puntuación e inventario ───────────────────────────────────────────────
    [Header("Puntuación")]
    public int Score { get; private set; } = 0;
    public int CoinsCollected { get; private set; } = 0;

    // Lista de objetos recolectados (inventario)
    private List<string> inventory = new List<string>();

    // ── Configuración de nivel ────────────────────────────────────────────────
    [Header("Configuración de Nivel")]
    [SerializeField] private int totalEnemiesInLevel = 20;
    private int enemiesKilled = 0;
    private int enemiesRemaining = 0;

    // ── Eventos ───────────────────────────────────────────────────────────────
    public System.Action<int> OnScoreChanged;
    public System.Action<GameState> OnGameStateChanged;
    public System.Action<int, int> OnEnemiesChanged; // killed, total

    // ── Tiempo de juego ──────────────────────────────────────────────────────
    private float gameStartTime;
    public float ElapsedTime => Time.time - gameStartTime;

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Patrón Singleton: solo puede existir una instancia
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        enemiesRemaining = totalEnemiesInLevel;
        Time.timeScale = 1f;
    }

    // ── Gestión de estados ────────────────────────────────────────────────────
    public void StartGame()
    {
        Score = 0;
        CoinsCollected = 0;
        enemiesKilled = 0;
        enemiesRemaining = totalEnemiesInLevel;
        inventory.Clear();

        gameStartTime = Time.time;
        ChangeState(GameState.Playing);
        Time.timeScale = 1f;

        SceneManager.LoadScene("GameScene");
    }

    public void PauseGame()
    {
        if (CurrentState != GameState.Playing) return;
        ChangeState(GameState.Paused);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused) return;
        ChangeState(GameState.Playing);
        Time.timeScale = 1f;
    }

    public void TriggerGameOver()
    {
        if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory) return;
        ChangeState(GameState.GameOver);
        Time.timeScale = 0f;
        StartCoroutine(ShowGameOverAfterDelay(2f));
    }

    public void TriggerVictory()
    {
        if (CurrentState == GameState.Victory) return;
        ChangeState(GameState.Victory);
        Time.timeScale = 0f;
        StartCoroutine(ShowVictoryAfterDelay(1f));
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        ChangeState(GameState.Menu);
        SceneManager.LoadScene("MainMenu");
    }

    private void ChangeState(GameState newState)
    {
        CurrentState = newState;
        OnGameStateChanged?.Invoke(newState);
    }

    // ── Puntuación ────────────────────────────────────────────────────────────
    public void AddScore(int points)
    {
        Score += points;
        OnScoreChanged?.Invoke(Score);
    }

    public void AddCoin()
    {
        CoinsCollected++;
        AddScore(10);
    }

    // ── Enemigos ──────────────────────────────────────────────────────────────
    public void RegisterEnemyKilled(int scoreReward)
    {
        enemiesKilled++;
        enemiesRemaining = Mathf.Max(0, enemiesRemaining - 1);
        AddScore(scoreReward);
        OnEnemiesChanged?.Invoke(enemiesKilled, totalEnemiesInLevel);

        // Verificar condición de victoria
        if (enemiesKilled >= totalEnemiesInLevel)
            TriggerVictory();
    }

    public void SetTotalEnemies(int total)
    {
        totalEnemiesInLevel = total;
        enemiesRemaining = total;
    }

    // ── Inventario (Lista) ────────────────────────────────────────────────────
    public void AddToInventory(string itemName)
    {
        inventory.Add(itemName);
        Debug.Log($"[Inventario] +{itemName} | Total items: {inventory.Count}");
    }

    public bool HasItem(string itemName) => inventory.Contains(itemName);
    public int GetInventoryCount() => inventory.Count;
    public List<string> GetInventory() => new List<string>(inventory); // copia defensiva

    // ── Corrutinas de pantallas ───────────────────────────────────────────────
    private IEnumerator ShowGameOverAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        UIManager.Instance?.ShowGameOver();
    }

    private IEnumerator ShowVictoryAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        UIManager.Instance?.ShowVictory();
    }

    // ── Debug ─────────────────────────────────────────────────────────────────
    private void OnGUI()
    {
#if UNITY_EDITOR
        GUI.Label(new Rect(10, 10, 300, 20), $"State: {CurrentState} | Score: {Score} | Enemies: {enemiesKilled}/{totalEnemiesInLevel}");
#endif
    }
}
