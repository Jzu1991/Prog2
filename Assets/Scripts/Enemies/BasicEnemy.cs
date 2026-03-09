using System.Collections;
using UnityEngine;

/// <summary>
/// BasicEnemy - Soldado básico estilo Metal Slug.
/// Comportamiento: patrulla, persigue al jugador y dispara proyectiles.
/// Stats: vida media, velocidad normal, daño normal.
/// Demuestra: herencia, sobreescritura de métodos, Instantiate de proyectiles.
/// </summary>
public class BasicEnemy : EnemyBase
{
    [Header("Configuración Básico")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 8f;

    // Configuración desde LevelBuilder (sin Inspector)
    public void Setup(LayerMask pLayer, LayerMask gLayer, GameObject bullet)
    {
        base.Setup(pLayer, gLayer);
        bulletPrefab = bullet;
    }

    protected override void Awake()
    {
        base.Awake();
        // Stats del soldado básico
        maxHealth = 50f;
        moveSpeed = 2.5f;
        damage = 15f;
        scoreValue = 100;
        detectionRange = 7f;
        attackRange = 5f;       // ataca a distancia (disparo)
        attackCooldown = 2f;
        dropChance = 0.5f;
        knockbackResistance = 0.2f;
    }

    protected override void PerformAttack()
    {
        if (playerTransform == null || bulletPrefab == null) return;

        Vector2 dir = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

        // Ajustar el firePoint en la dirección del jugador
        Vector3 spawnPos = firePoint ? firePoint.position : transform.position + (Vector3)dir * 0.5f;
        GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);

        Bullet bullet = bulletObj.GetComponent<Bullet>();
        if (bullet != null)
            bullet.Initialize(dir, bulletSpeed, damage, "Enemy");

        AudioManager.Instance?.PlayEnemyAttack();

        // Animación de disparo
        animator?.SetTrigger(AnimIsAttacking);
    }
}
