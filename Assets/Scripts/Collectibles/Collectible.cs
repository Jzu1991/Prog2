using System.Collections;
using UnityEngine;

/// <summary>
/// Collectible - Clase base para todos los objetos recolectables.
/// Demuestra: Herencia, Corrutinas (animación de flotación), Time.
/// Las subclases implementan el efecto específico de cada item.
/// </summary>
public abstract class Collectible : MonoBehaviour
{
    [Header("Configuración Base")]
    [SerializeField] protected string itemName = "Item";
    [SerializeField] protected bool addToInventory = false;

    [Header("Animación")]
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float rotateSpeed = 90f;

    [Header("Recolección")]
    [SerializeField] private float collectRadius = 0.5f;
    [SerializeField] private bool magnetToPlayer = false;
    [SerializeField] private float magnetRange = 3f;
    [SerializeField] private float magnetSpeed = 5f;

    [Header("Auto-destrucción")]
    [SerializeField] private float lifetime = 15f; // desaparece si no se recoge

    private Vector3 startPosition;
    private bool isCollected = false;
    protected Transform playerTransform;

    private void Start()
    {
        startPosition = transform.position;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player) playerTransform = player.transform;

        // Animación de flotación y auto-destrucción
        StartCoroutine(FloatAnimation());
        StartCoroutine(AutoDestruct());
    }

    private void Update()
    {
        if (isCollected) return;

        // Magnetismo: se acerca al jugador si está a rango
        if (magnetToPlayer && playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist < magnetRange)
            {
                Vector3 dir = (playerTransform.position - transform.position).normalized;
                transform.position += dir * magnetSpeed * Time.deltaTime; // Time.deltaTime
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || isCollected) return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
            Collect(player);
    }

    private void Collect(PlayerController player)
    {
        isCollected = true;
        OnCollect(player);

        // Agregar al inventario si corresponde
        if (addToInventory)
            GameManager.Instance?.AddToInventory(itemName);

        StartCoroutine(CollectAnimation());
    }

    /// <summary>
    /// Efecto específico al ser recolectado. Debe sobreescribirse.
    /// </summary>
    protected abstract void OnCollect(PlayerController player);

    // ── Animaciones ───────────────────────────────────────────────────────────

    /// <summary>
    /// Corrutina de flotación sinusoidal. Demuestra: Time.time, Corrutinas.
    /// </summary>
    private IEnumerator FloatAnimation()
    {
        while (!isCollected)
        {
            // Oscilación vertical con seno usando Time.time
            float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            // Rotación continua (opcional, para monedas)
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);

            yield return null;
        }
    }

    private IEnumerator CollectAnimation()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Vector3 startScale = transform.localScale;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Escala hacia arriba y luego desaparece
            transform.localScale = startScale * Mathf.Lerp(1f, 0f, t);
            if (sr) { Color c = sr.color; c.a = 1f - t; sr.color = c; }
            transform.position += Vector3.up * 2f * Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator AutoDestruct()
    {
        yield return new WaitForSeconds(lifetime);
        if (!isCollected)
        {
            // Parpadeo antes de desaparecer
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            for (int i = 0; i < 6; i++)
            {
                if (sr) sr.enabled = false;
                yield return new WaitForSeconds(0.15f);
                if (sr) sr.enabled = true;
                yield return new WaitForSeconds(0.15f);
            }
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, collectRadius);
        if (magnetToPlayer)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, magnetRange);
        }
    }
}
