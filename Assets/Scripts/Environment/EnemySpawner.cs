using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EnemySpawner - Genera oleadas de enemigos en el nivel.
/// Demuestra TODOS los conceptos clave:
/// - Arreglos (prefabs[], spawnPoints[])
/// - Listas (List<GameObject> activeEnemies, List<Wave> waves)
/// - Random (selección de enemigos y puntos de spawn)
/// - Corrutinas (tiempos entre oleadas y spawns)
/// - Time (Time.time para timing de oleadas)
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // ── Datos de cada oleada ──────────────────────────────────────────────────
    [System.Serializable]
    public class Wave
    {
        public string waveName = "Oleada";
        public int basicEnemyCount = 3;
        public int fastEnemyCount = 1;
        public int heavyEnemyCount = 0;
        public float timeBetweenSpawns = 0.8f;
        public float waveDelay = 5f;          // espera antes de esta oleada
    }

    // ── Prefabs de enemigos (Arreglo) ─────────────────────────────────────────
    [Header("Prefabs de Enemigos")]
    [SerializeField] private GameObject basicEnemyPrefab;
    [SerializeField] private GameObject fastEnemyPrefab;
    [SerializeField] private GameObject heavyEnemyPrefab;

    // ── Puntos de aparición (Arreglo) ─────────────────────────────────────────
    [Header("Puntos de Spawn")]
    [SerializeField] private Transform[] spawnPoints; // Arreglo de puntos de spawn

    // ── Oleadas (Lista serializable) ──────────────────────────────────────────
    [Header("Oleadas")]
    [SerializeField] private List<Wave> waves = new List<Wave>(); // Lista de oleadas
    [SerializeField] private bool loopWaves = false;
    [SerializeField] private float loopDelay = 10f;

    // ── Estado del spawner ────────────────────────────────────────────────────
    private int currentWaveIndex = 0;
    private bool isSpawning = false;

    // Lista de enemigos activos (para tracking)
    private List<GameObject> activeEnemies = new List<GameObject>();

    // ── Eventos ───────────────────────────────────────────────────────────────
    public System.Action<int, int> OnWaveStarted;   // oleada actual, total
    public System.Action OnAllWavesCompleted;

    // ── Configuración por código (LevelBuilder) ───────────────────────────────
    public void Setup(GameObject basic, GameObject fast, GameObject heavy,
                      Transform[] points)
    {
        basicEnemyPrefab = basic;
        fastEnemyPrefab  = fast;
        heavyEnemyPrefab = heavy;
        spawnPoints      = points;
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        // Configurar oleadas por defecto si no hay ninguna definida
        if (waves.Count == 0)
            InitializeDefaultWaves();

        // Notificar al GameManager del total de enemigos
        int totalEnemies = CountTotalEnemies();
        GameManager.Instance?.SetTotalEnemies(totalEnemies);

        StartCoroutine(SpawnAllWaves());
    }

    private void Update()
    {
        // Limpiar referencias nulas de la lista de enemigos activos
        activeEnemies.RemoveAll(e => e == null);
    }

    // ── Inicialización de oleadas predeterminadas ─────────────────────────────
    private void InitializeDefaultWaves()
    {
        waves = new List<Wave>
        {
            new Wave { waveName = "Oleada 1 - Avanzada",  basicEnemyCount = 3, fastEnemyCount = 0, heavyEnemyCount = 0, timeBetweenSpawns = 1.0f, waveDelay = 2f },
            new Wave { waveName = "Oleada 2 - Rápidos",   basicEnemyCount = 2, fastEnemyCount = 2, heavyEnemyCount = 0, timeBetweenSpawns = 0.8f, waveDelay = 6f },
            new Wave { waveName = "Oleada 3 - Refuerzos", basicEnemyCount = 4, fastEnemyCount = 2, heavyEnemyCount = 0, timeBetweenSpawns = 0.6f, waveDelay = 6f },
            new Wave { waveName = "Oleada 4 - Tanques",   basicEnemyCount = 3, fastEnemyCount = 2, heavyEnemyCount = 1, timeBetweenSpawns = 0.7f, waveDelay = 8f },
            new Wave { waveName = "Oleada Final - Asalto",basicEnemyCount = 5, fastEnemyCount = 3, heavyEnemyCount = 2, timeBetweenSpawns = 0.5f, waveDelay = 8f },
        };
    }

    // ── Corrutina principal: lanza todas las oleadas ──────────────────────────
    /// <summary>
    /// Corrutina principal del spawner.
    /// Demuestra: Corrutinas anidadas, WaitForSeconds, WaitUntil, loops con List.
    /// </summary>
    private IEnumerator SpawnAllWaves()
    {
        yield return new WaitForSeconds(2f); // espera inicial

        while (currentWaveIndex < waves.Count)
        {
            Wave wave = waves[currentWaveIndex];

            // Esperar antes de esta oleada
            yield return new WaitForSeconds(wave.waveDelay);

            OnWaveStarted?.Invoke(currentWaveIndex + 1, waves.Count);
            Debug.Log($"[Spawner] Iniciando: {wave.waveName} ({currentWaveIndex + 1}/{waves.Count})");

            UIManager.Instance?.ShowFloatingText(
                $"¡{wave.waveName}!",
                Camera.main ? Camera.main.transform.position : Vector3.zero,
                Color.orange
            );

            // Lanzar la oleada con corrutina
            yield return StartCoroutine(SpawnWave(wave));

            // Esperar a que todos los enemigos de la oleada mueran
            yield return StartCoroutine(WaitForEnemiesClear());

            currentWaveIndex++;
        }

        // Todas las oleadas completadas
        if (!loopWaves)
        {
            Debug.Log("[Spawner] Todas las oleadas completadas.");
            OnAllWavesCompleted?.Invoke();
        }
        else
        {
            // Reiniciar desde el principio (modo loop)
            yield return new WaitForSeconds(loopDelay);
            currentWaveIndex = 0;
            StartCoroutine(SpawnAllWaves());
        }
    }

    /// <summary>
    /// Corrutina que hace aparecer los enemigos de una oleada uno a uno.
    /// Demuestra: Arreglos + Random para selección de puntos de spawn.
    /// </summary>
    private IEnumerator SpawnWave(Wave wave)
    {
        // Construir lista de enemigos a spawnear para esta oleada (Lista)
        List<GameObject> toSpawn = new List<GameObject>();

        for (int i = 0; i < wave.basicEnemyCount; i++)
            if (basicEnemyPrefab) toSpawn.Add(basicEnemyPrefab);

        for (int i = 0; i < wave.fastEnemyCount; i++)
            if (fastEnemyPrefab) toSpawn.Add(fastEnemyPrefab);

        for (int i = 0; i < wave.heavyEnemyCount; i++)
            if (heavyEnemyPrefab) toSpawn.Add(heavyEnemyPrefab);

        // Mezclar la lista aleatoriamente (Fisher-Yates shuffle)
        ShuffleList(toSpawn);

        // Hacer aparecer cada enemigo
        foreach (GameObject prefab in toSpawn)
        {
            SpawnEnemy(prefab);
            yield return new WaitForSeconds(wave.timeBetweenSpawns); // Corrutina + Time
        }
    }

    /// <summary>
    /// Spawnea un enemigo en un punto aleatorio del arreglo.
    /// Demuestra: Arreglos, Random.
    /// </summary>
    private void SpawnEnemy(GameObject prefab)
    {
        if (prefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

        // Elegir punto de spawn aleatorio del Arreglo
        int spawnIdx = Random.Range(0, spawnPoints.Length);
        Transform spawnPoint = spawnPoints[spawnIdx];

        if (spawnPoint == null) return;

        // Pequeño offset aleatorio para que no aparezcan exactamente en el mismo lugar
        Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), 0f, 0f);
        Vector3 spawnPos = spawnPoint.position + randomOffset;

        GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
        enemy.SetActive(true); // activar (prefab está desactivado para evitar Start prematuro)
        activeEnemies.Add(enemy); // agregar a la Lista de activos

        // Efecto visual de aparición (opcional)
        StartCoroutine(SpawnEffect(enemy));
    }

    private IEnumerator SpawnEffect(GameObject enemy)
    {
        SpriteRenderer sr = enemy?.GetComponent<SpriteRenderer>();
        if (sr == null) yield break;

        float duration = 0.4f;
        float elapsed = 0f;
        Color c = sr.color;

        while (elapsed < duration && enemy != null)
        {
            elapsed += Time.deltaTime;
            c.a = elapsed / duration;
            sr.color = c;
            yield return null;
        }

        if (enemy != null && sr != null)
        { c.a = 1f; sr.color = c; }
    }

    /// <summary>
    /// Espera hasta que todos los enemigos activos de la oleada hayan muerto.
    /// Demuestra: WaitUntil (Corrutina condicional).
    /// </summary>
    private IEnumerator WaitForEnemiesClear()
    {
        yield return new WaitUntil(() => {
            activeEnemies.RemoveAll(e => e == null);
            return activeEnemies.Count == 0;
        });

        yield return new WaitForSeconds(1.5f); // pausa breve entre oleadas
    }

    // ── Utilidades ────────────────────────────────────────────────────────────

    /// <summary>
    /// Mezcla una lista aleatoriamente (Fisher-Yates).
    /// Demuestra: Listas, Random, algoritmo de mezclado.
    /// </summary>
    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1); // Random.Range
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    private int CountTotalEnemies()
    {
        int total = 0;
        foreach (Wave w in waves)
            total += w.basicEnemyCount + w.fastEnemyCount + w.heavyEnemyCount;
        return total;
    }

    // ── Spawnear en posición específica (para triggers de nivel) ───────────────
    public void SpawnEnemyAt(GameObject prefab, Vector3 position)
    {
        if (prefab == null) return;
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        activeEnemies.Add(enemy);
    }

    public int GetActiveEnemyCount() => activeEnemies.Count;
    public int GetCurrentWave() => currentWaveIndex + 1;
    public int GetTotalWaves() => waves.Count;

    // ── Gizmos ────────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        if (spawnPoints == null) return;
        Gizmos.color = Color.magenta;
        foreach (Transform sp in spawnPoints)
        {
            if (sp)
            {
                Gizmos.DrawWireSphere(sp.position, 0.4f);
                Gizmos.DrawIcon(sp.position, "sv_icon_name0", true);
            }
        }
    }
}
