using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El Fantasma del Olvido quiere que todos olviden el Carnaval de Negros y Blancos.
/// - En el mapa: se presenta al empezar el recorrido y vuelve a aparecer al visitar ciertos sectores.
/// - En Guardianes_reina: aparece al recoger ciertas piezas.
/// Cada vez hace una pregunta sobre el carnaval: el jugador no avanza hasta responder bien
/// (si se equivoca, el fantasma le dice la respuesta y le hace otra pregunta).
/// </summary>
public class FantasmaDelOlvido : MonoBehaviour
{
    public enum Escena { Mapa, Reina }

    [System.Serializable]
    public class Pregunta
    {
        [TextArea(1, 3)] public string texto;
        public string[] opciones = new string[3];
        [Tooltip("Índice (0, 1 o 2) de la opción correcta.")]
        public int correcta;
    }

    [Header("Dónde está")]
    public Escena escena = Escena.Mapa;
    [Tooltip("Mapa: aparece al tener visitados estos números de sectores. Reina: al recoger estas cantidades de piezas.")]
    public int[] aparecerEn = { 2, 4, 6 };

    [Header("Referencias")]
    [Tooltip("Prefab del fantasma (Ghost).")]
    public GameObject prefabFantasma;
    public Transform jugador;

    [Tooltip("Qué tan alto se ve el fantasma (parte de la altura de la pantalla).")]
    [Range(0.2f, 0.8f)] public float alturaEnPantalla = 0.42f;
    [Tooltip("Dónde se ve el fantasma en la pantalla (0,0 abajo a la izquierda; 1,1 arriba a la derecha).")]
    public Vector2 posicionEnPantalla = new Vector2(0.1f, 0.55f);
    public TMP_FontAsset fuente;

    [Header("Mensajes")]
    [TextArea(2, 5)] public string presentacion = "¡Buuu! Soy el <b>Fantasma del Olvido</b>. ¡No voy a permitir que avances! El carnaval no es importante... quiero que todos lo olviden. Si quieres seguir tu recorrido, tendrás que demostrarme que lo recuerdas.";
    [TextArea(2, 5)] public string antesDePreguntar = "¡Otra vez yo, el Fantasma del Olvido! Voy a detener tu avance... a menos que respondas bien:";
    [TextArea(2, 5)] public string alAcertar = "¡No puede ser! Todavía recuerdas el carnaval. Puedes avanzar... pero volveré.";
    [TextArea(2, 5)] public string alFallar = "¡Ja, ja! Te equivocaste: la respuesta era «{0}». No avanzarás hasta que respondas bien. Escucha otra:";

    [Tooltip("Después de la primera vez, el fantasma usa una de estas frases cortas (van rotando).")]
    [TextArea(2, 4)] public string[] avisosCortos =
    {
        "Soy el <b>Fantasma del Olvido</b> y voy a detener tu recorrido si no contestas bien:",
        "¡Otra vez yo, el <b>Fantasma del Olvido</b>! Si no contestas bien, tu recorrido se detiene aquí:",
        "¡Buuu! El <b>Fantasma del Olvido</b> no se rinde. Contesta bien o no podrás seguir:",
    };

