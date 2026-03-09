using System.Collections;
using UnityEngine;

/// <summary>
/// SimpleAnimation - Animaciones basadas en código sin necesidad de Animator Controller.
/// Demuestra: Corrutinas, Time.time, Mathf.Sin para movimiento oscilatorio.
/// Se puede agregar a cualquier GameObject para darle vida visual.
/// </summary>
public class SimpleAnimation : MonoBehaviour
{
    public enum AnimationType
    {
        None,
        IdleBob,        // sube/baja suavemente (personaje en reposo)
        Spin,           // gira continuamente (monedas)
        Pulse,          // crece y se encoge (power-ups, alertas)
        Flicker,        // parpadeo (antorcha, item especial)
        Walk,           // simula caminata con oscilación
        ColorCycle,     // cicla entre dos colores
        FloatUp,        // flota hacia arriba (texto, item recogido)
        ShakeOnHit,     // sacudida al recibir daño
    }

    [Header("Configuración")]
    [SerializeField] private AnimationType animType = AnimationType.IdleBob;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float intensity = 0.15f;
    [SerializeField] private bool playOnStart = true;

    [Header("Color Cycle")]
    [SerializeField] private Color colorA = Color.white;
    [SerializeField] private Color colorB = Color.yellow;

    private SpriteRenderer spriteRenderer;
    private Vector3 basePosition;
    private Vector3 baseScale;
    private Coroutine currentAnimation;
    private bool isPlaying = false;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        basePosition = transform.localPosition;
        baseScale = transform.localScale;
    }

    private void Start()
    {
        if (playOnStart) Play(animType);
    }

    public void Play(AnimationType type)
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        animType = type;
        isPlaying = true;

        switch (type)
        {
            case AnimationType.IdleBob:    currentAnimation = StartCoroutine(IdleBobCoroutine());   break;
            case AnimationType.Spin:       currentAnimation = StartCoroutine(SpinCoroutine());       break;
            case AnimationType.Pulse:      currentAnimation = StartCoroutine(PulseCoroutine());      break;
            case AnimationType.Flicker:    currentAnimation = StartCoroutine(FlickerCoroutine());    break;
            case AnimationType.Walk:       currentAnimation = StartCoroutine(WalkCoroutine());       break;
            case AnimationType.ColorCycle: currentAnimation = StartCoroutine(ColorCycleCoroutine()); break;
        }
    }

    public void Stop()
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        isPlaying = false;
        transform.localPosition = basePosition;
        transform.localScale = baseScale;
        if (spriteRenderer) spriteRenderer.color = Color.white;
    }

    /// <summary>Sacudida inmediata al recibir daño. Llamar externamente.</summary>
    public void PlayHitShake()
    {
        StartCoroutine(ShakeCoroutine());
    }

    // ── Corrutinas de animación ────────────────────────────────────────────────

    /// <summary>
    /// Oscilación vertical tipo respiración usando Mathf.Sin y Time.time.
    /// Demuestra: uso de Time.time en Corrutina continua.
    /// </summary>
    private IEnumerator IdleBobCoroutine()
    {
        while (isPlaying)
        {
            float offset = Mathf.Sin(Time.time * speed) * intensity;
            transform.localPosition = basePosition + Vector3.up * offset;
            yield return null; // ejecutar cada frame
        }
    }

    /// <summary>
    /// Rotación continua. Para monedas y power-ups.
    /// Se simula con escala X (squash) ya que es 2D.
    /// </summary>
    private IEnumerator SpinCoroutine()
    {
        while (isPlaying)
        {
            // Simular giro 2D aplastando horizontalmente con Mathf.Cos
            float scaleX = Mathf.Abs(Mathf.Cos(Time.time * speed));
            transform.localScale = new Vector3(baseScale.x * Mathf.Max(scaleX, 0.05f),
                                               baseScale.y, baseScale.z);
            yield return null;
        }
    }

    /// <summary>Pulsación de escala (inhala/exhala). Para power-ups.</summary>
    private IEnumerator PulseCoroutine()
    {
        while (isPlaying)
        {
            float s = 1f + Mathf.Sin(Time.time * speed) * intensity;
            transform.localScale = baseScale * s;
            yield return null;
        }
    }

    /// <summary>Parpadeo aleatorio. Para efectos de fuego/electricidad.</summary>
    private IEnumerator FlickerCoroutine()
    {
        while (isPlaying)
        {
            if (spriteRenderer)
            {
                float alpha = Random.Range(0.7f, 1.0f);
                Color c = spriteRenderer.color;
                c.a = alpha;
                spriteRenderer.color = c;
            }
            // Tiempo aleatorio entre parpadeos (uso de Random + WaitForSeconds)
            yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
        }
    }

    /// <summary>Oscilación de inclinación simulando caminata.</summary>
    private IEnumerator WalkCoroutine()
    {
        while (isPlaying)
        {
            float angle = Mathf.Sin(Time.time * speed * 3f) * 8f * intensity;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
    }

    /// <summary>Cicla entre dos colores suavemente (Lerp).</summary>
    private IEnumerator ColorCycleCoroutine()
    {
        while (isPlaying)
        {
            if (spriteRenderer)
            {
                float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
                spriteRenderer.color = Color.Lerp(colorA, colorB, t);
            }
            yield return null;
        }
    }

    /// <summary>Sacudida rápida al recibir daño.</summary>
    private IEnumerator ShakeCoroutine()
    {
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float shakeX = Random.Range(-1f, 1f) * intensity * 2f;
            float shakeY = Random.Range(-1f, 1f) * intensity * 2f;
            transform.localPosition = basePosition + new Vector3(shakeX, shakeY, 0f);
            yield return null;
        }

        transform.localPosition = basePosition;
    }
}
