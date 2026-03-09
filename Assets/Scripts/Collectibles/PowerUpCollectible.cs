using System.Collections;
using UnityEngine;

/// <summary>
/// PowerUpCollectible - Power-up que da un beneficio temporal al jugador.
/// Tipo 3 de coleccionable: velocidad, daño extra o escudo temporal.
/// Demuestra: Corrutinas para efectos temporales, enumerados, Random.
/// </summary>
public class PowerUpCollectible : Collectible
{
    public enum PowerUpType { SpeedBoost, DamageBoost, Shield, ExtraAmmo }

    [Header("Power-Up")]
    [SerializeField] private PowerUpType powerType = PowerUpType.SpeedBoost;
    [SerializeField] private bool randomizeType = false;
    [SerializeField] private float duration = 8f;
    [SerializeField] private int bonusScore = 200;

    // Arreglo de tipos disponibles para selección aleatoria
    private static readonly PowerUpType[] allTypes = {
        PowerUpType.SpeedBoost,
        PowerUpType.DamageBoost,
        PowerUpType.Shield,
        PowerUpType.ExtraAmmo
    };

    private void Awake()
    {
        // Tipo aleatorio si está configurado (uso de Random + Arrays)
        if (randomizeType)
            powerType = allTypes[Random.Range(0, allTypes.Length)];

        itemName = $"Power-Up {powerType}";
        addToInventory = true;
    }

    protected override void OnCollect(PlayerController player)
    {
        GameManager.Instance?.AddScore(bonusScore);
        AudioManager.Instance?.PlayItemPickup();

        // Aplicar efecto según el tipo
        switch (powerType)
        {
            case PowerUpType.SpeedBoost:
                player.StartCoroutine(SpeedBoostEffect(player));
                UIManager.Instance?.ShowFloatingText("¡VELOCIDAD!", transform.position, Color.cyan);
                break;

            case PowerUpType.DamageBoost:
                player.StartCoroutine(DamageBoostEffect(player));
                UIManager.Instance?.ShowFloatingText("¡PODER!", transform.position, Color.red);
                break;

            case PowerUpType.Shield:
                player.StartCoroutine(ShieldEffect(player));
                UIManager.Instance?.ShowFloatingText("¡ESCUDO!", transform.position, Color.blue);
                break;

            case PowerUpType.ExtraAmmo:
                player.AddAmmo(50);
                UIManager.Instance?.ShowFloatingText("+50 BALAS", transform.position, Color.yellow);
                break;
        }

        Debug.Log($"[PowerUp] {powerType} activado por {duration}s");
    }

    // ── Corrutinas de efectos temporales ──────────────────────────────────────

    /// <summary>
    /// Efecto temporal de velocidad. Demuestra: Corrutinas, WaitForSeconds, Time.
    /// </summary>
    private IEnumerator SpeedBoostEffect(PlayerController player)
    {
        // Acceder al campo privado requeriría referencia directa; aquí usamos una
        // aproximación con un componente de modificador
        var speedMod = player.GetComponent<PlayerSpeedModifier>();
        if (speedMod == null) speedMod = player.gameObject.AddComponent<PlayerSpeedModifier>();
        speedMod.ApplySpeedMultiplier(1.8f);

        yield return new WaitForSeconds(duration);

        if (speedMod) speedMod.ApplySpeedMultiplier(1f);
    }

    private IEnumerator DamageBoostEffect(PlayerController player)
    {
        var dmgMod = player.GetComponent<PlayerDamageModifier>();
        if (dmgMod == null) dmgMod = player.gameObject.AddComponent<PlayerDamageModifier>();
        dmgMod.ApplyDamageMultiplier(2f);

        yield return new WaitForSeconds(duration);

        if (dmgMod) dmgMod.ApplyDamageMultiplier(1f);
    }

    private IEnumerator ShieldEffect(PlayerController player)
    {
        // El escudo hace al jugador temporalmente invencible
        var shield = player.GetComponent<PlayerShield>();
        if (shield == null) shield = player.gameObject.AddComponent<PlayerShield>();
        shield.Activate(duration);

        yield return new WaitForSeconds(duration);
    }
}

// ── Modificadores de stats (componentes simples) ──────────────────────────────

/// <summary>Modificador temporal de velocidad.</summary>
public class PlayerSpeedModifier : MonoBehaviour
{
    public float SpeedMultiplier { get; private set; } = 1f;
    public void ApplySpeedMultiplier(float mult) => SpeedMultiplier = mult;
}

/// <summary>Modificador temporal de daño.</summary>
public class PlayerDamageModifier : MonoBehaviour
{
    public float DamageMultiplier { get; private set; } = 1f;
    public void ApplyDamageMultiplier(float mult) => DamageMultiplier = mult;
}

/// <summary>Escudo temporal del jugador.</summary>
public class PlayerShield : MonoBehaviour
{
    private bool active = false;
    public bool IsActive => active;

    public void Activate(float duration)
    {
        StartCoroutine(ShieldCoroutine(duration));
    }

    private IEnumerator ShieldCoroutine(float duration)
    {
        active = true;
        // Efecto visual de escudo
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color originalColor = sr ? sr.color : Color.white;
        if (sr) sr.color = Color.blue;

        yield return new WaitForSeconds(duration);

        active = false;
        if (sr) sr.color = originalColor;
    }
}
