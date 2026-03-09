using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EnemyBase - Clase base abstracta para todos los enemigos.
/// Demuestra: Máquina de estados, Corrutinas, Time, Polimorfismo.
/// Las subclases (BasicEnemy, FastEnemy, HeavyEnemy) sobrescriben los
/// comportamientos de cada estado.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public abstract class EnemyBase : MonoBehaviour
{
    // ── Máquina de estados del enemigo ────────────────────────────────────────
    public enum EnemyState { Idle, Patrol, Chase, Attack, Hurt, Dying, Dead }
    public EnemyState CurrentState { get; protected set; } = EnemyState.Idle;

    // ── Estadísticas base (sobreescribibles) ──────────────────────────────────
    [Header("Estadísticas")]
    [SerializeField] protected float maxHealth = 50f;
    [SerializeField] protected float currentHealth;
    [SerializeField] protected float moveSpeed = 2f;
    [SerializeField] protected float damage = 10f;
    [SerializeField] protected int scoreValue = 100;

    // ── Detección del jugador ──────────────────────────────────────────────────
    [Header("Detección")]
    [SerializeField] protected float detectionRange = 6f;
    [SerializeField] protected float attackRange = 1.5f;
    [SerializeField] protected LayerMask playerLayer;

    // ── Patrulla ──────────────────────────────────────────────────────────────
    [Header("Patrulla")]
    [SerializeField] protected float patrolDistance = 3f;
    [SerializeField] protected float patrolWaitTime = 1.5f;
    protected Vector2 patrolOrigin;
    protected float patrolDirection = 1f;
    protected bool isWaitingAtEnd = false;

    // ── Drops al morir ────────────────────────────────────────────────────────
    [Header("Drops")]
    [SerializeField] protected GameObject[] possibleDrops;   // Arreglo de posibles objetos a soltar
    [SerializeField] [Range(0f, 1f)] protected float dropChance = 0.6f;

    // ── Knockback ──────────────────────────────────────────────────────────────
    [Header("Knockback")]
    [SerializeField] protected float knockbackResistance = 0.5f; // 0=sin resistencia, 1=inmune
    protected bool isKnockedBack = false;

    // ── Referencias ───────────────────────────────────────────────────────────
    protected Rigidbody2D rb;
    protected Animator animator;
    protected SpriteRenderer spriteRenderer;
    protected Transform playerTransform;

    // ── Timers ─────────────────────────────────────────────────────────────────
    protected float attackCooldown = 1.5f;
    protected float lastAttackTime = -999f;

    // ── Configuración por código (LevelBuilder) ───────────────────────────────
    /// <summary>Configura capas de física sin usar el Inspector.</summary>
    public virtual void Setup(LayerMask pLayer, LayerMask gLayer)
    {
        playerLayer = pLayer;
    }

    /// <summary>Configura drops del enemigo desde el LevelBuilder.</summary>
    public void SetDrops(GameObject[] drops, float chance)
    {
        possibleDrops = drops;
        dropChance = chance;
    }

    // ── Hash del Animator ─────────────────────────────────────────────────────
    protected static readonly int AnimSpeed      = Animator.StringToHash("Speed");
    protected static readonly int AnimIsAttacking = Animator.StringToHash("IsAttacking");
    protected static readonly int AnimIsDead      = Animator.StringToHash("IsDead");
    protected static readonly int AnimHurt        = Animator.StringToHash("Hurt");

    // ─────────────────────────────────────────────────────────────────────────
    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void Start()
    {
        currentHealth = maxHealth;
        patrolOrigin = transform.position;
        patrolDirection = 1f;

        // Buscar al jugador por tag
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj) playerTransform = playerObj.transform;

        ChangeState(EnemyState.Patrol);
    }

    protected virtual void Update()
    {
        if (CurrentState == EnemyState.Dead || CurrentState == EnemyState.Dying) return;
        if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) return;

        UpdateStateMachine();
        UpdateAnimator();
    }

    // ── Máquina de estados principal ───────────────────────────────────────────
    private void UpdateStateMachine()
    {
        switch (CurrentState)
        {
            case EnemyState.Idle:    OnIdle();    break;
            case EnemyState.Patrol:  OnPatrol();  break;
            case EnemyState.Chase:   OnChase();   break;
            case EnemyState.Attack:  OnAttack();  break;
            case EnemyState.Hurt:                 break; // manejado por corrutina
        }

        // Transiciones de estado basadas en detección
        if (CurrentState != EnemyState.Hurt && CurrentState != EnemyState.Attack)
            EvaluateStateTransitions();
    }

    protected virtual void EvaluateStateTransitions()
    {
        if (playerTransform == null) return;
        float dist = Vector2.Distance(transform.position, playerTransform.position);

        if (dist <= attackRange)
            ChangeState(EnemyState.Attack);
        else if (dist <= detectionRange)
            ChangeState(EnemyState.Chase);
        else
            ChangeState(EnemyState.Patrol);
    }

    // ── Comportamientos por estado (virtuales — pueden sobreescribirse) ────────

    protected virtual void OnIdle()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    protected virtual void OnPatrol()
    {
        if (isWaitingAtEnd) return;

        float targetX = patrolOrigin.x + patrolDirection * patrolDistance;
        float distToTarget = Mathf.Abs(transform.position.x - targetX);

        rb.linearVelocity = new Vector2(patrolDirection * moveSpeed * 0.5f, rb.linearVelocity.y);
        FlipToDirection(patrolDirection);

        if (distToTarget < 0.2f)
            StartCoroutine(PatrolWait());
    }

    private IEnumerator PatrolWait()
    {
        isWaitingAtEnd = true;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return new WaitForSeconds(patrolWaitTime); // uso de Corrutina + Time
        patrolDirection *= -1f; // invertir dirección
        isWaitingAtEnd = false;
    }

    protected virtual void OnChase()
    {
        if (playerTransform == null) return;
        float dir = Mathf.Sign(playerTransform.position.x - transform.position.x);
        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
        FlipToDirection(dir);
    }

    protected virtual void OnAttack()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // Control de cadencia con Time.time
        if (Time.time >= lastAttackTime + attackCooldown)
        {
            lastAttackTime = Time.time;
            PerformAttack();
        }

        // Si el jugador se aleja, volver a perseguir
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist > attackRange * 1.3f)
                ChangeState(EnemyState.Chase);
        }
    }

    /// <summary>
    /// Ataque específico de cada tipo de enemigo. Debe sobreescribirse.
    /// </summary>
    protected abstract void PerformAttack();

    // ── Daño y muerte ─────────────────────────────────────────────────────────
    public virtual void TakeDamage(float damage, Vector2 knockbackDir)
    {
        if (CurrentState == EnemyState.Dead || CurrentState == EnemyState.Dying) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0f, currentHealth);

        UIManager.Instance?.ShowFloatingText($"-{damage}", transform.position + Vector3.up * 0.8f, Color.yellow);
        AudioManager.Instance?.PlayEnemyHurt();
        animator?.SetTrigger(AnimHurt);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        StartCoroutine(HurtSequence(knockbackDir));
    }

    private IEnumerator HurtSequence(Vector2 knockDir)
    {
        ChangeState(EnemyState.Hurt);
        float actualKnock = knockbackResistance < 1f ?
            5f * (1f - knockbackResistance) : 0f;
        rb.linearVelocity = knockDir.normalized * actualKnock;

        yield return new WaitForSeconds(0.3f);

        if (CurrentState != EnemyState.Dead && CurrentState != EnemyState.Dying)
            ChangeState(EnemyState.Chase);
    }

    protected virtual void Die()
    {
        ChangeState(EnemyState.Dying);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        // Deshabilitar colliders para que no bloqueen
        foreach (var col in GetComponents<Collider2D>())
            col.enabled = false;

        AudioManager.Instance?.PlayEnemyDeath();
        animator?.SetBool(AnimIsDead, true);

        // Registrar muerte en GameManager
        GameManager.Instance?.RegisterEnemyKilled(scoreValue);

        // Soltar items con probabilidad (uso de Random)
        TryDropItem();

        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(1f);
        ChangeState(EnemyState.Dead);
        // Fade out opcional
        yield return StartCoroutine(FadeOut(0.5f));
        Destroy(gameObject);
    }

    private IEnumerator FadeOut(float duration)
    {
        if (spriteRenderer == null) yield break;
        float elapsed = 0f;
        Color startColor = spriteRenderer.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Color c = startColor;
            c.a = 1f - (elapsed / duration);
            spriteRenderer.color = c;
            yield return null;
        }
    }

    // ── Drop de items ──────────────────────────────────────────────────────────
    protected virtual void TryDropItem()
    {
        if (possibleDrops == null || possibleDrops.Length == 0) return;

        // Random para decidir si dropea
        if (Random.value <= dropChance)
        {
            // Random para elegir qué item del arreglo
            int idx = Random.Range(0, possibleDrops.Length);
            if (possibleDrops[idx] != null)
            {
                Vector3 dropPos = transform.position + Vector3.up * 0.3f;
                GameObject drop = Instantiate(possibleDrops[idx], dropPos, Quaternion.identity);
                // Pequeño impulso hacia arriba
                Rigidbody2D dropRb = drop.GetComponent<Rigidbody2D>();
                if (dropRb) dropRb.linearVelocity = Vector2.up * 3f + Vector2.right * Random.Range(-1f, 1f);
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    protected void FlipToDirection(float dir)
    {
        if (dir == 0f) return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Sign(dir);
        transform.localScale = scale;
    }

    protected void ChangeState(EnemyState newState)
    {
        if (CurrentState == newState) return;
        CurrentState = newState;
    }

    protected virtual void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetFloat(AnimSpeed, Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool(AnimIsAttacking, CurrentState == EnemyState.Attack);
    }

    public float GetHealthPercent() => currentHealth / maxHealth;

    // ── Gizmos ────────────────────────────────────────────────────────────────
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Rango de patrulla
        Gizmos.color = Color.cyan;
        Vector2 origin = Application.isPlaying ? patrolOrigin : (Vector2)transform.position;
        Gizmos.DrawLine(origin + Vector2.left * patrolDistance,
                        origin + Vector2.right * patrolDistance);
    }
}
