using UnityEngine;

public class PieceHighlight : MonoBehaviour
{
    [Header("Flotar y girar")]
    public float floatAmplitude = 0.15f;
    public float floatFrequency = 2.5f;
    public float rotateSpeed = 60f;

    [Header("Brillo por emisión (opcional)")]
    public bool pulseEmission = true;
    public Color emissionColor = new Color(1f, 0.8f, 0.2f); // Dorado cálido
    public float minIntensity = 0.5f;
    public float maxIntensity = 2.0f;
    public float pulseSpeed = 3f;

    private Vector3 startPos;
    private Material matInstance;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void OnEnable()
    {
        // al volver a activarse (por ejemplo, si la pieza se cayó en otro sitio) flota desde su nueva posición
        startPos = transform.position;
        SubirSobreLoQueTengaDebajo();
    }

    private void Start()
    {
        startPos = transform.position;
        SubirSobreLoQueTengaDebajo();

        // el primer renderer visible (la figura original puede estar escondida debajo del modelo 3D)
        Renderer rend = null;
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.enabled) { rend = r; break; }
        if (rend != null)
        {
            matInstance = rend.material; // Instancia propia para no alterar otros objetos
            if (pulseEmission && matInstance.HasProperty(EmissionColorId))
            {
                matInstance.EnableKeyword("_EMISSION");
            }
        }
    }

    /// <summary>
    /// Si la pieza quedó metida en una mesa u otro mueble (por ejemplo, al agrandarla), la sube
    /// para que flote y gire encima en vez de atravesarlo.
    /// </summary>
    private void SubirSobreLoQueTengaDebajo()
    {
        var b = new Bounds(transform.position, Vector3.zero);
        bool hay = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        if (!hay) return;
        float desde = b.max.y + 3f;
        float arribaDeTodo = float.MinValue;
        foreach (var hit in Physics.RaycastAll(new Vector3(b.center.x, desde, b.center.z), Vector3.down, desde - b.min.y + 0.01f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider is TerrainCollider || hit.collider.CompareTag("Player")) continue;
            if (hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic) continue; // algo que se mueve
            if (hit.point.y > arribaDeTodo) arribaDeTodo = hit.point.y;
        }
        if (arribaDeTodo == float.MinValue) return;
        float subir = arribaDeTodo + floatAmplitude + 0.1f - b.min.y;
        if (subir > 0f) startPos.y += subir;
    }

    private void Update()
    {
        // Flotar arriba y abajo suavemente
        float newY = startPos.y + Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        transform.position = new Vector3(startPos.x, newY, startPos.z);

        // Girar sobre su eje vertical
        transform.Rotate(Vector3.up * rotateSpeed * Time.deltaTime, Space.World);

        // Pulsar brillo si el material soporta emisión
        if (pulseEmission && matInstance != null && matInstance.HasProperty(EmissionColorId))
        {
            float lerp = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            float intensity = Mathf.Lerp(minIntensity, maxIntensity, lerp);
            matInstance.SetColor(EmissionColorId, emissionColor * intensity);
        }
    }
}