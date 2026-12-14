using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Arma el Año Viejo poco a poco en el punto de entrega. Tiene dos modos:
///
/// - Apilar en la silla: cada pieza que entrega el jugador (ropa, costal, careta) se queda puesta
///   sobre la silla vacía. Al entregar todas, aparece el Año Viejo completo con un rebote y la silla
///   y las piezas apiladas se esconden.
/// - Llenar partes: la ropa empieza vacía y aplastada y se infla de aserrín con cada entrega.
///
/// El menú "Año Viejo > Conectar modelos 3D" lo deja configurado en la escena. Si no está en la
/// escena, se agrega solo en modo "Llenar partes" con el Año Viejo completo del GameManager.
/// </summary>
public class AnoViejoArmable : MonoBehaviour
{
    public enum Modo { LlenarPartes, ApilarEnSilla }

    [Tooltip("Apilar en la silla: las piezas entregadas se quedan sobre la silla. Llenar partes: la ropa se infla con cada entrega.")]
    public Modo modo = Modo.LlenarPartes;

    [Header("Apilar en la silla")]
    [Tooltip("Dónde se ponen las piezas entregadas (sobre el asiento de la silla).")]
    public Transform puntoApilar;
    [Tooltip("Altura entre una pieza apilada y la siguiente.")]
    public float separacionApilado = 0.3f;
    [Tooltip("Tamaño de la pieza apilada comparado con su tamaño en el suelo.")]
    [Range(0.2f, 1.5f)] public float escalaApilado = 0.7f;
    [Tooltip("Segundos que tarda el Año Viejo completo en aparecer con su rebote.")]
    [Min(0.05f)] public float duracionAparicion = 0.8f;

    [Header("Llenar partes (de abajo hacia arriba)")]
    [Tooltip("Prendas que se van llenando de aserrín. Si está vacío, se usa el Año Viejo completo del GameManager.")]
    public Transform[] partes;
    [Tooltip("Qué tan aplastada se ve la ropa vacía (1 = tamaño normal).")]
    [Range(0.02f, 1f)] public float altoVacia = 0.12f;
    [Tooltip("Qué tan extendida se ve la ropa vacía sobre el suelo (1 = tamaño normal).")]
    [Range(1f, 1.6f)] public float anchoVacia = 1.2f;
    [Tooltip("La primera prenda se ve vacía desde el inicio, para que el jugador sepa dónde se arma el Año Viejo.")]
    public bool mostrarPrimeraVacia = true;
    [Tooltip("Si usas tus propias prendas, esconde el Año Viejo completo del GameManager para que no se vean los dos.")]
    public bool ocultarModeloCompletoAlGanar = true;

    [Header("Animación")]
    [Min(0.05f)] public float duracionRelleno = 0.7f;
    [Tooltip("Cuánto se pasa al crecer antes de asentarse.")]
    [Range(0f, 0.5f)] public float rebote = 0.18f;
    [Tooltip("Grados que se bambolea al aparecer o llenarse.")]
    [Range(0f, 25f)] public float bamboleo = 8f;

    [Header("Efectos (opcionales)")]
    [Tooltip("Partículas de aserrín que salen al poner o llenar una pieza (prefab u objeto de la escena).")]
    public ParticleSystem efectoAserrin;
    public AudioClip sonidoRelleno;
    [Tooltip("Si está vacío, usa el AudioSource del GameManager.")]
    public AudioSource audioSource;

    class Parte
    {
        public Transform t;
        public Vector3 escala;
        public Quaternion rotacion;
        public float baseY;     // altura del suelo de la prenda terminada: la prenda se infla desde ahí
        public int ejeArriba;   // eje local (0 x, 1 y, 2 z) que apunta hacia arriba en el mundo
        public float llenado;
        public Coroutine animacion;
    }

    class PiezaSeguida
    {
        public GameObject pieza;
        public Transform visual;
        public Vector3 escalaMundo;
        public bool vista;
        public bool entregada;
    }

    static readonly int EmisionId = Shader.PropertyToID("_EmissionColor");

    GameManager m_GM;
    bool m_Listo;
    int m_Entregadas;

    // Llenar partes
    Parte[] m_Partes;
    bool m_UsaModeloCompleto;

