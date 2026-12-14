using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fantasma del Año Viejo: al empezar avisa que hay un tiempo límite. Si el tiempo se acaba antes de
/// armar el Año Viejo, aparece junto al jugador y hace una pregunta: si acierta, gana más tiempo y sigue;
/// si falla, el juego empieza de nuevo.
/// </summary>
public class FantasmaPreguntas : MonoBehaviour
{
    [System.Serializable]
    public class Pregunta
    {
        [TextArea(1, 3)] public string texto;
        public string[] opciones = new string[3];
        [Tooltip("Índice (0, 1 o 2) de la opción correcta.")]
        public int correcta;
    }

    [Header("Tiempo")]
    [Tooltip("Segundos que tiene el jugador antes de que salga el fantasma.")]
    public float tiempoLimite = 150f;
    [Tooltip("Segundos que gana si responde bien.")]
    public float tiempoExtra = 60f;

    [Header("Fantasma")]
    [Tooltip("Modelo del fantasma que está en la escena (empieza escondido).")]
    public GameObject fantasma;
    public Transform jugador;
    [Tooltip("Panel de instrucciones: el aviso del fantasma espera a que el jugador lo cierre.")]
    public GameObject panelInstrucciones;
    public TMP_FontAsset fuente;

    [Header("Mensajes")]
    [TextArea(2, 4)] public string mensajeAviso = "¡Buuu! Soy el fantasma del Año Viejo. Si no armas el Año Viejo antes de que se acabe el tiempo, volveré con una pregunta. Si aciertas, sigues jugando. Si fallas... ¡empiezas de nuevo!";
    [TextArea(2, 4)] public string mensajeTiempo = "¡Se acabó el tiempo! Responde bien mi pregunta para seguir jugando:";
    [TextArea(2, 4)] public string mensajeCorrecto = "¡Correcto! Te doy {0} segundos más. ¡Apúrate!";
    [TextArea(2, 4)] public string mensajeIncorrecto = "¡Incorrecto! La respuesta era: {0}. Vas a empezar de nuevo...";

    [Header("Preguntas")]
    public List<Pregunta> preguntas = new List<Pregunta>
    {
        new Pregunta { texto = "¿Qué día se quema el Año Viejo?", opciones = new[] { "El 24 de diciembre", "El 31 de diciembre", "El 6 de enero" }, correcta = 1 },
        new Pregunta { texto = "¿A qué hora se quema el Año Viejo?", opciones = new[] { "A la medianoche", "Al mediodía", "Al amanecer" }, correcta = 0 },
        new Pregunta { texto = "¿Con qué se rellena el Año Viejo?", opciones = new[] { "Con agua", "Con piedras", "Con aserrín y papel" }, correcta = 2 },
        new Pregunta { texto = "¿Qué ropa se le pone al Año Viejo?", opciones = new[] { "Ropa vieja y usada", "Ropa nueva de tienda", "Ninguna" }, correcta = 0 },
        new Pregunta { texto = "¿Qué significa quemar el Año Viejo?", opciones = new[] { "Celebrar un cumpleaños", "Despedir lo malo del año que termina", "Empezar la Navidad" }, correcta = 1 },
    };

    float m_Restante;
    bool m_Contando;
    bool m_EnDialogo;
    readonly List<int> m_Pendientes = new List<int>();

    // interfaz creada en tiempo de ejecución
    TMP_Text m_TextoReloj;
    GameObject m_Panel;
    TMP_Text m_TextoPanel;
    readonly List<Button> m_Botones = new List<Button>();
    Button m_BotonOk;
    int m_Respuesta = -1;

