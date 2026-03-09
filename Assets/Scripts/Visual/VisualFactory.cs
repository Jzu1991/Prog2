using UnityEngine;

/// <summary>
/// VisualFactory - Crea sprites coloreados en tiempo de ejecución sin necesidad de assets.
/// Toda la apariencia del juego se genera con esta clase usando Texture2D.
/// </summary>
public static class VisualFactory
{
    // ── Colores del juego ─────────────────────────────────────────────────────
    // Jugador
    public static readonly Color PlayerBody    = new Color(0.15f, 0.39f, 0.92f); // azul brillante
    public static readonly Color PlayerHead    = new Color(0.58f, 0.77f, 0.99f); // azul claro
    public static readonly Color PlayerGun     = new Color(0.98f, 0.45f, 0.09f); // naranja

    // Enemigo Básico (soldado rojo)
    public static readonly Color BasicBody     = new Color(0.86f, 0.15f, 0.15f); // rojo
    public static readonly Color BasicHead     = new Color(0.60f, 0.07f, 0.07f); // rojo oscuro
    public static readonly Color BasicGun      = new Color(0.30f, 0.30f, 0.30f); // gris

    // Enemigo Rápido (corredor naranja)
    public static readonly Color FastBody      = new Color(0.97f, 0.62f, 0.07f); // ámbar
    public static readonly Color FastHead      = new Color(1.00f, 0.85f, 0.30f); // amarillo
    public static readonly Color FastAccent    = new Color(0.85f, 0.33f, 0.00f); // naranja oscuro

    // Enemigo Pesado (tanque púrpura)
    public static readonly Color HeavyBody     = new Color(0.43f, 0.16f, 0.85f); // púrpura
    public static readonly Color HeavyHead     = new Color(0.30f, 0.11f, 0.60f); // púrpura oscuro
    public static readonly Color HeavyArmor    = new Color(0.20f, 0.20f, 0.25f); // gris oscuro

    // Coleccionables
    public static readonly Color CoinColor     = new Color(1.00f, 0.75f, 0.14f); // dorado
    public static readonly Color CoinShine     = new Color(1.00f, 0.95f, 0.60f); // brillo
    public static readonly Color HealthColor   = new Color(0.06f, 0.73f, 0.51f); // verde
    public static readonly Color HealthCross   = new Color(0.90f, 0.98f, 0.90f); // blanco verdoso
    public static readonly Color PowerUpColor  = new Color(0.93f, 0.28f, 0.60f); // rosa/magenta

    // Escenario
    public static readonly Color SkyFar        = new Color(0.07f, 0.07f, 0.18f); // azul noche
    public static readonly Color SkyMid        = new Color(0.09f, 0.13f, 0.25f); // azul oscuro
    public static readonly Color SkyNear       = new Color(0.06f, 0.20f, 0.38f); // azul
    public static readonly Color GroundTop     = new Color(0.35f, 0.54f, 0.24f); // verde pasto
    public static readonly Color GroundBody    = new Color(0.29f, 0.20f, 0.16f); // marrón tierra
    public static readonly Color PlatformTop   = new Color(0.42f, 0.62f, 0.30f); // verde claro
    public static readonly Color PlatformBody  = new Color(0.42f, 0.30f, 0.17f); // marrón plataforma
    public static readonly Color BuildingColor = new Color(0.15f, 0.16f, 0.22f); // gris oscuro edificio
    public static readonly Color WindowColor   = new Color(0.95f, 0.85f, 0.40f); // amarillo ventana
    public static readonly Color VictoryColor  = new Color(1.00f, 0.84f, 0.00f); // dorado victoria
    public static readonly Color CheckpointCol = new Color(0.00f, 0.80f, 1.00f); // cyan

    // ── Creación de Sprites ───────────────────────────────────────────────────

