using UnityEngine;

/// <summary>
/// EnemyHealthBar - Barra de vida visual para el enemigo pesado.
/// Se actualiza en cada frame basándose en el porcentaje de vida del EnemyBase.
/// Demuestra: comunicación entre componentes, actualización visual en tiempo real.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    private Transform fillTransform;
    private EnemyBase enemyBase;

    public void SetFillTransform(Transform fill) => fillTransform = fill;

    private void Start()
    {
        enemyBase = GetComponent<EnemyBase>();
    }

    private void Update()
    {
        if (enemyBase == null || fillTransform == null) return;

        float hp = enemyBase.GetHealthPercent();

        // Escalar el fill horizontalmente según % de vida (0 = vacío, 1 = lleno)
        Vector3 s = fillTransform.localScale;
        s.x = Mathf.Lerp(s.x, hp, Time.deltaTime * 8f); // suavizado con Lerp
        fillTransform.localScale = s;

        // Cambiar color de la barra (verde → amarillo → rojo)
        SpriteRenderer sr = fillTransform.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (hp > 0.6f)        sr.color = Color.green;
            else if (hp > 0.3f)   sr.color = Color.yellow;
            else                  sr.color = Color.red;
        }
    }
}