    void Start()
    {
        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform; }
        if (fantasma != null) fantasma.SetActive(false);
        CrearInterfaz();
        m_Restante = tiempoLimite;
        ActualizarReloj();
        StartCoroutine(Aviso());
    }

    void OnDestroy() => Time.timeScale = 1f;

    void Update()
    {
        if (GameManager.instance != null && GameManager.instance.Ganado) { m_Contando = false; if (m_TextoReloj != null) m_TextoReloj.gameObject.SetActive(false); return; }
        if (!m_Contando || m_EnDialogo) return;
        m_Restante -= Time.deltaTime;
        ActualizarReloj();
        if (m_Restante <= 0f) StartCoroutine(Preguntar());
    }

    void ActualizarReloj()
    {
        if (m_TextoReloj == null) return;
        int s = Mathf.Max(0, Mathf.CeilToInt(m_Restante));
        m_TextoReloj.text = $"El fantasma llega en {s / 60}:{s % 60:00}";
        m_TextoReloj.color = s <= 20 ? TemaGuardianes.Fucsia : TemaGuardianes.LavandaClaro;
    }

    IEnumerator Aviso()
    {
        // espera a que el jugador cierre las instrucciones
        while (panelInstrucciones != null && panelInstrucciones.activeInHierarchy) yield return null;
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Dialogo(mensajeAviso, null, "¡Entendido!");
        m_Contando = true;
    }

    IEnumerator Preguntar()
    {
        m_EnDialogo = true;
        if (m_Pendientes.Count == 0) for (int i = 0; i < preguntas.Count; i++) m_Pendientes.Add(i);
        int idx = m_Pendientes[Random.Range(0, m_Pendientes.Count)];
        m_Pendientes.Remove(idx);
        var p = preguntas[idx];

        yield return Dialogo(mensajeTiempo + "\n\n<b>" + p.texto + "</b>", p.opciones, null);
        if (m_Respuesta == p.correcta)
        {
            m_Restante = tiempoExtra;
            ActualizarReloj();
            yield return Dialogo(string.Format(mensajeCorrecto, Mathf.RoundToInt(tiempoExtra)), null, "¡Seguir!");
            m_EnDialogo = false;
        }
        else
        {
            string buena = p.correcta >= 0 && p.correcta < p.opciones.Length ? p.opciones[p.correcta] : "";
            MostrarPanel(string.Format(mensajeIncorrecto, buena), null, null);
            yield return new WaitForSecondsRealtime(3.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    /// <summary>Pausa el juego, hace aparecer al fantasma y espera una respuesta o el botón de continuar.</summary>
    IEnumerator Dialogo(string texto, string[] opciones, string textoOk)
    {
        Time.timeScale = 0f;
        AparecerFantasma(true);
        m_Respuesta = -1;
        MostrarPanel(texto, opciones, textoOk);
        while (m_Respuesta < 0) yield return null;
        if (m_Respuesta != 99) { /* respuesta de una pregunta: se devuelve tal cual */ }
        if (textoOk != null)
        {
            m_Panel.SetActive(false);
            AparecerFantasma(false);
            Time.timeScale = 1f;
        }
    }

    void MostrarPanel(string texto, string[] opciones, string textoOk)
    {
        m_Panel.SetActive(true);
        m_Panel.transform.SetAsLastSibling();
        m_TextoPanel.text = texto;
        for (int i = 0; i < m_Botones.Count; i++)
        {
            bool hay = opciones != null && i < opciones.Length;
            m_Botones[i].gameObject.SetActive(hay);
            if (hay) m_Botones[i].GetComponentInChildren<TMP_Text>().text = opciones[i];
        }
        m_BotonOk.gameObject.SetActive(textoOk != null);
        if (textoOk != null) m_BotonOk.GetComponentInChildren<TMP_Text>().text = textoOk;
    }

    void AparecerFantasma(bool mostrar)
    {
        if (fantasma == null) return;
        if (!mostrar) { fantasma.SetActive(false); return; }
        if (jugador != null)
        {
            var cam = Camera.main != null ? Camera.main.transform : null;
            Vector3 haciaCam = cam != null ? Vector3.ProjectOnPlane(cam.position - jugador.position, Vector3.up).normalized : Vector3.back;
            Vector3 lado = Vector3.Cross(Vector3.up, haciaCam);
            Vector3 pos = jugador.position - haciaCam * 1.2f + lado * 2.2f; // a un lado y un poco detrás, para que se vea encima del panel
            pos.y = jugador.position.y - 0.9f;
            fantasma.transform.position = pos;
            if (cam != null) fantasma.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.position - pos, Vector3.up));
        }
        fantasma.SetActive(true);
        StartCoroutine(Flotar());
    }

    IEnumerator Flotar()
    {
        var t = fantasma.transform; float baseY = t.position.y; float inicio = Time.unscaledTime;
        while (fantasma.activeSelf)
        {
            float e = Time.unscaledTime - inicio;
            float subida = Mathf.Clamp01(e / 0.6f); // sube desde el suelo
            t.position = new Vector3(t.position.x, baseY + subida * 0.9f + Mathf.Sin(e * 2.5f) * 0.12f, t.position.z);
            yield return null;
        }
    }

    // ---------- interfaz ----------
    void CrearInterfaz()
    {
        var canvas = GameManager.instance != null && GameManager.instance.scoreText != null ? GameManager.instance.scoreText.canvas.transform : FindAnyObjectByType<Canvas>().transform;
        if (fuente == null && GameManager.instance != null && GameManager.instance.scoreText != null) fuente = GameManager.instance.scoreText.font;

        m_TextoReloj = Texto("RelojFantasma", canvas, 26, TextAlignmentOptions.Center);
        var rr = (RectTransform)m_TextoReloj.transform; rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0.5f, 1f); rr.anchoredPosition = new Vector2(0, -22); rr.sizeDelta = new Vector2(420, 40);
        m_TextoReloj.fontStyle = FontStyles.Bold;

        m_Panel = new GameObject("PanelFantasma", typeof(RectTransform), typeof(Image)); m_Panel.layer = 5;
        m_Panel.transform.SetParent(canvas, false);
        var pr = (RectTransform)m_Panel.transform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f); pr.anchoredPosition = new Vector2(0, 30); pr.sizeDelta = new Vector2(760, 235);
        m_Panel.GetComponent<Image>().color = new Color(0.16f, 0.1f, 0.3f, 0.95f);
        var borde = m_Panel.AddComponent<Outline>(); borde.effectColor = new Color(0.75f, 0.65f, 1f); borde.effectDistance = new Vector2(3, -3);

        var titulo = Texto("Titulo", m_Panel.transform, 24, TextAlignmentOptions.Left); titulo.text = "FANTASMA DEL AÑO VIEJO"; titulo.fontStyle = FontStyles.Bold; titulo.color = new Color(0.8f, 0.72f, 1f);
        var tr = (RectTransform)titulo.transform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1); tr.anchoredPosition = new Vector2(0, -12); tr.sizeDelta = new Vector2(-48, 32);

        m_TextoPanel = Texto("Texto", m_Panel.transform, 21, TextAlignmentOptions.TopLeft);
        var xr = (RectTransform)m_TextoPanel.transform; xr.anchorMin = new Vector2(0, 0); xr.anchorMax = new Vector2(1, 1); xr.offsetMin = new Vector2(24, 70); xr.offsetMax = new Vector2(-24, -48);

        for (int i = 0; i < 3; i++)
        {
            int indice = i;
            var b = Boton("Opcion" + (i + 1), m_Panel.transform, new Color(0.35f, 0.25f, 0.6f));
            var br = (RectTransform)b.transform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0f);
            br.sizeDelta = new Vector2(232, 50); br.anchoredPosition = new Vector2((i - 1) * 244, 14);
            b.onClick.AddListener(() => m_Respuesta = indice);
            m_Botones.Add(b);
        }
        m_BotonOk = Boton("Continuar", m_Panel.transform, new Color(0.25f, 0.55f, 0.3f));
        var or = (RectTransform)m_BotonOk.transform; or.anchorMin = or.anchorMax = or.pivot = new Vector2(0.5f, 0f); or.sizeDelta = new Vector2(240, 50); or.anchoredPosition = new Vector2(0, 14);
        m_BotonOk.onClick.AddListener(() => m_Respuesta = 99);
        m_Panel.SetActive(false);
        EstiloGuardianes();
    }

    /// <summary>Identidad visual de Guardianes; las respuestas van sin mayúsculas para que quepan.</summary>
    void EstiloGuardianes()
    {
        TemaGuardianes.AplicarA(m_Panel);
        foreach (var b in m_Botones)
        {
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t == null) continue;
            t.fontStyle &= ~FontStyles.UpperCase; t.characterSpacing = 0f;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
        }
        var titulo = m_Panel.transform.Find("Titulo")?.GetComponent<TMP_Text>();
        if (titulo != null) { TemaGuardianes.Texto(titulo, TemaGuardianes.Letra.Encabezado); titulo.color = TemaGuardianes.LavandaClaro; titulo.characterSpacing = 8f; }
        TemaGuardianes.Texto(m_TextoReloj, TemaGuardianes.Letra.Encabezado);
        TemaGuardianes.Contorno(m_TextoReloj);
    }

    TMP_Text Texto(string nombre, Transform padre, float tam, TextAlignmentOptions alin)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.layer = 5; g.transform.SetParent(padre, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (fuente != null) t.font = fuente;
        t.fontSize = tam; t.alignment = alin; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    Button Boton(string nombre, Transform padre, Color color)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)); g.layer = 5; g.transform.SetParent(padre, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img;
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = Texto("Texto", g.transform, 19, TextAlignmentOptions.Center);
        var r = (RectTransform)t.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(8, 4); r.offsetMax = new Vector2(-8, -4);
        return b;
    }

    /// <summary>Para pruebas: hace que el tiempo se acabe ya.</summary>
    public void AcabarTiempo() => m_Restante = 0.01f;
    public bool EnDialogo => m_EnDialogo || (m_Panel != null && m_Panel.activeSelf);
}
