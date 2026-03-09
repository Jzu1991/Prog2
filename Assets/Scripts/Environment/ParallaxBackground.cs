using UnityEngine;

/// <summary>
/// ParallaxBackground - Efecto de parallax para el fondo del nivel.
/// Demuestra: Time.deltaTime, arreglos de capas de fondo, movimiento relativo.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxLayer
    {
        public Transform layerTransform;
        [Range(0f, 1f)] public float parallaxFactor = 0.5f; // 0=fijo, 1=sigue cámara
        public bool infiniteHorizontal = true;
        public bool infiniteVertical = false;
    }

    [Header("Capas de Parallax")]
    [SerializeField] private ParallaxLayer[] layers; // Arreglo de capas

    [Header("Configuración")]
    [SerializeField] private Camera targetCamera;

    private Vector3 lastCameraPos;
    private float[] layerTextureWidths;

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera) lastCameraPos = targetCamera.transform.position;

        // Precalcular anchos de las capas para el efecto infinito
        layerTextureWidths = new float[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].layerTransform != null)
            {
                SpriteRenderer sr = layers[i].layerTransform.GetComponent<SpriteRenderer>();
                layerTextureWidths[i] = sr != null ? sr.bounds.size.x : 20f;
            }
        }
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        Vector3 cameraDelta = targetCamera.transform.position - lastCameraPos;

        // Mover cada capa según su factor de parallax (uso de Arreglo)
        for (int i = 0; i < layers.Length; i++)
        {
            ParallaxLayer layer = layers[i];
            if (layer.layerTransform == null) continue;

            float parallaxX = layer.infiniteHorizontal ? cameraDelta.x * layer.parallaxFactor : 0f;
            float parallaxY = layer.infiniteVertical   ? cameraDelta.y * layer.parallaxFactor : 0f;

            layer.layerTransform.position += new Vector3(parallaxX, parallaxY, 0f);

            // Scroll infinito: teleportar la capa cuando sale del campo de visión
            if (layer.infiniteHorizontal && layerTextureWidths[i] > 0)
            {
                float distFromCamera = targetCamera.transform.position.x - layer.layerTransform.position.x;
                if (Mathf.Abs(distFromCamera) >= layerTextureWidths[i])
                {
                    float direction = Mathf.Sign(distFromCamera);
                    layer.layerTransform.position += new Vector3(
                        direction * layerTextureWidths[i], 0f, 0f);
                }
            }
        }

        lastCameraPos = targetCamera.transform.position;
    }
}