    // Apilar en la silla
    readonly List<PiezaSeguida> m_Seguidas = new List<PiezaSeguida>();
    readonly List<GameObject> m_Apiladas = new List<GameObject>();
    Vector3 m_EscalaModeloCompleto = Vector3.one;
    bool m_Completado;

    // ---------- Se agrega solo en la escena del Año Viejo ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<AnoViejoArmable>(FindObjectsInactive.Include) != null) return;
        var gm = FindAnyObjectByType<GameManager>();
        if (gm == null || gm.fullAnoViejoModel == null) return;
        new GameObject("AnoViejoArmable").AddComponent<AnoViejoArmable>();
    }

    // ---------- Preparación ----------

    void Start() => StartCoroutine(Preparar());

    IEnumerator Preparar()
    {
        yield return null; // espera a que el GameManager termine su Start (ahí esconde el Año Viejo completo)

        m_GM = GameManager.instance != null ? GameManager.instance : FindAnyObjectByType<GameManager>();
        if (m_GM == null) { enabled = false; yield break; }
        if (audioSource == null) audioSource = m_GM.audioSource;

        if (modo == Modo.ApilarEnSilla) PrepararApilado();
        else if (!PrepararPartes()) { enabled = false; yield break; }

        m_Entregadas = m_GM.Entregadas;
        m_Listo = true;
    }

    void PrepararApilado()
    {
        if (puntoApilar == null) puntoApilar = transform;
        AcomodarEnLaSilla();
        if (m_GM.fullAnoViejoModel != null) m_EscalaModeloCompleto = m_GM.fullAnoViejoModel.transform.localScale;

        foreach (var cp in FindObjectsByType<CollectiblePiece>(FindObjectsInactive.Include))
        {
            var visual = cp.transform.Find("Modelo 3D");
            if (visual == null) visual = cp.transform;
            m_Seguidas.Add(new PiezaSeguida
            {
                pieza = cp.gameObject,
                visual = visual,
                escalaMundo = visual.lossyScale, // tamaño en el suelo, antes de que el jugador la cargue
                vista = cp.gameObject.activeInHierarchy,
            });
        }
    }

    bool PrepararPartes()
    {
        if (partes == null || partes.Length == 0)
        {
            if (m_GM.fullAnoViejoModel == null) return false;
            partes = new[] { m_GM.fullAnoViejoModel.transform };
            m_UsaModeloCompleto = true;
        }

        m_Partes = new Parte[partes.Length];
        for (int i = 0; i < partes.Length; i++)
        {
            var t = partes[i];
            if (t == null) continue;
            t.gameObject.SetActive(true); // activa para medir su tamaño real
            m_Partes[i] = new Parte
            {
                t = t,
                escala = t.localScale,
                rotacion = t.localRotation,
                baseY = Base(t),
                ejeArriba = EjeArriba(t),
            };
            Aplicar(m_Partes[i], 0f, 0f);
            t.gameObject.SetActive(i == 0 && mostrarPrimeraVacia);
        }
        Recalcular();
        return true;
    }

    // ---------- Cada entrega ----------

    void Update()
    {
        if (!m_Listo || m_GM == null) return;

        if (modo == Modo.ApilarEnSilla)
        {
            RevisarEntregas();
            if (m_GM.Ganado && !m_Completado) StartCoroutine(Completar());
            return;
        }

        if (m_GM.Entregadas != m_Entregadas)
        {
            m_Entregadas = m_GM.Entregadas;
            Recalcular();
        }

        if (m_GM.Ganado && !m_UsaModeloCompleto && ocultarModeloCompletoAlGanar &&
            m_GM.fullAnoViejoModel != null && m_GM.fullAnoViejoModel.activeSelf)
            m_GM.fullAnoViejoModel.SetActive(false);
    }

    // ---------- Apilar en la silla ----------

    /// <summary>Una pieza que estuvo en el juego y desaparece es una pieza entregada: se pone en la silla.</summary>
    void RevisarEntregas()
    {
        foreach (var s in m_Seguidas)
        {
            if (s.entregada || s.pieza == null) continue;
            if (s.pieza.activeInHierarchy) { s.vista = true; continue; }
            if (!s.vista) continue; // todavía no la han ganado (está escondida)
            s.entregada = true;
            Apilar(s);
        }
    }

    void Apilar(PiezaSeguida s)
    {
        if (s.visual == null) return;
        var copia = Instantiate(s.visual.gameObject);
        copia.name = "Apilada - " + s.pieza.name;
        copia.SetActive(true);

        // solo se queda lo que se ve: nada de recoger, flotar ni chocar
        foreach (var c in copia.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var b in copia.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
        foreach (var r in copia.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
            foreach (var m in r.materials) // quita el brillo dorado de "pieza para recoger"
            {
                if (!m.HasProperty(EmisionId)) continue;
                m.SetColor(EmisionId, Color.black);
                m.DisableKeyword("_EMISSION");
            }
        }

        Vector3 escala = s.escalaMundo * escalaApilado;
        Vector3 donde = puntoApilar.position + Vector3.up * (m_Apiladas.Count * separacionApilado);
        copia.transform.SetPositionAndRotation(donde, Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * puntoApilar.rotation);
        m_Apiladas.Add(copia);

        Efectos(donde);
        StartCoroutine(Crecer(copia.transform, escala, duracionRelleno));
    }

    /// <summary>
    /// Si la silla se movió o cambió de tamaño, las piezas se apilan en ella y el Año Viejo completo
    /// aparece justo ahí, mirando hacia el mismo lado y con el mismo tamaño de la silla.
    /// </summary>
    void AcomodarEnLaSilla()
    {
        var punto = FindAnyObjectByType<PuntoEntrega>();
        Transform silla = punto != null ? punto.Silla : null;
        if (silla == null) return;
        if (!BoundsMallas(silla, out var bs)) return;

        // asiento: un poco por encima de la mitad de la silla
        puntoApilar.position = new Vector3(bs.center.x, bs.min.y + bs.size.y * 0.5f + bs.size.y * 0.3f, bs.center.z);
        puntoApilar.rotation = silla.rotation;

        var completo = m_GM.fullAnoViejoModel;
        if (completo == null) return;
        var t = completo.transform;
        var modelo = t.Find("Modelo 3D");
        // mismo giro que la silla (el modelo completo trae su propia silla)
        if (modelo != null) t.rotation = silla.rotation * Quaternion.Inverse(modelo.localRotation);
        // mismo tamaño: el Año Viejo sentado mide 1,45 veces lo que mide la silla sola
        if (BoundsMallas(t, out var bc) && bc.size.y > 0.001f)
            t.localScale *= bs.size.y * (AltoAnoViejoSobreSilla) / bc.size.y;
        // mismo lugar: centrado en la silla y apoyado en el mismo piso
        if (BoundsMallas(t, out bc))
            t.position += new Vector3(bs.center.x - bc.center.x, bs.min.y - bc.min.y, bs.center.z - bc.center.z);
    }

    const float AltoAnoViejoSobreSilla = 1.45f / 0.95f;

    /// <summary>Espacio que ocupan las mallas de un objeto (funciona aunque esté desactivado).</summary>
    static bool BoundsMallas(Transform raiz, out Bounds b)
    {
        b = default;
        bool hay = false;
        foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || !r.enabled) continue;
            var lb = mf.sharedMesh.bounds;
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (!hay) { b = new Bounds(p, Vector3.zero); hay = true; } else b.Encapsulate(p);
            }
        }
        return hay;
    }

    IEnumerator Completar()
    {
        m_Completado = true;
        foreach (var a in m_Apiladas) if (a != null) a.SetActive(false);

        var completo = m_GM.fullAnoViejoModel;
        if (completo == null) yield break;
        completo.SetActive(true);
        Efectos(completo.transform.position + Vector3.up * 0.5f);
        yield return Crecer(completo.transform, m_EscalaModeloCompleto, duracionAparicion);
    }

    /// <summary>Hace aparecer un objeto desde muy pequeño, pasándose un poco y asentándose.</summary>
    IEnumerator Crecer(Transform t, Vector3 escalaFinal, float duracion)
    {
        if (t == null) yield break;
        Quaternion rot = t.rotation;
        for (float k = 0f; k < 1f; k += Time.deltaTime / duracion)
        {
            if (t == null) yield break;
            float suave = 1f - Mathf.Pow(1f - k, 3f);
            float valor = suave + Mathf.Sin(k * Mathf.PI) * rebote;
            t.localScale = escalaFinal * Mathf.Max(0.01f, valor);
            t.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * bamboleo * (1f - k));
            yield return null;
        }
        if (t == null) yield break;
        t.localScale = escalaFinal;
        t.rotation = rot;
    }

    // ---------- Llenar partes ----------

    /// <summary>Reparte las piezas entregadas entre las prendas: se llenan una tras otra.</summary>
    void Recalcular()
    {
        int total = Mathf.Max(1, m_GM.Total);
        float lleno = (float)m_Entregadas / total * m_Partes.Length;
        for (int i = 0; i < m_Partes.Length; i++)
        {
            var p = m_Partes[i];
            if (p == null) continue;
            float objetivo = Mathf.Clamp01(lleno - i);
            if (objetivo > p.llenado + 0.001f)
            {
                if (p.animacion != null) StopCoroutine(p.animacion);
                p.animacion = StartCoroutine(Llenar(p, objetivo));
            }
        }
    }

    IEnumerator Llenar(Parte p, float objetivo)
    {
        p.t.gameObject.SetActive(true);
        float desde = p.llenado;
        p.llenado = objetivo;
        Efectos(new Vector3(p.t.position.x, Base(p.t) + 0.3f, p.t.position.z));

        for (float t = 0f; t < 1f; t += Time.deltaTime / duracionRelleno)
        {
            // se infla rápido, se pasa un poco y se asienta
            float suave = 1f - Mathf.Pow(1f - t, 3f);
            float valor = desde + (objetivo - desde) * suave + Mathf.Sin(t * Mathf.PI) * rebote * (objetivo - desde);
            float giro = Mathf.Sin(t * Mathf.PI * 4f) * bamboleo * (1f - t);
            Aplicar(p, valor, giro);
            yield return null;
        }
        Aplicar(p, objetivo, 0f);
        p.animacion = null;
    }

    /// <summary>Deja la prenda con cierto llenado (0 vacía y aplastada, 1 llena), apoyada en el suelo.</summary>
    void Aplicar(Parte p, float llenado, float giro)
    {
        float alto = Mathf.LerpUnclamped(altoVacia, 1f, llenado);
        float ancho = Mathf.LerpUnclamped(anchoVacia, 1f, llenado);
        var factor = new Vector3(ancho, ancho, ancho);
        factor[p.ejeArriba] = alto;

        p.t.localRotation = p.rotacion * Quaternion.Euler(0f, 0f, giro);
        p.t.localScale = Vector3.Scale(p.escala, factor);

        // que no flote ni se hunda: su parte de abajo queda donde estaba la de la prenda terminada
        p.t.position += Vector3.up * (p.baseY - Base(p.t));
    }

    // ---------- Ayudas ----------

    static float Base(Transform t)
    {
        bool hay = false;
        Bounds b = default;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!hay) { b = r.bounds; hay = true; }
            else b.Encapsulate(r.bounds);
        }
        return hay ? b.min.y : t.position.y;
    }

    static int EjeArriba(Transform t)
    {
        float x = Mathf.Abs(Vector3.Dot(t.right, Vector3.up));
        float y = Mathf.Abs(Vector3.Dot(t.up, Vector3.up));
        float z = Mathf.Abs(Vector3.Dot(t.forward, Vector3.up));
        return y >= x && y >= z ? 1 : (x >= z ? 0 : 2);
    }

    void Efectos(Vector3 donde)
    {
        if (audioSource != null && sonidoRelleno != null) audioSource.PlayOneShot(sonidoRelleno);
        if (efectoAserrin == null) return;

        if (efectoAserrin.gameObject.scene.IsValid())
        {
            efectoAserrin.transform.position = donde; // objeto de la escena: se mueve y se reproduce
            efectoAserrin.Play(true);
        }
        else
        {
            var fx = Instantiate(efectoAserrin, donde, Quaternion.identity); // prefab
            fx.Play(true);
            Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax + 0.5f);
        }
    }
}
