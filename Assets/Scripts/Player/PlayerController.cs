using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PlayerController - Controla al personaje jugable.
/// Demuestra: Máquina de estados, Input, Time.deltaTime, Corrutinas,
///            Física 2D, Animaciones, integración con UI y AudioManager.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    // ── Máquina de estados del jugador ────────────────────────────────────────
    public enum PlayerState { Idle, Running, Jumping, Falling, Shooting, Dying, Dead }
    public PlayerState CurrentState { get; private set; } = PlayerState.Idle;

    // ── Estadísticas ──────────────────────────────────────────────────────────
    [Header("Estadísticas")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    // ── Movimiento ────────────────────────────────────────────────────────────
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float fallMultiplier = 2.5f;  // caída más pesada
    [SerializeField] private float lowJumpMultiplier = 2f; // salto corto al soltar

    // ── Disparo ───────────────────────────────────────────────────────────────
    [Header("Disparo")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireRate = 0.2f;      // disparos por segundo
    [SerializeField] private int maxAmmo = 100;
    [SerializeField] private float bulletSpeed = 15f;

    private float nextFireTime = 0f;
    private int currentAmmo;
    private bool isShooting = false;

    // ── Detección de suelo ─────────────────────────────────────────────────────
    [Header("Detección de Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    private bool isGrounded = false;

    // ── Invencibilidad tras daño ───────────────────────────────────────────────
    [Header("Invencibilidad")]
    [SerializeField] private float invincibilityDuration = 1.2f;
    [SerializeField] private float blinkRate = 0.1f;
    private bool isInvincible = false;

    // ── Referencias de componentes ─────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    // ── Dirección de mirada ────────────────────────────────────────────────────
    private float facingDirection = 1f; // 1 = derecha, -1 = izquierda

    // ── Knockback ─────────────────────────────────────────────────────────────
    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 5f;
    [SerializeField] private float knockbackDuration = 0.2f;
    private bool isKnockedBack = false;

    // ── Configuración por código (LevelBuilder) ───────────────────────────────
    /// <summary>
    /// Llamado por LevelBuilder para configurar referencias sin Inspector.
    /// </summary>
    public void Setup(Transform fp, Transform gc, LayerMask groundMask,
                      GameObject bullet = null)
    {
        firePoint   = fp;
        groundCheck = gc;
        groundLayer = groundMask;
        if (bullet != null) bulletPrefab = bullet;
    }

    // ── Hash de parámetros del Animator (eficiencia) ──────────────────────────
    private static readonly int AnimSpeed      = Animator.StringToHash("Speed");
    private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
    private static readonly int AnimIsShooting = Animator.StringToHash("IsShooting");
    private static readonly int AnimIsJumping  = Animator.StringToHash("IsJumping");
    private static readonly int AnimIsDead     = Animator.StringToHash("IsDead");
    private static readonly int AnimHurt       = Animator.StringToHash("Hurt");

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        currentAmmo = maxAmmo;
        UIManager.Instance?.UpdateHealthBar(currentHealth, maxHealth);
    }

    private void Update()
    {
        if (CurrentState == PlayerState.Dead) return;
        if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) return;

        CheckGrounded();
        HandleInput();
        UpdateAnimator();
        UpdateState();
    }

    private void FixedUpdate()
    {
        if (CurrentState == PlayerState.Dead || isKnockedBack) return;
        ApplyBetterJumpPhysics();
    }

    // ── Input ─────────────────────────────────────────────────────────────────
    private void HandleInput()
    {
        // Movimiento horizontal
        float horizontal = Input.GetAxisRaw("Horizontal"); // Input.GetAxisRaw

        if (!isKnockedBack)
        {
            rb.linearVelocity = new Vector2(horizontal * moveSpeed, rb.linearVelocity.y);

            if (horizontal != 0f)
            {
                facingDirection = Mathf.Sign(horizontal);
                Vector3 scale = transform.localScale;
                scale.x = facingDirection;
                transform.localScale = scale;
            }
        }

        // Salto
        if (Input.GetButtonDown("Jump") && isGrounded) // Input.GetButtonDown
        {
            Jump();
        }

        // Disparo continuo con GetKey y control de cadencia usando Time.time
        isShooting = Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.X) ||
                     Input.GetMouseButton(0);

        if (isShooting && Time.time >= nextFireTime && currentAmmo > 0)
        {
            Shoot();
        }

        // Pausa
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameManager.Instance?.CurrentState == GameManager.GameState.Playing)
                GameManager.Instance.PauseGame();
            else if (GameManager.Instance?.CurrentState == GameManager.GameState.Paused)
                GameManager.Instance.ResumeGame();
        }
    }

    // ── Salto ─────────────────────────────────────────────────────────────────
    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        AudioManager.Instance?.PlayJump();
        ChangeState(PlayerState.Jumping);
    }

    // Física de salto mejorada (caída pesada, salto corto)
    private void ApplyBetterJumpPhysics()
    {
        if (rb.linearVelocity.y < 0)
        {
            // Caída más rápida usando Time.fixedDeltaTime implícitamente via FixedUpdate
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        }
        else if (rb.linearVelocity.y > 0 && !Input.GetButton("Jump"))
        {
            // Salto corto al soltar el botón
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
        }
    }

    // ── Detección de suelo ─────────────────────────────────────────────────────
    private void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck ? groundCheck.position : (Vector2)transform.position + Vector2.down * 0.5f,
            groundCheckRadius,
            groundLayer
        );
    }

    // ── Disparo ───────────────────────────────────────────────────────────────
    private void Shoot()
    {
        if (bulletPrefab == null) return;

        nextFireTime = Time.time + fireRate; // uso de Time.time para cadencia
        currentAmmo--;

        Vector3 spawnPos = firePoint ? firePoint.position : transform.position + Vector3.right * facingDirection * 0.5f;
        GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
        bulletObj.SetActive(true); // activar si el prefab estaba desactivado

        Bullet bullet = bulletObj.GetComponent<Bullet>();
        if (bullet != null)
            bullet.Initialize(new Vector2(facingDirection, 0f), bulletSpeed, 25f, gameObject.tag);

        AudioManager.Instance?.PlayShoot();
    }

    public void AddAmmo(int amount)
    {
        currentAmmo = Mathf.Min(currentAmmo + amount, maxAmmo);
    }

    // ── Daño y muerte ─────────────────────────────────────────────────────────
    public void TakeDamage(float damage, Vector2 knockbackDir)
    {
        if (isInvincible || CurrentState == PlayerState.Dead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0f, currentHealth);

        UIManager.Instance?.UpdateHealthBar(currentHealth, maxHealth);
        UIManager.Instance?.ShowFloatingText($"-{damage}", transform.position + Vector3.up, Color.red);
        AudioManager.Instance?.PlayPlayerHurt();

        animator?.SetTrigger(AnimHurt);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        // Knockback + invencibilidad temporal (Corrutina)
        StartCoroutine(ApplyKnockback(knockbackDir));
        StartCoroutine(InvincibilityFrames());
    }

    private IEnumerator ApplyKnockback(Vector2 direction)
    {
        isKnockedBack = true;
        rb.linearVelocity = direction.normalized * knockbackForce + Vector2.up * 3f;
        yield return new WaitForSeconds(knockbackDuration); // uso de Corrutina + WaitForSeconds
        isKnockedBack = false;
    }

    /// <summary>
    /// Corrutina: marcos de invencibilidad con efecto de parpadeo.
    /// Demuestra uso de WaitForSeconds y loops temporales con Time.
    /// </summary>
    private IEnumerator InvincibilityFrames()
    {
        isInvincible = true;
        float elapsed = 0f;

        while (elapsed < invincibilityDuration)
        {
            elapsed += blinkRate;
            // Alternar visibilidad del sprite para efecto de parpadeo
            if (spriteRenderer) spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkRate);
        }

        if (spriteRenderer) spriteRenderer.enabled = true;
        isInvincible = false;
    }

    private void Die()
    {
        ChangeState(PlayerState.Dying);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        animator?.SetBool(AnimIsDead, true);
        AudioManager.Instance?.PlayPlayerDeath();

        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(1.5f);
        ChangeState(PlayerState.Dead);
        GameManager.Instance?.TriggerGameOver();
    }

    // ── Curación ──────────────────────────────────────────────────────────────
    public void Heal(float amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        UIManager.Instance?.UpdateHealthBar(currentHealth, maxHealth);
        UIManager.Instance?.ShowFloatingText($"+{amount} HP", transform.position + Vector3.up, Color.green);
    }

    // ── Máquina de estados ─────────────────────────────────────────────────────
    private void UpdateState()
    {
        if (CurrentState == PlayerState.Dying || CurrentState == PlayerState.Dead) return;

        float speed = Mathf.Abs(rb.linearVelocity.x);

        if (!isGrounded && rb.linearVelocity.y > 0.1f)
            ChangeState(PlayerState.Jumping);
        else if (!isGrounded && rb.linearVelocity.y < -0.1f)
            ChangeState(PlayerState.Falling);
        else if (isShooting && isGrounded)
            ChangeState(PlayerState.Shooting);
        else if (speed > 0.1f)
            ChangeState(PlayerState.Running);
        else
            ChangeState(PlayerState.Idle);
    }

    private void ChangeState(PlayerState newState)
    {
        if (CurrentState == newState) return;
        CurrentState = newState;
    }

    // ── Animaciones ───────────────────────────────────────────────────────────
    private void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SetFloat(AnimSpeed, Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool(AnimIsGrounded, isGrounded);
        animator.SetBool(AnimIsShooting, isShooting);
        animator.SetBool(AnimIsJumping, !isGrounded && rb.linearVelocity.y > 0);
    }

    // ── Gizmos (debug visual en Editor) ───────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (groundCheck)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
