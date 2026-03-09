using UnityEngine;

/// <summary>
/// HealthPackCollectible - Botiquín que restaura vida al jugador.
/// Tipo 2 de coleccionable. Agrega puntos especiales y se registra en inventario.
/// </summary>
public class HealthPackCollectible : Collectible
{
    [Header("Botiquín")]
    [SerializeField] private float healAmount = 30f;
    [SerializeField] private int bonusScore = 50;

    private void Awake()
    {
        itemName = "Botiquín";
        addToInventory = true; // se registra en el inventario
    }

    protected override void OnCollect(PlayerController player)
    {
        // Curar al jugador
        player.Heal(healAmount);

        // Puntaje bonus por recolectar botiquín
        GameManager.Instance?.AddScore(bonusScore);

        UIManager.Instance?.ShowFloatingText(
            $"+{healAmount} HP",
            transform.position,
            Color.green
        );

        AudioManager.Instance?.PlayHealthPickup();

        Debug.Log($"[Botiquín] Vida restaurada: +{healAmount}");
    }
}
