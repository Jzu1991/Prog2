using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// HeavyEnemy - Enemigo pesado tipo tanque (jefe de zona).
/// Comportamiento DISTINTIVO: mucha vida, lento, ataque de área en 3 fases,
/// se vuelve más agresivo a menor vida (rage mode).
/// Stats: MUCHA vida, lento, daño ALTO, resistente al knockback.
/// Demuestra: Máquina de estados con sub-estados, Corrutinas complejas,
///            List para rastro de posiciones, Random para patrones de ataque.
/// </summary>
public class HeavyEnemy : EnemyBase
{
    [Header("Configuración Pesado")]
    [SerializeField] private GameObject shockwavePrefab;  // ataque de área
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform[] firePoints;      // Arreglo de puntos de disparo
    [SerializeField] private float bulletSpeed = 6f;
    [SerializeField] private float rageThreshold = 0.35f; // % vida para entrar en rage

    [Header("Rage Mode")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color rageColor = new Color(1f, 0.3f, 0.3f, 1f);

    private bool isRaging = false;
    private bool isDoingSpecialAttack = false;

    // Configuración desde LevelBuilder
    public void Setup(LayerMask pLayer, LayerMask gLayer, GameObject bullet)
    {
        base.Setup(pLayer, gLayer);
        bulletPrefab = bullet;
    }

    // Lista para registrar el historial de posiciones (demostración de List)
    private List<Vector2> positionHistory = new List<Vector2>();
    private float historyTimer = 0f;
    private const float HISTORY_INTERVAL = 0.5f;
    private const int MAX_HISTORY = 10;

    protected override void Awake()
    {
        base.Awake();
        // Stats del enemigo pesado
        maxHealth = 200f;
        moveSpeed = 1.2f;       // muy lento
        damage = 35f;           // daño alto
        scoreValue = 400;
        detectionRange = 9f;
        attackRange = 1.8f;
        attackCooldown = 2.5f;
        dropChance = 1f;        // siempre dropea algo
        knockbackResistance = 0.85f; // casi inmune al knockback
    }

    protected override void Update()
    {
        base.Update();

        // Registrar posición periódicamente en la Lista (uso de List)
        historyTimer += Time.deltaTime;
        if (historyTimer >= HISTORY_INTERVAL)
        {
            historyTimer = 0f;
            positionHistory.Add(transform.position);
            if (positionHistory.Count > MAX_HISTORY)
                positionHistory.RemoveAt(0);
        }

        // Comprobar si entra en modo rage
        if (!isRaging && GetHealthPercent() <= rageThreshold)
            EnterRageMode();
    }

    // ── Modo Rage ─────────────────────────────────────────────────────────────
    private void EnterRageMode()
    {
        isRaging = true;
        moveSpeed *= 2f;          // se vuelve más rápido
        attackCooldown *= 0.5f;   // ataca más seguido
        damage *= 1.5f;

        if (spriteRenderer) spriteRenderer.color = rageColor;

        // Corrutina de advertencia visual
        StartCoroutine(RageWarning());
    }

    private IEnumerator RageWarning()
    {
        // Parpadeo rojo de aviso
        for (int i = 0; i < 6; i++)
        {
            if (spriteRenderer) spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.15f);
            if (spriteRenderer) spriteRenderer.color = normalColor;
            yield return new WaitForSeconds(0.15f);
        }
        if (spriteRenderer) spriteRenderer.color = rageColor;
    }

    // ── Ataque del pesado ─────────────────────────────────────────────────────
    protected override void PerformAttack()
    {
        if (isDoingSpecialAttack) return;

        if (isRaging)
            StartCoroutine(MultiShotAttack());
        else
            StartCoroutine(SlamAttack());
    }

    /// <summary>
    /// Ataque de aplastamiento: carga y golpea el suelo creando onda expansiva.
    /// Demuestra: Corrutinas con múltiples pasos temporales.
    /// </summary>
    private IEnumerator SlamAttack()
    {
        isDoingSpecialAttack = true;
        animator?.SetTrigger(AnimIsAttacking);

        // Fase 1: Preparación (se queda quieto levantando la mano)
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.6f);

        // Fase 2: Impacto
        if (shockwavePrefab)
        {
            GameObject wave = Instantiate(shockwavePrefab,
                transform.position + Vector3.down * 0.5f, Quaternion.identity);
            Destroy(wave, 1f);
        }

        // Daño en área usando OverlapCircle (Physics2D)
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, attackRange * 1.5f, playerLayer);
        foreach (var hit in hits)
        {
            PlayerController player = hit.GetComponent<PlayerController>();
            if (player != null)
            {
                Vector2 knockDir = (hit.transform.position - transform.position).normalized;
                player.TakeDamage(damage, knockDir);
            }
        }

        AudioManager.Instance?.PlayEnemyAttack();

        // Fase 3: Recuperación
        yield return new WaitForSeconds(0.8f);
        isDoingSpecialAttack = false;
    }

    /// <summary>
    /// Ataque multi-disparo en rage mode: dispara en múltiples direcciones.
    /// Demuestra: Arrays (firePoints), loops, Random para ángulos.
    /// </summary>
    private IEnumerator MultiShotAttack()
    {
        isDoingSpecialAttack = true;

        // Si hay firePoints configurados, usar el arreglo; sino disparar desde el centro
        int shotCount = firePoints != null && firePoints.Length > 0 ? firePoints.Length : 3;

        for (int i = 0; i < shotCount; i++)
        {
            if (bulletPrefab == null) break;

            Vector3 spawnPos = (firePoints != null && i < firePoints.Length && firePoints[i] != null)
                ? firePoints[i].position
                : transform.position;

            // Ángulo ligeramente aleatorio para variación (uso de Random)
            float spreadAngle = Random.Range(-15f, 15f);
            Vector2 baseDir = playerTransform != null
                ? ((Vector2)playerTransform.position - (Vector2)transform.position).normalized
                : Vector2.right * Mathf.Sign(transform.localScale.x);

            float rad = spreadAngle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(
                baseDir.x * Mathf.Cos(rad) - baseDir.y * Mathf.Sin(rad),
                baseDir.x * Mathf.Sin(rad) + baseDir.y * Mathf.Cos(rad)
            );

            GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            Bullet bullet = bulletObj.GetComponent<Bullet>();
            if (bullet != null)
                bullet.Initialize(dir, bulletSpeed, damage * 0.6f, "Enemy");

            yield return new WaitForSeconds(0.1f); // pequeña pausa entre disparos
        }

        AudioManager.Instance?.PlayEnemyAttack();
        yield return new WaitForSeconds(1f);
        isDoingSpecialAttack = false;
    }

    // ── Muerte del pesado: siempre dropea 2 items ─────────────────────────────
    protected override void TryDropItem()
    {
        if (possibleDrops == null || possibleDrops.Length == 0) return;

        // El pesado siempre suelta 2 items
        for (int i = 0; i < 2; i++)
        {
            int idx = Random.Range(0, possibleDrops.Length);
            if (possibleDrops[idx] != null)
            {
                Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), 0.3f, 0f);
                Instantiate(possibleDrops[idx], transform.position + offset, Quaternion.identity);
            }
        }
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        // Visualizar rango del slam
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, attackRange * 1.5f);
    }
}
