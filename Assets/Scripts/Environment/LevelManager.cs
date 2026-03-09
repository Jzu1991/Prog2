using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LevelManager - Controla los eventos del nivel (triggers, victoria, fin del nivel).
/// Demuestra: Listas para zonas de trigger, Corrutinas para secuencias de nivel.
/// </summary>
public class LevelManager : MonoBehaviour
{
    [Header("Límites del Nivel")]
    [SerializeField] private float levelMinX = -5f;
    [SerializeField] private float levelMaxX = 100f;
    [SerializeField] private float deathZoneY = -10f;   // matar al jugador si cae muy abajo

    [Header("Zonas de Spawner")]
    // Lista de spawners registrados — se activan cuando el jugador llega a su zona
    private List<EnemySpawner> allSpawners = new List<EnemySpawner>();

    [Header("Zona de Victoria")]
    [SerializeField] private Transform victoryZone; // trigger al final del nivel
    [SerializeField] private float victoryZoneRadius = 2f;

    private Transform playerTransform;
    private CameraFollow cameraFollow;
    private bool levelEnded = false;

    // ── Puntos de control (checkpoints) ──────────────────────────────────────
    // Arreglo de checkpoints para respawn
    [Header("Checkpoints")]
    [SerializeField] private Transform[] checkpoints;
    private int lastCheckpointIndex = 0;
    public Vector3 LastCheckpointPosition => checkpoints != null && checkpoints.Length > 0
        ? checkpoints[lastCheckpointIndex].position
        : Vector3.zero;

    // Configuración por código (LevelBuilder)
    public void SetCheckpoints(Transform[] cps) { checkpoints = cps; }
    public void SetVictoryZone(Transform vz) { victoryZone = vz; }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player) playerTransform = player.transform;

        cameraFollow = FindFirstObjectByType<CameraFollow>();
        cameraFollow?.SetBounds(levelMinX, levelMaxX, -20f, 30f);

        // Registrar todos los spawners del nivel en la Lista
        allSpawners = new List<EnemySpawner>(FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None));

        // Suscribirse al evento de todas las oleadas completadas
        foreach (var spawner in allSpawners)
            spawner.OnAllWavesCompleted += OnAllEnemiesDefeated;
    }

    private void Update()
    {
        if (playerTransform == null || levelEnded) return;

        CheckDeathZone();
        CheckVictoryZone();
        CheckCheckpoints();
    }

    // ── Zona de muerte ─────────────────────────────────────────────────────────
    private void CheckDeathZone()
    {
        if (playerTransform.position.y < deathZoneY)
        {
            PlayerController player = playerTransform.GetComponent<PlayerController>();
            if (player != null)
                player.TakeDamage(9999f, Vector2.up); // daño instantáneo
        }
    }

    // ── Zona de victoria ───────────────────────────────────────────────────────
    private void CheckVictoryZone()
    {
        if (victoryZone == null) return;
        float dist = Vector2.Distance(playerTransform.position, victoryZone.position);
        if (dist < victoryZoneRadius)
            TriggerLevelVictory();
    }

    // ── Checkpoints ────────────────────────────────────────────────────────────
    private void CheckCheckpoints()
    {
        if (checkpoints == null) return;

        for (int i = lastCheckpointIndex + 1; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null) continue;
            float dist = Vector2.Distance(playerTransform.position, checkpoints[i].position);
            if (dist < 2f)
            {
                lastCheckpointIndex = i;
                StartCoroutine(CheckpointReached(i));
                break;
            }
        }
    }

    private IEnumerator CheckpointReached(int index)
    {
        UIManager.Instance?.ShowFloatingText(
            "¡Checkpoint!",
            checkpoints[index].position,
            Color.cyan
        );
        yield return new WaitForSeconds(0.1f);
        Debug.Log($"[Level] Checkpoint {index + 1} activado");
    }

    // ── Fin del nivel ──────────────────────────────────────────────────────────
    private void OnAllEnemiesDefeated()
    {
        if (!levelEnded)
            StartCoroutine(VictorySequence());
    }

    private void TriggerLevelVictory()
    {
        if (!levelEnded)
            StartCoroutine(VictorySequence());
    }

    private IEnumerator VictorySequence()
    {
        levelEnded = true;
        Debug.Log("[Level] ¡Victoria!");

        // Pausa dramática
        yield return new WaitForSeconds(1.5f);

        GameManager.Instance?.TriggerVictory();
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        // Zona de muerte
        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            new Vector3(levelMinX, deathZoneY, 0f),
            new Vector3(levelMaxX, deathZoneY, 0f)
        );

        // Zona de victoria
        if (victoryZone)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(victoryZone.position, victoryZoneRadius);
        }

        // Checkpoints
        if (checkpoints != null)
        {
            Gizmos.color = Color.cyan;
            foreach (var cp in checkpoints)
                if (cp) Gizmos.DrawWireSphere(cp.position, 1f);
        }
    }
}
