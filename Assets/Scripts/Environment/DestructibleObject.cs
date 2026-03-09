using System.Collections;
using UnityEngine;

/// <summary>
/// DestructibleObject - Cajas/barriles destructibles que pueden contener items.
/// Demuestra: Listas de drops, Random, Corrutinas para destrucción animada.
/// </summary>
public class DestructibleObject : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float health = 20f;

    [Header("Drops")]
    [SerializeField] private GameObject[] possibleDrops;
    [SerializeField] [Range(0f, 1f)] private float dropChance = 0.7f;
    [SerializeField] private int maxDrops = 2;

    [Header("Efectos")]
    [SerializeField] private GameObject destroyEffectPrefab;

    [Header("Puntuación")]
    [SerializeField] private int scoreValue = 25;

    private bool isDestroyed = false;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void TakeDamage(float damage)
    {
        if (isDestroyed) return;
        health -= damage;

        // Efecto de daño (parpadeo rojo rápido)
        StartCoroutine(DamageFlash());

        if (health <= 0f)
            StartCoroutine(DestroySequence());
    }

    private IEnumerator DamageFlash()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.08f);
        spriteRenderer.color = Color.white;
    }

    private IEnumerator DestroySequence()
    {
        isDestroyed = true;

        // Desactivar colisión
        foreach (var col in GetComponents<Collider2D>())
            col.enabled = false;

        // Efecto de explosión/destrucción
        if (destroyEffectPrefab)
        {
            GameObject fx = Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }

        // Soltar items (Random para cantidad y tipo)
        DropItems();

        // Sumar puntos
        GameManager.Instance?.AddScore(scoreValue);

        // Animación de destrucción: se encoge y desaparece
        float duration = 0.4f;
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = startScale * (1f - t);
            if (spriteRenderer)
            {
                Color c = spriteRenderer.color;
                c.a = 1f - t;
                spriteRenderer.color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void DropItems()
    {
        if (possibleDrops == null || possibleDrops.Length == 0) return;

        // Número aleatorio de drops entre 1 y maxDrops
        int dropCount = Random.Range(1, maxDrops + 1);

        for (int i = 0; i < dropCount; i++)
        {
            if (Random.value > dropChance) continue;

            int idx = Random.Range(0, possibleDrops.Length);
            if (possibleDrops[idx] != null)
            {
                Vector3 offset = new Vector3(
                    Random.Range(-0.5f, 0.5f),
                    Random.Range(0.2f, 0.6f),
                    0f
                );
                Instantiate(possibleDrops[idx], transform.position + offset, Quaternion.identity);
            }
        }
    }

    // Recibir daño de proyectiles
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PlayerBullet") || other.CompareTag("Bullet"))
        {
            TakeDamage(10f);
        }
    }
}