    /// <summary>Crea un sprite de rectángulo sólido con el color dado.</summary>
    public static Sprite CreateRect(Color color, int texWidth = 32, int texHeight = 32)
    {
        Texture2D tex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[texWidth * texHeight];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, texWidth, texHeight),
                             new Vector2(0.5f, 0.5f), texWidth);
    }

    /// <summary>Crea un sprite circular (para monedas, balas, etc.).</summary>
    public static Sprite CreateCircle(Color fillColor, Color? borderColor = null, int size = 32)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color border = borderColor ?? Color.clear;
        float cx = size / 2f, cy = size / 2f, r = size / 2f - 1f;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - cx, dy = y - cy;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist < r - 1f)       pixels[y * size + x] = fillColor;
            else if (dist < r + 0.5f) pixels[y * size + x] = borderColor.HasValue ? border : fillColor;
            else                      pixels[y * size + x] = Color.clear;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>Crea un sprite de cruz/más (para botiquines).</summary>
    public static Sprite CreateCross(Color bgColor, Color crossColor, int size = 32)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[size * size];

        int thick = size / 5;
        int center = size / 2;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool inHoriz = Mathf.Abs(y - center) < thick;
            bool inVert  = Mathf.Abs(x - center) < thick;
            pixels[y * size + x] = (inHoriz || inVert) ? crossColor : bgColor;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>Crea un sprite de rombo/diamante (para power-ups).</summary>
    public static Sprite CreateDiamond(Color color, Color? innerColor = null, int size = 32)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        float cx = size / 2f, cy = size / 2f, half = size / 2f - 1f;
        Color inner = innerColor ?? Color.white;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dist = (Mathf.Abs(x - cx) + Mathf.Abs(y - cy)) / half;
            if (dist <= 0.7f)       pixels[y * size + x] = inner;
            else if (dist <= 1f)    pixels[y * size + x] = color;
            else                    pixels[y * size + x] = Color.clear;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>
    /// Crea un sprite de rectángulo con borde y color de relleno distintos.
    /// Útil para plataformas (borde verde, interior marrón).
    /// </summary>
    public static Sprite CreateRectWithBorder(Color fill, Color border,
                                               int w = 32, int h = 32, int borderPx = 3)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            bool onBorder = (x < borderPx || x >= w - borderPx ||
                             y < borderPx || y >= h - borderPx);
            pixels[y * w + x] = onBorder ? border : fill;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h),
                             new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
    }

    /// <summary>
    /// Crea un sprite con gradiente vertical (para fondos de cielo).
    /// </summary>
    public static Sprite CreateGradient(Color top, Color bottom, int w = 64, int h = 64)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            pixels[y * w + x] = Color.Lerp(bottom, top, (float)y / h);

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h),
                             new Vector2(0.5f, 0.5f), 1f);
    }

    /// <summary>Crea un sprite de triángulo (banderas, flechas).</summary>
    public static Sprite CreateTriangle(Color color, int size = 32, bool pointUp = true)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float t = pointUp ? (float)y / size : 1f - (float)y / size;
            float halfWidth = (size / 2f) * t;
            float cx = size / 2f;
            pixels[y * size + x] = (Mathf.Abs(x - cx) < halfWidth) ? color : Color.clear;
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0f), size);
    }

    // ── Helpers para crear GameObjects con SpriteRenderer ────────────────────

    /// <summary>Crea un GameObject decorativo (sin física) con el sprite dado.</summary>
    public static GameObject CreateVisualObject(string name, Sprite sprite,
                                                 Transform parent = null,
                                                 int sortingOrder = 0,
                                                 string sortingLayer = "Default")
    {
        GameObject obj = new GameObject(name);
        if (parent) obj.transform.SetParent(parent, false);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        if (!string.IsNullOrEmpty(sortingLayer))
            sr.sortingLayerName = sortingLayer;

        return obj;
    }

    /// <summary>Aplica un sprite coloreado a un SpriteRenderer existente.</summary>
    public static void ApplyRect(SpriteRenderer sr, Color color)
    {
        sr.sprite = CreateRect(color);
        sr.color = Color.white; // el color ya está en el sprite
    }
}