    // Se llama distinto que antes ("preguntas") para que las escenas usen estas preguntas nuevas
    // y no las que tenían guardadas (una decía que el Carnavalito era el 3 de enero).
    [Header("Preguntas sobre el carnaval")]
    public List<Pregunta> preguntasCarnaval = new List<Pregunta>
    {
        new Pregunta { texto = "¿En qué ciudad se celebra el Carnaval de Negros y Blancos?", opciones = new[] { "Cali", "Pasto", "Medellín" }, correcta = 1 },
        new Pregunta { texto = "¿Qué organización declaró el Carnaval de Negros y Blancos Patrimonio Cultural Inmaterial de la Humanidad?", opciones = new[] { "La UNESCO", "La FIFA", "La NASA" }, correcta = 0 },
        new Pregunta { texto = "¿Qué se celebra el 28 de diciembre en la Calle del Colorado?", opciones = new[] { "Arcoíris en el Asfalto", "El Desfile Magno", "La llegada de la Familia Castañeda" }, correcta = 0 },
        new Pregunta { texto = "En Arcoíris en el Asfalto, ¿con qué convierten las calles en lienzos?", opciones = new[] { "Con tizas de colores", "Con talco", "Con barro" }, correcta = 0 },
        new Pregunta { texto = "¿Qué día es el Desfile de Años Viejos?", opciones = new[] { "El 31 de diciembre", "El 15 de agosto", "El 1 de mayo" }, correcta = 0 },
        new Pregunta { texto = "¿Qué día es el Carnavalito, el carnaval de los niños?", opciones = new[] { "El 2 de enero", "El 31 de diciembre", "El 6 de enero" }, correcta = 0 },
        new Pregunta { texto = "¿Qué se celebra el 3 de enero?", opciones = new[] { "El Canto a la Tierra", "El Día de Blancos", "El Desfile de Años Viejos" }, correcta = 0 },
        new Pregunta { texto = "¿Quiénes llegan al carnaval el 4 de enero?", opciones = new[] { "Los Reyes Magos", "La Familia Castañeda", "Los piratas" }, correcta = 1 },
        new Pregunta { texto = "¿Qué se celebra el 5 de enero?", opciones = new[] { "El Día de Blancos", "El Desfile de Años Viejos", "El Día de Negros" }, correcta = 2 },
        new Pregunta { texto = "¿Qué día se celebra el Desfile Magno con las carrozas monumentales?", opciones = new[] { "El 3 de enero", "El 6 de enero", "El 20 de julio" }, correcta = 1 },
        new Pregunta { texto = "El 6 de enero, Día de Blancos, ¿con qué se pinta la gente?", opciones = new[] { "Con talco", "Con barro", "Con pintura verde" }, correcta = 0 },
        new Pregunta { texto = "En nuestro recorrido, ¿dónde termina la Senda del Carnaval?", opciones = new[] { "En el Estadio Libertad", "En el Parque Nariño", "En la Calle del Colorado" }, correcta = 0 },
        new Pregunta { texto = "¿Qué arte de Nariño se conserva en la Casona Taminango?", opciones = new[] { "El barniz de Pasto o mopa-mopa", "La cerámica china", "El vidrio soplado" }, correcta = 0 },
        new Pregunta { texto = "¿Dónde se elige y corona a la Reina del Carnaval?", opciones = new[] { "En la Concha Acústica Agustín Agualongo", "En el Estadio Libertad", "En la Casona Taminango" }, correcta = 0 },
        new Pregunta { texto = "¿Cómo se llamaba antes el Parque Nariño?", opciones = new[] { "Plaza de la Constitución", "Plaza de Bolívar", "Plaza del Sol" }, correcta = 0 },
        new Pregunta { texto = "¿Qué lugar guarda la memoria del carnaval con años viejos, mascarones y carrozas?", opciones = new[] { "El Museo del Carnaval", "El Estadio Libertad", "El INEM" }, correcta = 0 },
        new Pregunta { texto = "¿Quiénes construyen las carrozas del carnaval?", opciones = new[] { "Los artesanos del carnaval", "Robots", "Nadie, se compran hechas" }, correcta = 0 },
        new Pregunta { texto = "¿En qué país está Pasto, la ciudad del Carnaval de Negros y Blancos?", opciones = new[] { "Perú", "Ecuador", "Colombia" }, correcta = 2 },
    };

    GameObject m_Fantasma;
    float m_AltoFantasma = 1f;
    GameObject m_Panel, m_Bloqueo;
    TMP_Text m_Texto;
    readonly List<Button> m_Botones = new List<Button>();
    Button m_BotonOk;
    int m_Respuesta = -1;
    bool m_Ocupado;
    readonly List<int> m_Pendientes = new List<int>();
    readonly HashSet<int> m_UsadasReina = new HashSet<int>();
    ResumenRecorrido m_Resumen;
    PieceCounter m_Contador;
    float m_EscalaAntes = 1f;

