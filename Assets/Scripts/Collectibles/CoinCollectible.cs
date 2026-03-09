using UnityEngine;

/// <summary>
/// CoinCollectible - Moneda que suma puntos al recolectarse.
/// Tipo 1 de coleccionable. Demuestra: herencia de Collectible.
/// </summary>
public class CoinCollectible : Collectible
{
    [Header("Moneda")]
    [SerializeField] private int pointValue = 10;
    [SerializeField] private bool isGolden = false; // moneda dorada vale más

    private void Awake()
    {
        itemName = isGolden ? "Moneda Dorada" : "Moneda";
        addToInventory = false;
    }

    protected override void OnCollect(PlayerController player)
    {
        int value = isGolden ? pointValue * 5 : pointValue;

        // Sumar moneda al GameManager
        GameManager.Instance?.AddCoin();
        GameManager.Instance?.AddScore(value);

        // Actualizar contador de monedas en UI
        UIManager.Instance?.UpdateCoins(GameManager.Instance?.CoinsCollected ?? 0);

        // Mostrar texto flotante
        UIManager.Instance?.ShowFloatingText(
            $"+{value}",
            transform.position,
            isGolden ? Color.yellow : Color.white
        );

        AudioManager.Instance?.PlayCoinPickup();

        Debug.Log($"[Moneda] +{value} puntos | Total monedas: {GameManager.Instance?.CoinsCollected}");
    }
}
