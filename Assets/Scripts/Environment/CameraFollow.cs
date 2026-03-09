using UnityEngine;

/// <summary>
/// CameraFollow - Cámara que sigue al jugador con suavizado.
/// Demuestra: Time.deltaTime (Lerp suavizado), límites del mapa (clamping).
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;

    [Header("Suavizado")]
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);

    [Header("Límites del Mapa")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private float minX = -50f;
    [SerializeField] private float maxX = 50f;
    [SerializeField] private float minY = -10f;
    [SerializeField] private float maxY = 20f;

    [Header("Look Ahead")]
    [SerializeField] private bool enableLookAhead = true;
    [SerializeField] private float lookAheadDistance = 2f;
    [SerializeField] private float lookAheadSpeed = 3f;

    private float currentLookAhead = 0f;
    private float targetLookAhead = 0f;
    private float lastTargetX = 0f;

    private void Start()
    {
        // Buscar al jugador automáticamente si no se asignó
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }

        if (target)
        {
            // Posicionar la cámara instantáneamente al inicio
            transform.position = target.position + offset;
            lastTargetX = target.position.x;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Look ahead: la cámara se adelanta en la dirección de movimiento
        if (enableLookAhead)
        {
            float deltaX = target.position.x - lastTargetX;
            if (Mathf.Abs(deltaX) > 0.01f)
                targetLookAhead = Mathf.Sign(deltaX) * lookAheadDistance;

            currentLookAhead = Mathf.Lerp(currentLookAhead, targetLookAhead,
                                           lookAheadSpeed * Time.deltaTime);
            lastTargetX = target.position.x;
        }

        // Posición deseada con offset y look ahead
        Vector3 desiredPos = target.position + offset + Vector3.right * currentLookAhead;

        // Aplicar límites del mapa
        if (useBounds)
        {
            desiredPos.x = Mathf.Clamp(desiredPos.x, minX, maxX);
            desiredPos.y = Mathf.Clamp(desiredPos.y, minY, maxY);
        }

        // Mantener profundidad Z fija
        desiredPos.z = transform.position.z;

        // Suavizado con Lerp usando Time.deltaTime (smooth damp)
        transform.position = Vector3.Lerp(transform.position, desiredPos,
                                           smoothSpeed * Time.deltaTime);
    }

    // Asignar target por código (llamado por LevelBuilder)
    public void SetTarget(Transform t) { target = t; lastTargetX = t.position.x; }

    // Actualizar límites dinámicamente (llamado por LevelManager)
    public void SetBounds(float minX, float maxX, float minY, float maxY)
    {
        this.minX = minX; this.maxX = maxX;
        this.minY = minY; this.maxY = maxY;
        useBounds = true;
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, 0f);
        Vector3 size   = new Vector3(maxX - minX, maxY - minY, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
