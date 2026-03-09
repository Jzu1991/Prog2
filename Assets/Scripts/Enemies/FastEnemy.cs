using System.Collections;
using UnityEngine;

/// <summary>
/// FastEnemy - Enemigo ágil y rápido (tipo kamikaze/corredor).
/// Comportamiento DISTINTIVO: se mueve muy rápido, ataca cuerpo a cuerpo,
/// hace un dash hacia el jugador antes de atacar.
/// Stats: poca vida, MUY rápido, daño bajo.
/// Demuestra: Corrutinas para dash, sobreescritura de OnChase.
/// </summary>
public class FastEnemy : EnemyBase
{
    [Header("Configuración Rápido")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashDuration = 0.25f;
    [SerializeField] private float dashCooldown = 3f;

    private float lastDashTime = -999f;
    private bool isDashing = false;

    // Configuración desde LevelBuilder
    public void Setup(LayerMask pLayer, LayerMask gLayer)
    {
        base.Setup(pLayer, gLayer);
    }

    protected override void Awake()
    {
        base.Awake();
        // Stats del enemigo rápido
        maxHealth = 25f;
        moveSpeed = 5f;        // MUY rápido al correr
        damage = 8f;           // daño bajo (compensa con velocidad)
        scoreValue = 150;
        detectionRange = 8f;
        attackRange = 0.8f;    // cuerpo a cuerpo
        attackCooldown = 0.8f;
        dropChance = 0.4f;
        knockbackResistance = 0f; // muy susceptible al knockback
    }

    // Sobreescritura de la persecución: usa dash cuando está cerca
    protected override void OnChase()
    {
        if (playerTransform == null) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        float dir = Mathf.Sign(playerTransform.position.x - transform.position.x);

        // Dash cuando está a rango medio y el cooldown se cumplió
        if (dist < detectionRange * 0.6f &&
            dist > attackRange &&
            Time.time >= lastDashTime + dashCooldown &&
            !isDashing)
        {
            StartCoroutine(DashTowardsPlayer(dir));
            return;
        }

        if (!isDashing)
        {
            rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
            FlipToDirection(dir);
        }
    }

    /// <summary>
    /// Corrutina de Dash: explosión de velocidad por un instante.
    /// Demuestra: Corrutinas, Time, cambio temporal de estado.
    /// </summary>
    private IEnumerator DashTowardsPlayer(float direction)
    {
        isDashing = true;
        lastDashTime = Time.time;

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime; // Time.deltaTime
            rb.linearVelocity = new Vector2(direction * dashSpeed, rb.linearVelocity.y);
            FlipToDirection(direction);
            yield return null;
        }

        isDashing = false;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // Ataque cuerpo a cuerpo: golpe directo al jugador
    protected override void PerformAttack()
    {
        if (playerTransform == null) return;

        // Verificar si el jugador sigue en rango de ataque
        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist > attackRange * 1.5f) return;

        PlayerController player = playerTransform.GetComponent<PlayerController>();
        if (player != null)
        {
            Vector2 knockDir = (playerTransform.position - transform.position).normalized;
            player.TakeDamage(damage, knockDir);
        }

        AudioManager.Instance?.PlayEnemyAttack();
        animator?.SetTrigger(AnimIsAttacking);
    }

    // Sobreescribir la animación para mostrar el dash
    protected override void UpdateAnimator()
    {
        base.UpdateAnimator();
        if (animator != null)
            animator.SetBool(Animator.StringToHash("IsDashing"), isDashing);
    }
}