    public bool Ocupado => m_Ocupado;

    void Start()
    {
        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform; }
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;
        CrearFantasma();
        CrearInterfaz();

        if (escena == Escena.Mapa)
        {
            m_Resumen = FindAnyObjectByType<ResumenRecorrido>();
            if (m_Resumen != null) m_Resumen.TarjetaCerrada += AlCerrarTarjeta;
            if (!RecorridoMapa.FantasmaPresentado) StartCoroutine(Presentarse());
        }
        else
        {
            m_Contador = PieceCounter.Instance != null ? PieceCounter.Instance : FindAnyObjectByType<PieceCounter>();
            if (m_Contador != null) m_Contador.PiezaRecogida += AlRecogerPieza;
        }
    }

    void OnDestroy()
    {
        if (m_Resumen != null) m_Resumen.TarjetaCerrada -= AlCerrarTarjeta;
        if (m_Contador != null) m_Contador.PiezaRecogida -= AlRecogerPieza;
        if (m_Ocupado) Time.timeScale = 1f;
    }

    // ---------- cuándo aparece ----------
    void AlCerrarTarjeta(MapDestination sector, int visitados)
    {
        if (m_Ocupado) return;
        foreach (int n in aparecerEn)
        {
            if (visitados >= n && !RecorridoMapa.AparicionesFantasma.Contains(n))
            {
                RecorridoMapa.AparicionesFantasma.Add(n);
                StartCoroutine(Desafio(null));
                return;
            }
        }
    }

    void AlRecogerPieza(int recogidas)
    {
        if (m_Ocupado) return;
        foreach (int n in aparecerEn)
        {
            if (recogidas >= n && !m_UsadasReina.Contains(n))
            {
                m_UsadasReina.Add(n);
                StartCoroutine(Desafio(null));
                return;
            }
        }
    }

    // ---------- lo que hace ----------
    IEnumerator Presentarse()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        while (m_Ocupado || BienvenidaMapa.Abierta) yield return null;
        yield return new WaitForSecondsRealtime(0.4f);
        RecorridoMapa.FantasmaPresentado = true;
        Empezar();
        yield return Mostrar(presentacion, null, "¡No me rendiré!");
        Terminar();
    }

    /// <summary>Aparece y pregunta hasta que el jugador responda bien.</summary>
    public IEnumerator Desafio(string mensaje)
    {
        Empezar();
        string intro = string.IsNullOrEmpty(mensaje) ? Saludo() : mensaje;
        while (true)
        {
            var p = SiguientePregunta();
            yield return Mostrar(intro + "\n\n<b>" + p.texto + "</b>", p.opciones, null);
            if (m_Respuesta == p.correcta) break;
            string buena = p.correcta >= 0 && p.correcta < p.opciones.Length ? p.opciones[p.correcta] : "";
            intro = string.Format(alFallar, buena);
        }
        yield return Mostrar(alAcertar, null, "¡Seguir!");
        Terminar();
    }

    /// <summary>
    /// La primera vez que aparece en el juego se presenta completo; después solo dice una frase corta.
    /// </summary>
    string Saludo()
    {
        if (!RecorridoMapa.FantasmaPresentado)
        {
            RecorridoMapa.FantasmaPresentado = true;
            return presentacion + "\n\nResponde bien para seguir:";
        }
        if (avisosCortos == null || avisosCortos.Length == 0) return antesDePreguntar;
        string frase = avisosCortos[s_SiguienteAviso % avisosCortos.Length];
        s_SiguienteAviso++;
        return frase;
    }

    static int s_SiguienteAviso;

    Pregunta SiguientePregunta()
    {
        if (m_Pendientes.Count == 0) for (int i = 0; i < preguntasCarnaval.Count; i++) m_Pendientes.Add(i);
        int idx = m_Pendientes[Random.Range(0, m_Pendientes.Count)];
        m_Pendientes.Remove(idx);
        return preguntasCarnaval[idx];
    }

    void Empezar()
    {
        m_Ocupado = true;
        m_EscalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        MostrarFantasma();
        m_Bloqueo.SetActive(true);
    }

    void Terminar()
    {
        m_Panel.SetActive(false);
        m_Bloqueo.SetActive(false);
        if (m_Fantasma != null) m_Fantasma.SetActive(false);
        Time.timeScale = m_EscalaAntes;
        m_Ocupado = false;
    }

    IEnumerator Mostrar(string texto, string[] opciones, string textoOk)
    {
        m_Respuesta = -1;
        m_Texto.text = texto;
        for (int i = 0; i < m_Botones.Count; i++)
        {
            bool hay = opciones != null && i < opciones.Length;
            m_Botones[i].gameObject.SetActive(hay);
            if (hay) m_Botones[i].GetComponentInChildren<TMP_Text>().text = opciones[i];
        }
        m_BotonOk.gameObject.SetActive(textoOk != null);
        if (textoOk != null) m_BotonOk.GetComponentInChildren<TMP_Text>().text = textoOk;
        m_Panel.SetActive(true);
        while (m_Respuesta < 0) yield return null;
    }

    // ---------- el fantasma en 3D ----------
    void CrearFantasma()
    {
        if (prefabFantasma == null) return;
        m_Fantasma = Instantiate(prefabFantasma);
        m_Fantasma.name = "Fantasma del Olvido";
        foreach (var c in m_Fantasma.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var rb in m_Fantasma.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var an in m_Fantasma.GetComponentsInChildren<Animator>()) an.updateMode = AnimatorUpdateMode.UnscaledTime;
        foreach (var smr in m_Fantasma.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;

        
        m_AltoFantasma = Mathf.Max(0.1f, AltoDe(m_Fantasma.transform));

        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(m_Fantasma.transform, false);
        luz.transform.position = m_Fantasma.transform.position + Vector3.up * m_AltoFantasma * 0.6f;
        luz.type = LightType.Point; luz.color = new Color(0.65f, 0.55f, 1f); luz.range = m_AltoFantasma * 2.5f; luz.intensity = 2.5f;
        m_Fantasma.SetActive(false);
    }

    static float AltoDe(Transform t)
    {
        if (t == null) return 0f;
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return 0f;
        var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    void MostrarFantasma()
    {
        if (jugador == null || !jugador.gameObject.activeInHierarchy)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
        if (m_Fantasma == null || jugador == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        m_Fantasma.SetActive(true);
        StartCoroutine(Flotar(cam));
    }

    /// <summary>El fantasma se pone frente a la cámara, a la izquierda del panel, así siempre se ve (también en el mapa, que es muy grande).</summary>
    IEnumerator Flotar(Camera cam)
    {
        var t = m_Fantasma.transform; float inicio = Time.unscaledTime;
        float d = jugador != null ? Vector3.Distance(cam.transform.position, jugador.position) * 0.35f : 10f;
        d = Mathf.Max(d, cam.nearClipPlane * 5f);
        float alto = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * alturaEnPantalla;
        t.localScale *= alto / m_AltoFantasma;
        m_AltoFantasma = alto;
        var luz = m_Fantasma.GetComponentInChildren<Light>(); if (luz != null) luz.range = alto * 2.5f;
        while (m_Fantasma.activeSelf)
        {
            float e = Time.unscaledTime - inicio;
            float subida = 1f - Mathf.Pow(1f - Mathf.Clamp01(e / 0.7f), 3f);
            var centro = cam.ViewportToWorldPoint(new Vector3(posicionEnPantalla.x, posicionEnPantalla.y, d));
            var up = cam.transform.up;
            t.rotation = Quaternion.LookRotation(-cam.transform.forward, up);
            t.position = centro - up * alto * 0.5f - up * alto * (1f - subida) + up * Mathf.Sin(e * 2.5f) * alto * 0.04f;
            yield return null;
        }
    }

    // ---------- interfaz ----------
    void CrearInterfaz()
    {
        var cgo = new GameObject("UI Fantasma del Olvido", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        m_Bloqueo = new GameObject("Bloqueo", typeof(RectTransform), typeof(Image)); m_Bloqueo.transform.SetParent(cgo.transform, false);
        var br = (RectTransform)m_Bloqueo.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        m_Bloqueo.GetComponent<Image>().color = new Color(0.05f, 0f, 0.15f, 0.25f);
        m_Bloqueo.SetActive(false);

        m_Panel = new GameObject("PanelFantasma", typeof(RectTransform), typeof(Image)); m_Panel.transform.SetParent(cgo.transform, false);
        var pr = (RectTransform)m_Panel.transform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f); pr.anchoredPosition = new Vector2(0, 24); pr.sizeDelta = new Vector2(820, 250);
        m_Panel.GetComponent<Image>().color = new Color(0.13f, 0.08f, 0.26f, 0.96f);
        var o = m_Panel.AddComponent<Outline>(); o.effectColor = new Color(0.75f, 0.65f, 1f); o.effectDistance = new Vector2(3, -3);

        var titulo = Texto("Titulo", m_Panel.transform, 24, TextAlignmentOptions.Left);
        titulo.text = "FANTASMA DEL OLVIDO"; titulo.fontStyle = FontStyles.Bold; titulo.color = new Color(0.8f, 0.72f, 1f);
        var tr = titulo.rectTransform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1); tr.anchoredPosition = new Vector2(0, -12); tr.sizeDelta = new Vector2(-48, 32);

        m_Texto = Texto("Texto", m_Panel.transform, 20, TextAlignmentOptions.TopLeft);
        var xr = m_Texto.rectTransform; xr.anchorMin = Vector2.zero; xr.anchorMax = Vector2.one; xr.offsetMin = new Vector2(24, 72); xr.offsetMax = new Vector2(-24, -48);

        for (int i = 0; i < 3; i++)
        {
            int indice = i;
            var b = Boton("Opcion" + (i + 1), m_Panel.transform, new Color(0.35f, 0.25f, 0.6f));
            var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(252, 52); r.anchoredPosition = new Vector2((i - 1) * 264, 14);
            b.onClick.AddListener(() => m_Respuesta = indice);
            m_Botones.Add(b);
        }
        m_BotonOk = Boton("Continuar", m_Panel.transform, new Color(0.25f, 0.55f, 0.3f));
        var or = (RectTransform)m_BotonOk.transform; or.anchorMin = or.anchorMax = or.pivot = new Vector2(0.5f, 0f); or.sizeDelta = new Vector2(260, 52); or.anchoredPosition = new Vector2(0, 14);
        m_BotonOk.onClick.AddListener(() => m_Respuesta = 99);
        m_Panel.SetActive(false);
        EstiloGuardianes(cgo);
    }

    /// <summary>Identidad visual de Guardianes; las respuestas van sin mayúsculas para que quepan.</summary>
    void EstiloGuardianes(GameObject raiz)
    {
        TemaGuardianes.AplicarA(raiz);
        foreach (var b in m_Botones)
        {
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t == null) continue;
            t.fontStyle &= ~FontStyles.UpperCase; t.characterSpacing = 0f;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
        }
        var titulo = m_Panel.transform.Find("Titulo")?.GetComponent<TMP_Text>();
        if (titulo != null) { TemaGuardianes.Texto(titulo, TemaGuardianes.Letra.Encabezado); titulo.color = TemaGuardianes.LavandaClaro; titulo.characterSpacing = 8f; }
    }

    TMP_Text Texto(string nombre, Transform padre, float tam, TextAlignmentOptions alin)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.transform.SetParent(padre, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (fuente != null) t.font = fuente;
        t.fontSize = tam; t.alignment = alin; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    Button Boton(string nombre, Transform padre, Color color)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(padre, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img;
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = Texto("Texto", g.transform, 18, TextAlignmentOptions.Center);
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(8, 4); r.offsetMax = new Vector2(-8, -4);
        return b;
    }
}
