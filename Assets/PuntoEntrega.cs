using UnityEngine;

/// <summary>
/// Lugar donde se arma el Año Viejo: al entrar con piezas, se entregan todas.
/// Si dentro de este objeto está la silla ("Silla (modelo 3D)"), la zona de entrega se va con la silla:
/// puedes mover la silla a donde quieras y ahí se entregan las piezas.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PuntoEntrega : MonoBehaviour
{
    [Tooltip("Hacia dónde vuelan las piezas al entregarlas. Si está vacío, a la silla (o al centro de este punto).")]
    public Transform destino;

    [Tooltip("Tamaño mínimo de la zona de entrega alrededor de la silla, en metros.")]
    public float tamanoZona = 3.5f;

    [Tooltip("La silla mira hacia la cámara (de frente, como se ve el personaje) y el letrero queda detrás de ella.")]
    public bool sillaDeFrente = true;

    [Tooltip("Giro extra de la silla en grados, por si se ve al revés (prueba 0 o 180). El Año Viejo sentado gira con ella.")]
    public float giroDeLaSilla = 0f;

    [Tooltip("La silla tiene el mismo tamaño a lo alto, ancho y fondo (si no, se ve aplastada).")]
    public bool sillaProporcionada = true;

    [Tooltip("Ancho del letrero en metros.")]
    public float anchoDelLetrero = 3.2f;

    [Tooltip("Cuánto se inclina el letrero hacia atrás para leerse bien desde la cámara (grados).")]
    public float inclinacionLetrero = 20f;

    /// <summary>La silla del Año Viejo, si está dentro de este punto.</summary>
    public Transform Silla { get; private set; }

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        Silla = transform.Find("Silla (modelo 3D)");
        if (Silla == null) { var g = GameObject.Find("Silla (modelo 3D)"); if (g != null) Silla = g.transform; }
        if (Silla == null) return;
        if (destino == null) destino = Silla;
        if (sillaDeFrente) PonerDeFrente();

        // la zona de entrega queda donde está la silla, aunque la hayan movido
        if (TryGetComponent<BoxCollider>(out var zona))
        {
            Vector3 local = transform.InverseTransformPoint(Silla.position);
            zona.center = new Vector3(local.x, zona.center.y, local.z);
            Vector3 escala = transform.lossyScale;
            float minimo = tamanoZona / Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(escala.x), Mathf.Abs(escala.z)));
            zona.size = new Vector3(Mathf.Max(zona.size.x, minimo), zona.size.y, Mathf.Max(zona.size.z, minimo));
        }
    }

    /// <summary>La silla mira hacia la cámara y el letrero queda detrás de la silla, de frente a la cámara.</summary>
    void PonerDeFrente()
    {
        var cam = Camera.main;
        Vector3 haciaCamara = cam != null ? -cam.transform.forward : Vector3.back;
        haciaCamara.y = 0f;
        if (haciaCamara.sqrMagnitude < 0.0001f) haciaCamara = Vector3.back;
        haciaCamara.Normalize();

        if (sillaProporcionada)
        {
            float pisoAntes = PisoDe(Silla);
            Vector3 e = Silla.localScale;
            Silla.localScale = Vector3.one * ((Mathf.Abs(e.x) + Mathf.Abs(e.z)) * 0.5f);
            // que siga apoyada en el piso después de cambiar su alto
            Silla.position += Vector3.up * (pisoAntes - PisoDe(Silla));
        }

        // la silla mira hacia la cámara; giroDeLaSilla permite voltearla
        Silla.rotation = Quaternion.LookRotation(haciaCamara, Vector3.up) * Quaternion.Euler(0f, giroDeLaSilla, 0f);

        var letrero = transform.Find("Letrero");
        if (letrero == null) return;
        var b = BoundsDe(Silla);

        // de pie, mirando a la cámara, apenas inclinado hacia atrás
        letrero.rotation = Quaternion.LookRotation(-haciaCamara, Vector3.up) * Quaternion.Euler(Mathf.Abs(inclinacionLetrero), 0f, 0f);

        // tamaño fijo: que no tape la silla ni el edificio
        float alto = 0.8f;
        var texto = letrero.GetComponentInChildren<TMPro.TMP_Text>();
        if (texto != null)
        {
            texto.ForceMeshUpdate();
            Vector3 tam = texto.textBounds.size;
            float escalaX = Mathf.Abs(texto.transform.lossyScale.x);
            if (tam.x > 0.01f && escalaX > 0f)
            {
                float factor = anchoDelLetrero / (tam.x * escalaX);
                letrero.localScale *= factor;
                alto = tam.y * Mathf.Abs(texto.transform.lossyScale.y);
            }
        }
        // detrás de la silla y por encima de ella, sin taparla
        float atras = Mathf.Max(b.extents.x, b.extents.z) + 0.35f;
        letrero.position = new Vector3(b.center.x, b.max.y + 0.35f + alto * 0.5f, b.center.z) - haciaCamara * atras;
    }

    static float PisoDe(Transform raiz) => BoundsDe(raiz).min.y;

    /// <summary>Espacio que ocupan las mallas (calculado con la malla, no depende de que ya se hayan dibujado).</summary>
    static Bounds BoundsDe(Transform raiz)
    {
        var b = new Bounds(raiz.position, Vector3.zero);
        bool hay = false;
        foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var esquina = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = mf.transform.TransformPoint(esquina);
                if (!hay) { b = new Bounds(p, Vector3.zero); hay = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    void OnTriggerEnter(Collider other) => Entregar(other);
    void OnTriggerStay(Collider other) => Entregar(other); // por si recoge una pieza estando dentro

    void Entregar(Collider other)
    {
        if (!other.CompareTag("Player") || GameManager.instance == null || GameManager.instance.Cargadas == 0) return;
        GameManager.instance.EntregarPiezas(destino != null ? destino : transform);
    }
}
