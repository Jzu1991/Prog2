using UnityEngine;

/// <summary>
/// VictoryZoneTrigger - Zona invisible al final del nivel.
/// Cuando el jugador entra, se activa la pantalla de victoria.
/// Demuestra: OnTriggerEnter2D, integración con GameManager.
/// </summary>
public class VictoryZoneTrigger : MonoBehaviour
{
    private bool triggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;

        triggered = true;
        GameManager.Instance?.TriggerVictory();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0f, 0.3f);
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col) Gizmos.DrawCube(transform.position + (Vector3)col.offset,
                                  new Vector3(col.size.x, col.size.y, 0.1f));

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(3f, 4f, 0f));
    }
}
