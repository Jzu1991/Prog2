using System.Collections;
using UnityEngine;

/// <summary>
/// Bullet - Proyectil disparado por el jugador o enemigos.
/// Demuestra: Time (vida útil con corrutina), movimiento físico, capas de colisión.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private float lifetime = 3f;     // tiempo de vida del proyectil
    [SerializeField] private GameObject hitEffectPrefab;

    // Datos inicializados externamente
    private float speed;
    private float damage;
    private string ownerTag; // "Player" o "Enemy" — para no dañar al que disparó

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Inicializa la bala con dirección, velocidad y daño.
    /// Se llama justo después de Instantiate.
    /// </summary>
    public void Initialize(Vector2 direction, float bulletSpeed, float bulletDamage, string shooterTag)
    {
        speed = bulletSpeed;
        damage = bulletDamage;
        ownerTag = shooterTag;

        rb.linearVelocity = direction.normalized * speed;

        // Rotar el sprite según la dirección de disparo
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Destruirse automáticamente después del tiempo de vida (Corrutina)
        StartCoroutine(AutoDestroy());
    }

    private IEnumerator AutoDestroy()
    {
        yield return new WaitForSeconds(lifetime); // WaitForSeconds = uso de Time
        DestroyBullet();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Ignorar al que disparó
        if (other.CompareTag(ownerTag)) return;
        // Ignorar otras balas
        if (other.CompareTag("Bullet")) return;

        // Dañar al jugador
        if (other.CompareTag("Player") && ownerTag != "Player")
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                Vector2 knockDir = (other.transform.position - transform.position).normalized;
                player.TakeDamage(damage, knockDir);
            }
        }

        // Dañar a enemigos
        if (other.CompareTag("Enemy") && ownerTag == "Player")
        {
            EnemyBase enemy = other.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                Vector2 knockDir = (other.transform.position - transform.position).normalized;
                enemy.TakeDamage(damage, knockDir);
            }
        }

        // Efecto visual de impacto
        if (hitEffectPrefab)
        {
            GameObject fx = Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 0.5f);
        }

        // No destruir si es plataforma/terreno (para evitar que balas atraviesen)
        if (!other.isTrigger)
            DestroyBullet();
    }

    private void DestroyBullet()
    {
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
    }
}
