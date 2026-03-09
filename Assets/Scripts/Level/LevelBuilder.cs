using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LevelBuilder - Construye TODA la escena del juego en tiempo de ejecución.
/// No requiere sprites ni assets externos: usa VisualFactory para generar
/// todos los gráficos con colores y formas geométricas.
///
/// INSTRUCCIONES:
///   1. Crear una escena vacía llamada "GameScene" en Unity.
///   2. Crear un GameObject vacío y asignarle este script.
///   3. Presionar Play → el nivel completo se construye automáticamente.
///
/// Demuestra: Arreglos, Listas, Random, Time, instanciación de objetos.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    // ── Capas de física (deben configurarse en Edit > Project Settings > Tags & Layers)
    // Layer 6 = Ground, Layer 7 = Player, Layer 8 = Enemy, Layer 9 = Collectible
    private const int LAYER_DEFAULT     = 0;
    private const int LAYER_GROUND      = 6;
    private const int LAYER_PLAYER      = 7;
    private const int LAYER_ENEMY       = 8;
    private const int LAYER_COLLECTIBLE = 9;

    // ── Sorting layers (orden de renderizado)
    private const int SORT_BG_FAR  = -30;
    private const int SORT_BG_MID  = -20;
    private const int SORT_BG_NEAR = -10;
    private const int SORT_GROUND  = 0;
    private const int SORT_DECO    = 5;
    private const int SORT_ENEMY   = 10;
    private const int SORT_PLAYER  = 15;
    private const int SORT_FX      = 20;

    // ── Layout del nivel ──────────────────────────────────────────────────────
    // Cada plataforma: (x_centro, y_centro, ancho, alto)
    private static readonly float[,] platforms = {
        // Suelo principal (full level)
        { 75f,  -1f,  150f, 2f  },

        // Plataformas zona 1 (x=0..35)
        { 14f,  3.5f, 7f,  1f  },
        { 25f,  6f,   5f,  1f  },
        { 10f,  7f,   4f,  1f  },

        // Plataformas zona 2 (x=35..70)
        { 42f,  3.5f, 8f,  1f  },
        { 52f,  6f,   6f,  1f  },
        { 60f,  9f,   5f,  1f  },
        { 67f,  4f,   5f,  1f  },

        // Plataformas zona 3 (x=70..110)
        { 78f,  3.5f, 9f,  1f  },
        { 88f,  7f,   6f,  1f  },
        { 96f,  10f,  5f,  1f  },
        { 104f, 4f,   7f,  1f  },

        // Plataformas zona 4 - final (x=110..150)
        { 116f, 3.5f, 8f,  1f  },
        { 124f, 6.5f, 6f,  1f  },
        { 132f, 9f,   5f,  1f  },
        { 140f, 4f,   8f,  1f  },
    };

    // Puntos de spawn: (x, y)
    private static readonly float[,] spawnPositions = {
        { 20f, 2f }, { 30f, 2f }, { 45f, 2f },
        { 58f, 2f }, { 72f, 2f }, { 85f, 2f },
        { 100f,2f }, { 115f,2f }, { 130f,2f }, { 145f,2f },
    };

    // Posiciones de monedas: (x, y)
    private static readonly float[,] coinPositions = {
        { 8f, 2.5f }, { 14f, 5f }, { 25f, 7.5f }, { 10f, 8.5f },
        { 38f, 2.5f}, { 42f, 5f }, { 52f, 7.5f }, { 60f,10.5f },
        { 67f, 5.5f}, { 72f, 2.5f},{ 88f, 8.5f }, { 96f,11.5f },
        {104f, 5.5f},{116f, 5f  },{124f, 8f   },{132f,10.5f },
        { 18f, 2.5f},{ 33f, 2.5f},{ 50f, 2.5f }, { 80f, 2.5f },
        {110f, 2.5f},{138f, 5.5f},{143f, 2.5f }, { 22f, 2.5f },
    };

    // Posiciones de botiquines: (x, y)
    private static readonly float[,] healthPositions = {
        { 12f, 2.5f}, { 50f, 7.5f}, { 90f, 2.5f}, { 128f, 7f}, { 145f, 5.5f},
    };

    // Posiciones de power-ups: (x, y)
    private static readonly float[,] powerUpPositions = {
        { 35f, 7.5f}, { 75f, 4.5f}, { 120f, 7.5f},
    };

    // Edificios en el fondo: (x, y_base, ancho, alto)
    private static readonly float[,] buildings = {
        {10f,  0f, 6f, 12f}, {22f, 0f, 5f,  9f}, {35f, 0f, 7f, 14f},
        {50f,  0f, 6f, 11f}, {63f, 0f, 4f,  8f}, {78f, 0f, 7f, 15f},
        {92f,  0f, 5f, 10f},{108f, 0f, 6f, 13f},{120f, 0f, 5f,  9f},
        {135f, 0f, 7f, 12f},{148f, 0f, 4f,  8f},
    };

    // ─────────────────────────────────────────────────────────────────────────
    private GameObject playerObj;
    private List<Transform> spawnPointList = new List<Transform>();

    private void Awake()
    {
        SetupPhysicsLayers();
    }

    private void Start()
    {
        BuildScene();
    }

    // ── Configuración de física ────────────────────────────────────────────────
    private void SetupPhysicsLayers()
    {
        // Enemy vs Enemy: no colisionar
        Physics2D.IgnoreLayerCollision(LAYER_ENEMY, LAYER_ENEMY, true);
        // Enemy vs Collectible: ignorar
        Physics2D.IgnoreLayerCollision(LAYER_ENEMY, LAYER_COLLECTIBLE, true);
        // Player vs Collectible: solo triggers
        Physics2D.IgnoreLayerCollision(LAYER_PLAYER, LAYER_COLLECTIBLE, false);
    }

    // ── Construcción completa de la escena ─────────────────────────────────────
    private void BuildScene()
    {
        CreateManagers();
        CreateCamera();
        CreateBackground();
        CreateLevel();
        CreatePlayer();
        CreateCollectibles();
        CreateSpawner();
        CreateLevelManager();
        CreateVictoryZone();

        Debug.Log("[LevelBuilder] ¡Nivel construido exitosamente!");
    }

    // ── 1. Managers ───────────────────────────────────────────────────────────
    private void CreateManagers()
    {
        // GameManager (si no existe ya como DontDestroyOnLoad)
        if (GameManager.Instance == null)
        {
            GameObject gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
        }

        // AudioManager
        if (AudioManager.Instance == null)
        {
            GameObject am = new GameObject("AudioManager");
            am.AddComponent<AudioManager>();
        }

        // UIManager + toda la UI
        if (UIManager.Instance == null)
        {
            GameObject uim = new GameObject("UIManager");
            uim.AddComponent<UIManager>();
        }

        // UIBuilder construye los Canvas con referencias
        UIBuilder.Build();
    }

    // ── 2. Cámara ─────────────────────────────────────────────────────────────
    private void CreateCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.backgroundColor = VisualFactory.SkyFar;
        cam.transform.position = new Vector3(10f, 4f, -10f);

        CameraFollow follow = cam.gameObject.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.SetBounds(7f, 148f, -2f, 18f);
    }

    // ── 3. Fondo parallax ─────────────────────────────────────────────────────
    private void CreateBackground()
    {
        GameObject bgRoot = new GameObject("Background");

        // Capa lejana: cielo nocturno con gradiente
        CreateBGLayer("Sky_Far", bgRoot.transform, VisualFactory.SkyFar,
            new Color(0.05f, 0.05f, 0.14f), 200f, 20f, SORT_BG_FAR, new Vector3(75f, 5f, 5f));

        // Capa media: siluetas de edificios
        GameObject midLayer = CreateBGLayer("Sky_Mid", bgRoot.transform, VisualFactory.SkyMid,
            new Color(0.08f, 0.10f, 0.22f), 180f, 18f, SORT_BG_MID, new Vector3(75f, 4f, 4f));
        CreateBuildingsSilhouette(midLayer.transform, SORT_BG_MID + 1);

        // Capa cercana: niebla/neblina de ciudad
        CreateBGLayer("Sky_Near", bgRoot.transform, VisualFactory.SkyNear,
            new Color(0.07f, 0.16f, 0.32f), 160f, 10f, SORT_BG_NEAR, new Vector3(75f, 2f, 3f));

        // Parallax component
        ParallaxBackground parallax = bgRoot.AddComponent<ParallaxBackground>();
    }

    private GameObject CreateBGLayer(string name, Transform parent, Color top, Color bottom,
                                      float w, float h, int sortOrder, Vector3 pos)
    {
        GameObject layer = new GameObject(name);
        layer.transform.SetParent(parent, false);
        layer.transform.position = pos;

        SpriteRenderer sr = layer.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateGradient(top, bottom, 64, 64);
        sr.sortingOrder = sortOrder;
        layer.transform.localScale = new Vector3(w, h, 1f);
        return layer;
    }

    private void CreateBuildingsSilhouette(Transform parent, int sortOrder)
    {
        Color buildColor = new Color(0.07f, 0.08f, 0.14f);
        // Arreglo de edificios del fondo (decorativos, sin colisión)
        float[,] bgBuildings = {
            {0f,1f,5f,10f},{8f,0f,4f,8f},{14f,0f,6f,12f},{22f,0f,5f,9f},
            {30f,0f,3f,7f},{36f,0f,7f,11f},{46f,0f,4f,8f},{53f,0f,6f,13f},
            {62f,0f,5f,10f},{70f,0f,8f,15f},{81f,0f,4f,7f},{88f,0f,6f,12f},
        };

        for (int i = 0; i < bgBuildings.GetLength(0); i++)
        {
            GameObject b = new GameObject($"BldSil_{i}");
            b.transform.SetParent(parent, false);
            b.transform.position = new Vector3(bgBuildings[i,0], bgBuildings[i,1] - 1f, 0f);
            b.transform.localScale = new Vector3(bgBuildings[i,2], bgBuildings[i,3], 1f);

            SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = VisualFactory.CreateRect(buildColor);
            sr.sortingOrder = sortOrder;

            // Ventanas del edificio (usando una List para acumularlas)
            List<Vector2> windowPositions = new List<Vector2>();
            int rows = Mathf.FloorToInt(bgBuildings[i,3] / 2f);
            int cols = Mathf.FloorToInt(bgBuildings[i,2] / 1.5f);

            for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
                windowPositions.Add(new Vector2(col, row));

            foreach (Vector2 wp in windowPositions)
            {
                // Ventana encendida/apagada aleatoriamente (Random)
                if (Random.value > 0.45f) continue;

                GameObject win = new GameObject("Win");
                win.transform.SetParent(b.transform, false);
                win.transform.localPosition = new Vector3(
                    -0.4f + wp.x * 0.55f,
                    0.3f + wp.y * 0.7f, 0f);
                win.transform.localScale = new Vector3(0.25f, 0.2f, 1f);
                SpriteRenderer wsr = win.AddComponent<SpriteRenderer>();
                wsr.sprite = VisualFactory.CreateRect(VisualFactory.WindowColor);
                wsr.sortingOrder = sortOrder + 1;
            }
        }
    }

    // ── 4. Nivel: suelo + plataformas ─────────────────────────────────────────
    private void CreateLevel()
    {
        GameObject levelRoot = new GameObject("Level");

        for (int i = 0; i < platforms.GetLength(0); i++)
        {
            bool isGround = (i == 0);
            CreatePlatform(levelRoot.transform, i,
                           platforms[i, 0], platforms[i, 1],
                           platforms[i, 2], platforms[i, 3], isGround);
        }

        CreateDecorations(levelRoot.transform);
        CreateVictoryFlag(levelRoot.transform);
    }

    private void CreatePlatform(Transform parent, int idx,
                                  float cx, float cy, float w, float h, bool isGround)
    {
        GameObject plat = new GameObject(isGround ? "MainGround" : $"Platform_{idx}");
        plat.transform.SetParent(parent, false);
        plat.transform.position = new Vector3(cx, cy, 0f);
        plat.layer = LAYER_GROUND;

        // Cuerpo de la plataforma
        SpriteRenderer sr = plat.AddComponent<SpriteRenderer>();
        Color fill = isGround ? VisualFactory.GroundBody : VisualFactory.PlatformBody;
        Color border = isGround ? VisualFactory.GroundTop : VisualFactory.PlatformTop;
        sr.sprite = VisualFactory.CreateRectWithBorder(fill, border, 32, 32, isGround ? 4 : 6);
        sr.sortingOrder = SORT_GROUND;
        plat.transform.localScale = new Vector3(w, h, 1f);

        // Collider
        BoxCollider2D col = plat.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        // Franja verde superior (pasto/borde)
        if (h >= 1f)
        {
            GameObject top = new GameObject("Top");
            top.transform.SetParent(plat.transform, false);
            float topH = isGround ? 0.15f : 0.2f;
            top.transform.localPosition = new Vector3(0f, 0.5f - topH * 0.5f / h, 0f);
            top.transform.localScale = new Vector3(1f, topH / h, 1f);

            SpriteRenderer topSR = top.AddComponent<SpriteRenderer>();
            topSR.sprite = VisualFactory.CreateRect(border);
            topSR.sortingOrder = SORT_GROUND + 1;
        }
    }

    // ── Decoraciones: antorchas, cajas, arbustos ───────────────────────────────
    private void CreateDecorations(Transform parent)
    {
        // Posiciones de cajas destructibles: (x, y)
        float[,] boxPositions = {
            { 18f, 1.5f}, { 38f, 1.5f}, { 55f, 1.5f},
            { 80f, 1.5f}, {105f, 1.5f}, {128f, 1.5f},
        };

        for (int i = 0; i < boxPositions.GetLength(0); i++)
        {
            CreateCrate(parent,
                new Vector3(boxPositions[i,0], boxPositions[i,1], 0f));
        }

        // Arbustos decorativos (sin colisión)
        float[] bushX = { 5f, 16f, 28f, 44f, 63f, 82f, 98f, 118f, 138f };
        foreach (float bx in bushX)
            CreateBush(parent, new Vector3(bx, 0.7f, 0f));

        // Antorchas (con animación de parpadeo)
        float[] torchX = { 8f, 22f, 42f, 62f, 85f, 108f, 130f, 148f };
        foreach (float tx in torchX)
            CreateTorch(parent, new Vector3(tx, 1.5f, 0f));
    }

    private void CreateCrate(Transform parent, Vector3 pos)
    {
        GameObject crate = new GameObject("Crate");
        crate.transform.SetParent(parent, false);
        crate.transform.position = pos;
        crate.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        Color woodColor  = new Color(0.55f, 0.38f, 0.18f);
        Color woodBorder = new Color(0.40f, 0.26f, 0.10f);

        SpriteRenderer sr = crate.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateRectWithBorder(woodColor, woodBorder, 32, 32, 5);
        sr.sortingOrder = SORT_DECO;

        BoxCollider2D col = crate.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        // Cruz de la caja (decorativa)
        CreateDecoPart(crate.transform, "H", VisualFactory.CreateRect(woodBorder, 32, 4),
                       new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.1f, 1f), SORT_DECO + 1);
        CreateDecoPart(crate.transform, "V", VisualFactory.CreateRect(woodBorder, 4, 32),
                       new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.9f, 1f), SORT_DECO + 1);

        DestructibleObject destr = crate.AddComponent<DestructibleObject>();
    }

    private void CreateBush(Transform parent, Vector3 pos)
    {
        Color bushGreen = new Color(0.20f, 0.45f, 0.12f);
        Color bushLight = new Color(0.30f, 0.60f, 0.18f);

        for (int i = 0; i < 3; i++)
        {
            GameObject circle = new GameObject($"Bush_{i}");
            circle.transform.SetParent(parent, false);
            float ox = (i - 1) * 0.45f;
            float oy = i == 1 ? 0.25f : 0f;
            circle.transform.position = pos + new Vector3(ox, oy, 0f);
            float s = i == 1 ? 0.75f : 0.60f;
            circle.transform.localScale = new Vector3(s, s, 1f);

            SpriteRenderer sr = circle.AddComponent<SpriteRenderer>();
            sr.sprite = VisualFactory.CreateCircle(i == 1 ? bushLight : bushGreen);
            sr.sortingOrder = SORT_DECO;
        }
    }

    private void CreateTorch(Transform parent, Vector3 pos)
    {
        // Palo
        GameObject torch = new GameObject("Torch");
        torch.transform.SetParent(parent, false);
        torch.transform.position = pos;

        CreateDecoPart(torch.transform, "Stick",
            VisualFactory.CreateRect(new Color(0.35f, 0.22f, 0.10f)),
            new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.5f, 1f), SORT_DECO);

        // Llama (con animación de parpadeo)
        GameObject flame = new GameObject("Flame");
        flame.transform.SetParent(torch.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        flame.transform.localScale = new Vector3(0.25f, 0.30f, 1f);
        SpriteRenderer flameSR = flame.AddComponent<SpriteRenderer>();
        flameSR.sprite = VisualFactory.CreateTriangle(new Color(1f, 0.6f, 0.1f));
        flameSR.sortingOrder = SORT_FX;

        SimpleAnimation anim = flame.AddComponent<SimpleAnimation>();
        // Play Flicker animation on start (configured in Awake)
    }

    private void CreateVictoryFlag(Transform parent)
    {
        GameObject flag = new GameObject("VictoryFlag");
        flag.transform.SetParent(parent, false);
        flag.transform.position = new Vector3(148f, 3f, 0f);

        // Poste
        CreateDecoPart(flag.transform, "Pole",
            VisualFactory.CreateRect(new Color(0.7f, 0.7f, 0.7f)),
            Vector3.zero, new Vector3(0.1f, 4f, 1f), SORT_DECO);

        // Bandera dorada
        GameObject flagPart = new GameObject("FlagMesh");
        flagPart.transform.SetParent(flag.transform, false);
        flagPart.transform.localPosition = new Vector3(0.5f, 1.8f, 0f);
        flagPart.transform.localScale    = new Vector3(1.2f, 0.8f, 1f);
        SpriteRenderer sr = flagPart.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateRect(VisualFactory.VictoryColor);
        sr.sortingOrder = SORT_DECO + 2;

        SimpleAnimation anim = flagPart.AddComponent<SimpleAnimation>();
    }

    // ── 5. Jugador ────────────────────────────────────────────────────────────
    private void CreatePlayer()
    {
        playerObj = new GameObject("Player");
        playerObj.tag = "Player";
        playerObj.layer = LAYER_PLAYER;
        playerObj.transform.position = new Vector3(3f, 2f, 0f);

        // ─ Cuerpo principal (azul) ─
        SpriteRenderer bodySR = playerObj.AddComponent<SpriteRenderer>();
        bodySR.sprite = VisualFactory.CreateRectWithBorder(
            VisualFactory.PlayerBody,
            new Color(0.08f, 0.25f, 0.70f),
            24, 32, 3);
        bodySR.sortingOrder = SORT_PLAYER;
        playerObj.transform.localScale = new Vector3(0.85f, 1.1f, 1f);

        // ─ Cabeza (azul claro) ─
        GameObject head = CreateDecoPart(playerObj.transform, "Head",
            VisualFactory.CreateCircle(VisualFactory.PlayerHead,
                new Color(0.40f, 0.65f, 0.95f)),
            new Vector3(0f, 0.75f, 0f), new Vector3(0.75f, 0.65f, 1f), SORT_PLAYER + 1);

        // ─ Ojos (negro + blanco) ─
        CreateDecoPart(head.transform, "EyeL",
            VisualFactory.CreateCircle(Color.white),
            new Vector3(-0.2f, 0.1f, 0f), new Vector3(0.25f, 0.25f, 1f), SORT_PLAYER + 2);
        CreateDecoPart(head.transform, "EyeR",
            VisualFactory.CreateCircle(Color.white),
            new Vector3( 0.2f, 0.1f, 0f), new Vector3(0.25f, 0.25f, 1f), SORT_PLAYER + 2);
        CreateDecoPart(head.transform, "PupilL",
            VisualFactory.CreateCircle(Color.black),
            new Vector3(-0.2f, 0.1f, 0f), new Vector3(0.12f, 0.12f, 1f), SORT_PLAYER + 3);
        CreateDecoPart(head.transform, "PupilR",
            VisualFactory.CreateCircle(Color.black),
            new Vector3( 0.2f, 0.1f, 0f), new Vector3(0.12f, 0.12f, 1f), SORT_PLAYER + 3);

        // ─ Casco ─
        CreateDecoPart(head.transform, "Helmet",
            VisualFactory.CreateRect(new Color(0.06f, 0.18f, 0.55f), 24, 12),
            new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.35f, 1f), SORT_PLAYER + 2);

        // ─ Arma (naranja) ─
        GameObject gunRoot = new GameObject("GunRoot");
        gunRoot.transform.SetParent(playerObj.transform, false);
        gunRoot.transform.localPosition = new Vector3(0.5f, -0.05f, 0f);

        CreateDecoPart(gunRoot.transform, "GunBody",
            VisualFactory.CreateRectWithBorder(VisualFactory.PlayerGun,
                new Color(0.65f, 0.28f, 0.02f), 24, 10, 2),
            Vector3.zero, new Vector3(0.65f, 0.22f, 1f), SORT_PLAYER + 1);

        // ─ Firepoint ─
        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(playerObj.transform, false);
        firePoint.transform.localPosition = new Vector3(0.7f, -0.05f, 0f);

        // ─ GroundCheck ─
        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(playerObj.transform, false);
        groundCheck.transform.localPosition = new Vector3(0f, -0.55f, 0f);

        // ─ Física ─
        Rigidbody2D rb = playerObj.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.gravityScale = 3f;

        BoxCollider2D col = playerObj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.7f, 0.95f);
        col.offset = new Vector2(0f, -0.05f);

        // ─ Animator (vacío, scripts usan null-conditional) ─
        playerObj.AddComponent<Animator>();

        // ─ PlayerController ─
        PlayerController pc = playerObj.AddComponent<PlayerController>();
        GameObject playerBullet = CreateBulletPrefab("PlayerBullet",
            new Color(0.9f, 0.95f, 0.3f)); // bala amarilla del jugador
        pc.Setup(firePoint.transform, groundCheck.transform,
                 1 << LAYER_GROUND, playerBullet);

        // Animación idle suave
        SimpleAnimation idleAnim = playerObj.AddComponent<SimpleAnimation>();

        // ─ Cámara sigue al jugador ─
        CameraFollow follow = Camera.main?.GetComponent<CameraFollow>();
        if (follow) follow.SetTarget(playerObj.transform);
    }

    // ── 6. Coleccionables ─────────────────────────────────────────────────────
    private void CreateCollectibles()
    {
        GameObject collectRoot = new GameObject("Collectibles");

        // ── Monedas ──────────────────────────────────────────────────────────
        for (int i = 0; i < coinPositions.GetLength(0); i++)
        {
            CreateCoin(collectRoot.transform,
                new Vector3(coinPositions[i,0], coinPositions[i,1], 0f),
                i % 6 == 0); // cada 6ta moneda es dorada
        }

        // ── Botiquines ────────────────────────────────────────────────────────
        for (int i = 0; i < healthPositions.GetLength(0); i++)
        {
            CreateHealthPack(collectRoot.transform,
                new Vector3(healthPositions[i,0], healthPositions[i,1], 0f));
        }

        // ── Power-ups ─────────────────────────────────────────────────────────
        for (int i = 0; i < powerUpPositions.GetLength(0); i++)
        {
            CreatePowerUp(collectRoot.transform,
                new Vector3(powerUpPositions[i,0], powerUpPositions[i,1], 0f));
        }
    }

    private void CreateCoin(Transform parent, Vector3 pos, bool golden = false)
    {
        GameObject coin = new GameObject(golden ? "GoldenCoin" : "Coin");
        coin.transform.SetParent(parent, false);
        coin.transform.position = pos;
        coin.layer = LAYER_COLLECTIBLE;

        float s = golden ? 0.55f : 0.45f;
        coin.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = coin.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateCircle(
            golden ? VisualFactory.CoinColor : new Color(0.85f, 0.65f, 0.10f),
            golden ? VisualFactory.CoinShine : new Color(0.70f, 0.50f, 0.05f));
        sr.sortingOrder = SORT_FX;

        // Brillo interior
        if (golden)
        {
            CreateDecoPart(coin.transform, "Shine",
                VisualFactory.CreateCircle(new Color(1f, 1f, 0.8f, 0.6f)),
                new Vector3(-0.2f, 0.2f, 0f), new Vector3(0.3f, 0.3f, 1f), SORT_FX + 1);
        }

        CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        CoinCollectible cc = coin.AddComponent<CoinCollectible>();
        if (golden) SetPrivateField(cc, "isGolden", true);

        // Animación de giro
        SimpleAnimation anim = coin.AddComponent<SimpleAnimation>();
        SetPrivateField(anim, "animType", SimpleAnimation.AnimationType.Spin);
        SetPrivateField(anim, "speed", Random.Range(1.8f, 3.2f));
    }

    private void CreateHealthPack(Transform parent, Vector3 pos)
    {
        GameObject pack = new GameObject("HealthPack");
        pack.transform.SetParent(parent, false);
        pack.transform.position = pos;
        pack.layer = LAYER_COLLECTIBLE;
        pack.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        SpriteRenderer sr = pack.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateCross(VisualFactory.HealthColor, VisualFactory.HealthCross);
        sr.sortingOrder = SORT_FX;

        // Borde/fondo blanco
        CreateDecoPart(pack.transform, "BG",
            VisualFactory.CreateRect(new Color(0.9f, 1f, 0.9f)),
            Vector3.zero, new Vector3(0.85f, 0.85f, 1f), SORT_FX - 1);

        CircleCollider2D col = pack.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        pack.AddComponent<HealthPackCollectible>();

        SimpleAnimation anim = pack.AddComponent<SimpleAnimation>();
        SetPrivateField(anim, "animType", SimpleAnimation.AnimationType.IdleBob);
        SetPrivateField(anim, "intensity", 0.1f);
    }

    private void CreatePowerUp(Transform parent, Vector3 pos)
    {
        GameObject pu = new GameObject("PowerUp");
        pu.transform.SetParent(parent, false);
        pu.transform.position = pos;
        pu.layer = LAYER_COLLECTIBLE;
        pu.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

        SpriteRenderer sr = pu.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateDiamond(VisualFactory.PowerUpColor,
                                                 new Color(1f, 0.8f, 0.95f));
        sr.sortingOrder = SORT_FX;

        CircleCollider2D col = pu.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        PowerUpCollectible puc = pu.AddComponent<PowerUpCollectible>();
        SetPrivateField(puc, "randomizeType", true);

        SimpleAnimation anim = pu.AddComponent<SimpleAnimation>();
        SetPrivateField(anim, "animType", SimpleAnimation.AnimationType.Pulse);
        SetPrivateField(anim, "colorA", VisualFactory.PowerUpColor);
        SetPrivateField(anim, "colorB", new Color(1f, 0.5f, 0.9f));
    }

    // ── 7. EnemySpawner ────────────────────────────────────────────────────────
    private void CreateSpawner()
    {
        GameObject spawnerObj = new GameObject("EnemySpawner");
        spawnerObj.transform.position = Vector3.zero;

        // Crear prefabs de enemigos
        GameObject basicPrefab  = CreateEnemyPrefab("BasicEnemy",  EnemyType.Basic);
        GameObject fastPrefab   = CreateEnemyPrefab("FastEnemy",   EnemyType.Fast);
        GameObject heavyPrefab  = CreateEnemyPrefab("HeavyEnemy",  EnemyType.Heavy);

        // Crear puntos de spawn (Arreglo de Transforms)
        spawnPointList.Clear();
        for (int i = 0; i < spawnPositions.GetLength(0); i++)
        {
            GameObject sp = new GameObject($"SpawnPoint_{i+1}");
            sp.transform.SetParent(spawnerObj.transform, false);
            sp.transform.position = new Vector3(spawnPositions[i,0], spawnPositions[i,1], 0f);

            // Indicador visual (solo en editor)
            SpriteRenderer sr = sp.AddComponent<SpriteRenderer>();
            sr.sprite = VisualFactory.CreateTriangle(
                new Color(1f, 0f, 0f, 0.15f), 16, false);
            sr.sortingOrder = SORT_DECO - 5;

            spawnPointList.Add(sp.transform);
        }

        EnemySpawner spawner = spawnerObj.AddComponent<EnemySpawner>();
        spawner.Setup(basicPrefab, fastPrefab, heavyPrefab, spawnPointList.ToArray());
    }

    private enum EnemyType { Basic, Fast, Heavy }

    private GameObject CreateEnemyPrefab(string name, EnemyType type)
    {
        // Crear como prefab en memoria (desactivado hasta que se instancie)
        GameObject enemy = new GameObject(name);
        enemy.tag = "Enemy";
        enemy.layer = LAYER_ENEMY;
        enemy.SetActive(false); // inactivo como prefab

        // ─ Visual según tipo ─────────────────────────────────────────────────
        Color bodyColor, headColor, accentColor;
        Vector3 bodyScale;

        switch (type)
        {
            case EnemyType.Fast:
                bodyColor   = VisualFactory.FastBody;
                headColor   = VisualFactory.FastHead;
                accentColor = VisualFactory.FastAccent;
                bodyScale   = new Vector3(0.65f, 0.90f, 1f);
                break;
            case EnemyType.Heavy:
                bodyColor   = VisualFactory.HeavyBody;
                headColor   = VisualFactory.HeavyHead;
                accentColor = VisualFactory.HeavyArmor;
                bodyScale   = new Vector3(1.35f, 1.70f, 1f);
                break;
            default: // Basic
                bodyColor   = VisualFactory.BasicBody;
                headColor   = VisualFactory.BasicHead;
                accentColor = VisualFactory.BasicGun;
                bodyScale   = new Vector3(0.85f, 1.10f, 1f);
                break;
        }

        // Cuerpo
        SpriteRenderer bodySR = enemy.AddComponent<SpriteRenderer>();
        bodySR.sprite = VisualFactory.CreateRectWithBorder(
            bodyColor, DarkenColor(bodyColor, 0.6f), 24, 32, 3);
        bodySR.sortingOrder = SORT_ENEMY;
        enemy.transform.localScale = bodyScale;

        // Cabeza
        GameObject head = CreateDecoPart(enemy.transform, "Head",
            VisualFactory.CreateCircle(headColor, DarkenColor(headColor, 0.5f)),
            new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 0.6f, 1f), SORT_ENEMY + 1);

        // Ojos (blancos con pupila roja/negra — aspecto amenazante)
        Color eyeColor = type == EnemyType.Heavy ?
            new Color(1f, 0.5f, 0.1f) : Color.white;
        CreateDecoPart(head.transform, "EyeL",
            VisualFactory.CreateCircle(eyeColor),
            new Vector3(-0.22f, 0.05f, 0f), new Vector3(0.28f, 0.28f, 1f), SORT_ENEMY + 2);
        CreateDecoPart(head.transform, "EyeR",
            VisualFactory.CreateCircle(eyeColor),
            new Vector3( 0.22f, 0.05f, 0f), new Vector3(0.28f, 0.28f, 1f), SORT_ENEMY + 2);

        Color pupilColor = type == EnemyType.Heavy ? Color.red : Color.black;
        CreateDecoPart(head.transform, "PupilL",
            VisualFactory.CreateCircle(pupilColor),
            new Vector3(-0.22f, 0.05f, 0f), new Vector3(0.14f, 0.14f, 1f), SORT_ENEMY + 3);
        CreateDecoPart(head.transform, "PupilR",
            VisualFactory.CreateCircle(pupilColor),
            new Vector3( 0.22f, 0.05f, 0f), new Vector3(0.14f, 0.14f, 1f), SORT_ENEMY + 3);

        // Detalles adicionales por tipo
        if (type == EnemyType.Basic || type == EnemyType.Heavy)
        {
            // Arma
            float gunX = type == EnemyType.Heavy ? 0.65f : 0.55f;
            CreateDecoPart(enemy.transform, "Gun",
                VisualFactory.CreateRectWithBorder(accentColor,
                    DarkenColor(accentColor, 0.5f), 20, 8, 2),
                new Vector3(gunX, -0.05f, 0f),
                new Vector3(type == EnemyType.Heavy ? 0.75f : 0.55f, 0.22f, 1f),
                SORT_ENEMY + 1);
        }

        if (type == EnemyType.Heavy)
        {
            // Hombros de armadura
            CreateDecoPart(enemy.transform, "ShoulderL",
                VisualFactory.CreateRect(accentColor),
                new Vector3(-0.55f, 0.3f, 0f), new Vector3(0.35f, 0.5f, 1f), SORT_ENEMY + 1);
            CreateDecoPart(enemy.transform, "ShoulderR",
                VisualFactory.CreateRect(accentColor),
                new Vector3( 0.55f, 0.3f, 0f), new Vector3(0.35f, 0.5f, 1f), SORT_ENEMY + 1);
            // Barra de vida visible (solo para el pesado)
            CreateHealthBar(enemy.transform);
        }

        if (type == EnemyType.Fast)
        {
            // Sombra de movimiento (líneas de velocidad)
            for (int i = 1; i <= 3; i++)
            {
                float alpha = 0.3f - i * 0.08f;
                CreateDecoPart(enemy.transform, $"Trail_{i}",
                    VisualFactory.CreateRect(new Color(bodyColor.r, bodyColor.g, bodyColor.b, alpha)),
                    new Vector3(-i * 0.25f, 0f, 0f), new Vector3(0.65f, 0.90f, 1f),
                    SORT_ENEMY - i);
            }
        }

        // ─ Física ─
        Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 3f;

        BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.75f, 0.9f);

        enemy.AddComponent<Animator>();

        // ─ Script de enemigo según tipo ─
        LayerMask playerMask = 1 << LAYER_PLAYER;
        LayerMask groundMask = 1 << LAYER_GROUND;

        switch (type)
        {
            case EnemyType.Basic:
                BasicEnemy be = enemy.AddComponent<BasicEnemy>();
                be.Setup(playerMask, groundMask, CreateBulletPrefab("EnemyBullet",
                    new Color(1f, 0.3f, 0.3f)));
                break;
            case EnemyType.Fast:
                FastEnemy fe = enemy.AddComponent<FastEnemy>();
                fe.Setup(playerMask, groundMask);
                break;
            case EnemyType.Heavy:
                HeavyEnemy he = enemy.AddComponent<HeavyEnemy>();
                he.Setup(playerMask, groundMask, CreateBulletPrefab("HeavyBullet",
                    new Color(0.6f, 0.1f, 1f)));
                break;
        }

        // Drops del enemigo (usados por EnemyBase.TryDropItem)
        SetupEnemyDrops(enemy, type);

        return enemy;
    }

    private void CreateHealthBar(Transform parent)
    {
        GameObject barBG = new GameObject("HPBarBG");
        barBG.transform.SetParent(parent, false);
        barBG.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        barBG.transform.localScale    = new Vector3(0.8f, 0.12f, 1f);

        SpriteRenderer bgSR = barBG.AddComponent<SpriteRenderer>();
        bgSR.sprite = VisualFactory.CreateRect(new Color(0.2f, 0.2f, 0.2f));
        bgSR.sortingOrder = SORT_ENEMY + 5;

        GameObject barFill = new GameObject("HPBarFill");
        barFill.transform.SetParent(barBG.transform, false);
        barFill.transform.localPosition = Vector3.zero;
        barFill.transform.localScale    = Vector3.one;
        SpriteRenderer fillSR = barFill.AddComponent<SpriteRenderer>();
        fillSR.sprite = VisualFactory.CreateRect(Color.red);
        fillSR.sortingOrder = SORT_ENEMY + 6;

        EnemyHealthBar hb = parent.gameObject.AddComponent<EnemyHealthBar>();
        hb.SetFillTransform(barFill.transform);
    }

    private void SetupEnemyDrops(GameObject enemy, EnemyType type)
    {
        // Crear prefabs de drops para el enemigo
        // (se asignan en el script EnemyBase via Setup)
        GameObject coinPrefab  = CreateSimpleDropPrefab("DropCoin",  typeof(CoinCollectible),
            VisualFactory.CreateCircle(VisualFactory.CoinColor), 0.4f);
        GameObject healthPrefab = CreateSimpleDropPrefab("DropHealth", typeof(HealthPackCollectible),
            VisualFactory.CreateCross(VisualFactory.HealthColor, VisualFactory.HealthCross), 0.45f);

        GameObject[] drops = type == EnemyType.Heavy
            ? new[] { coinPrefab, coinPrefab, healthPrefab }
            : new[] { coinPrefab, healthPrefab };

        EnemyBase eb = enemy.GetComponent<EnemyBase>();
        if (eb) eb.SetDrops(drops, type == EnemyType.Heavy ? 1f : 0.6f);
    }

    private GameObject CreateSimpleDropPrefab(string name, System.Type collectType,
                                               Sprite sprite, float size)
    {
        GameObject obj = new GameObject(name);
        obj.SetActive(false);
        obj.layer = LAYER_COLLECTIBLE;
        obj.transform.localScale = new Vector3(size, size, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = SORT_FX;

        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        obj.AddComponent(collectType);
        return obj;
    }

    // ── 8. Bala prefab ────────────────────────────────────────────────────────
    public static GameObject CreateBulletPrefab(string name, Color color)
    {
        GameObject bullet = new GameObject(name);
        bullet.SetActive(false);

        SpriteRenderer sr = bullet.AddComponent<SpriteRenderer>();
        sr.sprite = VisualFactory.CreateCircle(color, new Color(1f, 1f, 1f, 0.8f), 16);
        sr.sortingOrder = SORT_FX + 2;
        bullet.transform.localScale = new Vector3(0.3f, 0.3f, 1f);

        Rigidbody2D rb = bullet.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = bullet.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        bullet.AddComponent<Bullet>();
        return bullet;
    }

    // ── 9. LevelManager y zona de victoria ────────────────────────────────────
    private void CreateLevelManager()
    {
        GameObject lm = new GameObject("LevelManager");
        LevelManager levelMgr = lm.AddComponent<LevelManager>();

        // Checkpoints
        float[] checkX = { 40f, 80f, 120f };
        Transform[] checkTransforms = new Transform[checkX.Length];
        for (int i = 0; i < checkX.Length; i++)
        {
            GameObject cp = new GameObject($"Checkpoint_{i+1}");
            cp.transform.position = new Vector3(checkX[i], 1.5f, 0f);
            checkTransforms[i] = cp.transform;

            // Visual de checkpoint
            CreateDecoPart(cp.transform, "Flag",
                VisualFactory.CreateRect(VisualFactory.CheckpointCol),
                new Vector3(0.15f, 0.5f, 0f), new Vector3(0.5f, 0.6f, 1f), SORT_DECO + 3);
            CreateDecoPart(cp.transform, "Pole",
                VisualFactory.CreateRect(Color.gray),
                Vector3.zero, new Vector3(0.08f, 1.5f, 1f), SORT_DECO + 2);
        }

        levelMgr.SetCheckpoints(checkTransforms);
    }

    private void CreateVictoryZone()
    {
        GameObject vz = new GameObject("VictoryZoneTrigger");
        vz.transform.position = new Vector3(148f, 1.5f, 0f);

        BoxCollider2D col = vz.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3f, 4f);

        vz.AddComponent<VictoryZoneTrigger>();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private GameObject CreateDecoPart(Transform parent, string name, Sprite sprite,
                                       Vector3 localPos, Vector3 localScale, int sortOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortOrder;
        return obj;
    }

    private Color DarkenColor(Color c, float factor)
        => new Color(c.r * factor, c.g * factor, c.b * factor, c.a);

    /// <summary>
    /// Establece campos privados via Reflection para configurar componentes sin exponer toda la API.
    /// </summary>
    private void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null) field.SetValue(target, value);
        else Debug.LogWarning($"[LevelBuilder] Campo '{fieldName}' no encontrado en {target.GetType().Name}");
    }
}
