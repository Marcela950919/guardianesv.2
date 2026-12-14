using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// En el mapa: al llegar a cada sector muestra su información y lo guarda como visitado.
/// Con el botón "Terminar recorrido" (o al visitar todos) muestra un resumen con todo lo que se aprendió.
/// </summary>
public class ResumenRecorrido : MonoBehaviour
{
    [SerializeField] private AjMapNavigator _navigator;
    [SerializeField] private MapDestination[] _sectores;
    [SerializeField] private TMP_FontAsset _fuente;
    [Tooltip("Escena a la que va el botón \"Salir\" del resumen.")]
    [SerializeField] private string _escenaAlSalir = "VideoIntro";

    GameObject m_Bloqueo, m_Tarjeta, m_Resumen;
    TMP_Text m_TituloTarjeta, m_SubtituloTarjeta, m_TextoTarjeta, m_ContadorTarjeta, m_TituloResumen, m_SubtituloResumen, m_Progreso;
    Transform m_Lista;
    ScrollRect m_ScrollTarjeta;
    Button m_BotonSeguir;
    RectTransform m_BotonSalir;
    bool m_YaMostradoCompleto;

    /// <summary>Se llama cuando el jugador cierra la tarjeta de un sector (con el sector y cuántos lleva visitados).</summary>
    public event System.Action<MapDestination, int> TarjetaCerrada;
    MapDestination m_SectorTarjeta;
    public bool PanelAbierto => (m_Tarjeta != null && m_Tarjeta.activeSelf) || (m_Resumen != null && m_Resumen.activeSelf);

    void Awake()
    {
        if (_navigator == null) _navigator = FindAnyObjectByType<AjMapNavigator>();
        if (_sectores == null || _sectores.Length == 0) _sectores = FindObjectsByType<MapDestination>(FindObjectsInactive.Exclude);
        System.Array.Sort(_sectores, (a, b) => string.CompareOrdinal(a.Titulo, b.Titulo));
        if (_fuente == null) _fuente = TMP_Settings.defaultFontAsset;
        CrearInterfaz();
        if (FindAnyObjectByType<BienvenidaMapa>() == null) new GameObject("BienvenidaMapa").AddComponent<BienvenidaMapa>();
    }

    void Start()
    {
        // al volver de un minijuego: si con ese punto se completó el recorrido, sale la ventana final
        if (!RecorridoMapa.ResumenFinalMostrado && Visitados() >= _sectores.Length) StartCoroutine(ResumenFinalLuego());
    }

    IEnumerator ResumenFinalLuego()
    {
        yield return new WaitForSecondsRealtime(1f);
        while (BienvenidaMapa.Abierta || VideoPunto.Reproduciendo) yield return null;
        RecorridoMapa.ResumenFinalMostrado = true;
        MostrarResumen();
    }

    void OnEnable() { if (_navigator != null) _navigator.DestinationReached += AlLlegar; }
    void OnDisable() { if (_navigator != null) _navigator.DestinationReached -= AlLlegar; }

    void AlLlegar(MapDestination sector)
    {
        if (sector == null) return;
        RecorridoMapa.Registrar(sector.name);
        ActualizarProgreso();
        // ya no sale la información al llegar: se guarda si el video se ve completo
        // y aparece toda junta al terminar el recorrido
        bool conVideo = VideoPunto.Reproducir(sector, () => DespuesDelPunto(sector), () => DespuesDelPunto(sector));
        if (!conVideo) { RecorridoMapa.MarcarAprendido(sector.name); DespuesDelPunto(sector); }
    }

    void DespuesDelPunto(MapDestination sector) => StartCoroutine(DespuesDelPuntoLuego(sector));

    IEnumerator DespuesDelPuntoLuego(MapDestination sector)
    {
        // un cuadro después: si el punto abre un minijuego, la escena ya cambió y esto no sigue
        yield return null;
        if (!RecorridoMapa.ResumenFinalMostrado && Visitados() >= _sectores.Length)
        {
            RecorridoMapa.ResumenFinalMostrado = true;
            MostrarResumen();
        }
        else TarjetaCerrada?.Invoke(sector, Visitados());
    }

    int Visitados()
    {
        int n = 0;
        foreach (var s in _sectores) if (s != null && RecorridoMapa.Visitado(s.name)) n++;
        return n;
    }

    void ActualizarProgreso()
    {
        if (m_Progreso != null) m_Progreso.text = $"Sectores visitados: {Visitados()} / {_sectores.Length}";
    }

    // ---------- tarjeta de un sector ----------
    void MostrarTarjeta(MapDestination sector)
    {
        m_SectorTarjeta = sector;
        // "Calle del Colorado – Arcoíris en el Asfalto": arriba el lugar, debajo el tema
        string titulo = sector.Titulo ?? "";
        int guion = titulo.IndexOf(" – ");
        m_TituloTarjeta.text = guion > 0 ? titulo.Substring(0, guion) : titulo;
        m_SubtituloTarjeta.text = guion > 0 ? titulo.Substring(guion + 3) : "";
        m_TextoTarjeta.text = string.IsNullOrEmpty(sector.Informacion) ? "(Sin información todavía)" : sector.Informacion;
        m_ContadorTarjeta.text = $"Sectores visitados: {Visitados()} / {_sectores.Length}";
        m_Tarjeta.SetActive(true);
        StartCoroutine(SubirScrollTarjeta());
    }

    IEnumerator SubirScrollTarjeta()
    {
        yield return null;
        if (m_ScrollTarjeta != null) m_ScrollTarjeta.verticalNormalizedPosition = 1f;
    }

    public void CerrarTarjeta()
    {
        m_Tarjeta.SetActive(false);
        if (!m_YaMostradoCompleto && Visitados() >= _sectores.Length)
        {
            m_YaMostradoCompleto = true;
            MostrarResumen();
        }
        else TarjetaCerrada?.Invoke(m_SectorTarjeta, Visitados());
    }

    // ---------- resumen ----------
    public void MostrarResumen()
    {
        m_Tarjeta.SetActive(false);
        foreach (Transform h in m_Lista) Destroy(h.gameObject);
        int vis = Visitados(), total = _sectores.Length;
        bool completo = vis >= total;
        int guardados = 0;
        foreach (var s in _sectores) if (s != null && RecorridoMapa.Aprendido(s.name)) guardados++;
        m_TituloResumen.text = "Esta es la información de tu recorrido";
        m_SubtituloResumen.text = vis == 0
            ? "Todavía no has visitado ningún lugar. Haz clic en un lugar del mapa para ir hasta allá."
            : guardados == 0
                ? $"Visitaste {vis} de {total} lugares. La información se guarda cuando ves el video completo."
                : $"Visitaste {vis} de {total} lugares y guardaste la información de {guardados}.";

        // primero lo guardado (en el orden en que se vio), luego lo visitado sin ver el video y lo que falta
        var orden = new List<MapDestination>();
        foreach (var nombre in RecorridoMapa.Aprendidos) foreach (var s in _sectores) if (s != null && s.name == nombre) orden.Add(s);
        foreach (var nombre in RecorridoMapa.Visitados) foreach (var s in _sectores) if (s != null && s.name == nombre && !orden.Contains(s)) orden.Add(s);
        foreach (var s in _sectores) if (s != null && !orden.Contains(s)) orden.Add(s);

        int i = 0;
        foreach (var s in orden)
        {
            var item = Texto("Sector " + s.name, m_Lista, 20, TextAlignmentOptions.TopLeft);
            TemaGuardianes.Texto(item, TemaGuardianes.Letra.Texto);
            if (RecorridoMapa.Aprendido(s.name))
            {
                i++;
                item.text = $"<size=24><color={TemaGuardianes.HexLavandaClaro}><b>{i}. {Corto(s.Titulo)}</b></color></size>\n" +
                            (string.IsNullOrEmpty(s.Resumen) ? "(Sin información todavía)" : s.Resumen);
            }
            else if (RecorridoMapa.Visitado(s.name))
                item.text = $"<color={TemaGuardianes.HexApagado}><b>{Corto(s.Titulo)}</b> · saltaste el video</color>";
            else
                item.text = $"<color={TemaGuardianes.HexApagado}><b>{Corto(s.Titulo)}</b> · todavía no lo visitas</color>";
            item.gameObject.AddComponent<LayoutElement>();
        }
        m_BotonSeguir.gameObject.SetActive(!completo);
        m_BotonSalir.anchoredPosition = new Vector2(completo ? 0f : 130f, 20f);
        m_Resumen.SetActive(true);
        m_Bloqueo.SetActive(true);
        StartCoroutine(SubirScroll());
    }

    /// <summary>Solo el nombre del lugar, sin el subtítulo ("Parque Nariño – El corazón..." → "Parque Nariño").</summary>
    static string Corto(string titulo)
    {
        if (string.IsNullOrEmpty(titulo)) return titulo;
        int guion = titulo.IndexOf(" – ");
        return guion > 0 ? titulo.Substring(0, guion) : titulo;
    }

    IEnumerator SubirScroll()
    {
        yield return null;
        var sr = m_Resumen.GetComponentInChildren<ScrollRect>();
        if (sr != null) sr.verticalNormalizedPosition = 1f;
    }

    public void SeguirRecorriendo()
    {
        m_Resumen.SetActive(false);
        m_Bloqueo.SetActive(false);
    }

    public void Salir()
    {
        RecorridoMapa.Reiniciar();
        Time.timeScale = 1f;
        SceneManager.LoadScene(_escenaAlSalir);
    }

    // ---------- interfaz (se crea al abrir la escena) ----------
    void CrearInterfaz()
    {
        var cgo = new GameObject("UI Recorrido", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
        var raiz = cgo.transform;

        // botón para terminar / salir
        var bt = Boton("BotonTerminar", raiz, "Terminar recorrido", new Color(0.55f, 0.2f, 0.15f), MostrarResumen);
        Poner(bt, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(230, 52));
        m_Progreso = Texto("Progreso", raiz, 20, TextAlignmentOptions.Right);
        Poner(m_Progreso.rectTransform, new Vector2(1, 1), new Vector2(-24, -84), new Vector2(320, 30));
        m_Progreso.fontStyle = FontStyles.Bold;
        ActualizarProgreso();

        // bloqueo de clics al mapa mientras está el resumen
        m_Bloqueo = new GameObject("Bloqueo", typeof(RectTransform), typeof(Image)); m_Bloqueo.transform.SetParent(raiz, false);
        var br = (RectTransform)m_Bloqueo.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        m_Bloqueo.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        m_Bloqueo.SetActive(false);

        // tarjeta del sector
        // tarjeta grande con el texto en una lista que se desplaza (los textos de cada punto son largos)
        m_Tarjeta = Panel("TarjetaSector", raiz, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(880, 580));
        // nombre del lugar, línea decorativa y subtítulo con el tema histórico
        m_TituloTarjeta = Texto("Titulo", m_Tarjeta.transform, 34, TextAlignmentOptions.BottomLeft);
        Estirar(m_TituloTarjeta.rectTransform, new Vector2(32, -64), new Vector2(-76, -16), true);
        m_TituloTarjeta.enableAutoSizing = true; m_TituloTarjeta.fontSizeMin = 22; m_TituloTarjeta.fontSizeMax = 34;
        TemaGuardianes.Linea(m_Tarjeta.transform, new Vector2(32, -70), 320);
        m_SubtituloTarjeta = Texto("Subtitulo", m_Tarjeta.transform, 20, TextAlignmentOptions.TopLeft);
        Estirar(m_SubtituloTarjeta.rectTransform, new Vector2(32, -112), new Vector2(-32, -84), true);
        var scrollTarjeta = new GameObject("Texto con scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        scrollTarjeta.transform.SetParent(m_Tarjeta.transform, false);
        Estirar((RectTransform)scrollTarjeta.transform, new Vector2(24, 76), new Vector2(-24, -120), false);
        scrollTarjeta.GetComponent<Image>().color = new Color(0, 0, 0, 0f);
        var contTarjeta = new GameObject("Contenido", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contTarjeta.transform.SetParent(scrollTarjeta.transform, false);
        var ctr = (RectTransform)contTarjeta.transform; ctr.anchorMin = new Vector2(0, 1); ctr.anchorMax = new Vector2(1, 1); ctr.pivot = new Vector2(0.5f, 1); ctr.offsetMin = ctr.offsetMax = Vector2.zero;
        var vlt = contTarjeta.GetComponent<VerticalLayoutGroup>(); vlt.padding = new RectOffset(16, 16, 12, 12); vlt.childControlHeight = true; vlt.childControlWidth = true; vlt.childForceExpandHeight = false;
        contTarjeta.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        m_ScrollTarjeta = scrollTarjeta.GetComponent<ScrollRect>(); m_ScrollTarjeta.content = ctr; m_ScrollTarjeta.horizontal = false; m_ScrollTarjeta.scrollSensitivity = 30; m_ScrollTarjeta.movementType = ScrollRect.MovementType.Clamped;
        m_TextoTarjeta = Texto("Texto", contTarjeta.transform, 19, TextAlignmentOptions.TopLeft);
        m_TextoTarjeta.gameObject.AddComponent<LayoutElement>();
        m_ContadorTarjeta = Texto("Contador", m_Tarjeta.transform, 18, TextAlignmentOptions.Left); m_ContadorTarjeta.color = new Color(0.8f, 0.8f, 0.8f);
        Poner(m_ContadorTarjeta.rectTransform, new Vector2(0, 0), new Vector2(24, 18), new Vector2(320, 34));
        var bc = Boton("Continuar", m_Tarjeta.transform, "Continuar", new Color(0.25f, 0.55f, 0.3f), CerrarTarjeta);
        Poner(bc, new Vector2(1, 0), new Vector2(-20, 14), new Vector2(170, 44));
        var bx = Boton("Cerrar", m_Tarjeta.transform, "X", new Color(0.75f, 0.2f, 0.15f), CerrarTarjeta);
        Poner(bx, new Vector2(1, 1), new Vector2(-12, -12), new Vector2(42, 42));
        m_Tarjeta.SetActive(false);

        // resumen final
        m_Resumen = Panel("ResumenRecorrido", raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 600));
        m_TituloResumen = Texto("Titulo", m_Resumen.transform, 34, TextAlignmentOptions.Center); m_TituloResumen.fontStyle = FontStyles.Bold; m_TituloResumen.color = new Color(1f, 0.83f, 0.29f);
        Estirar(m_TituloResumen.rectTransform, new Vector2(60, -64), new Vector2(-60, -16), true);
        m_SubtituloResumen = Texto("Subtitulo", m_Resumen.transform, 20, TextAlignmentOptions.Center);
        Estirar(m_SubtituloResumen.rectTransform, new Vector2(30, -118), new Vector2(-30, -68), true);
        var bxr = Boton("Cerrar", m_Resumen.transform, "X", new Color(0.75f, 0.2f, 0.15f), SeguirRecorriendo);
        Poner(bxr, new Vector2(1, 1), new Vector2(-12, -12), new Vector2(42, 42));

        // lista con scroll
        var scroll = new GameObject("Lista", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        scroll.transform.SetParent(m_Resumen.transform, false);
        Estirar((RectTransform)scroll.transform, new Vector2(30, 86), new Vector2(-30, -126), false);
        scroll.GetComponent<Image>().color = new Color(0, 0, 0, 0.92f); // fondo negro para que se lea bien el texto
        var contenido = new GameObject("Contenido", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contenido.transform.SetParent(scroll.transform, false);
        var crt = (RectTransform)contenido.transform; crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1); crt.offsetMin = crt.offsetMax = Vector2.zero;
        var vl = contenido.GetComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(18, 18, 14, 14); vl.spacing = 14; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = scroll.GetComponent<ScrollRect>(); sr.content = crt; sr.horizontal = false; sr.scrollSensitivity = 30; sr.movementType = ScrollRect.MovementType.Clamped;
        m_Lista = contenido.transform;

        m_BotonSeguir = Boton("Seguir", m_Resumen.transform, "Seguir recorriendo", new Color(0.25f, 0.45f, 0.6f), SeguirRecorriendo).GetComponent<Button>();
        Poner((RectTransform)m_BotonSeguir.transform, new Vector2(0.5f, 0), new Vector2(-130, 20), new Vector2(240, 50));
        var bs = m_BotonSalir = Boton("Salir", m_Resumen.transform, "Salir", new Color(0.55f, 0.2f, 0.15f), Salir);
        Poner(bs, new Vector2(0.5f, 0), new Vector2(130, 20), new Vector2(240, 50));
        m_Resumen.SetActive(false);

        // identidad visual de Guardianes (vidrio oscuro, letras Marcellus / Montserrat)
        TemaGuardianes.AplicarA(cgo);
        TemaGuardianes.Texto(m_TituloTarjeta, TemaGuardianes.Letra.Titulo);
        TemaGuardianes.Texto(m_SubtituloTarjeta, TemaGuardianes.Letra.Encabezado); m_SubtituloTarjeta.color = TemaGuardianes.LavandaClaro;
        TemaGuardianes.Texto(m_TituloResumen, TemaGuardianes.Letra.Titulo);
        TemaGuardianes.Texto(m_SubtituloResumen, TemaGuardianes.Letra.Texto); m_SubtituloResumen.color = TemaGuardianes.LavandaClaro;
        TemaGuardianes.Texto(m_ContadorTarjeta, TemaGuardianes.Letra.Texto); m_ContadorTarjeta.color = TemaGuardianes.Lavanda;
        m_Bloqueo.GetComponent<Image>().color = new Color(0, 0, 0, 0.82f); // el mapa queda oscuro detrás del resumen
        m_TituloResumen.enableAutoSizing = true; m_TituloResumen.fontSizeMin = 22; m_TituloResumen.fontSizeMax = 32;
    }

    GameObject Panel(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image)); g.transform.SetParent(padre, false);
        var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
        g.GetComponent<Image>().color = new Color(0.2f, 0.12f, 0.06f, 0.95f);
        var o = g.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(3, -3);
        return g;
    }

    static void Poner(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam) { r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; }

    /// <summary>Estira el rectángulo dentro del padre con márgenes. arriba=true: solo una franja pegada arriba (offsets en y relativos al borde superior).</summary>
    static void Estirar(RectTransform r, Vector2 min, Vector2 max, bool arriba)
    {
        r.anchorMin = arriba ? new Vector2(0, 1) : Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = min; r.offsetMax = max;
    }

    TMP_Text Texto(string nombre, Transform padre, float tam, TextAlignmentOptions alin)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.transform.SetParent(padre, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (_fuente != null) t.font = _fuente;
        t.fontSize = tam; t.alignment = alin; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    RectTransform Boton(string nombre, Transform padre, string texto, Color color, UnityEngine.Events.UnityAction accion)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(padre, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(accion);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = Texto("Texto", g.transform, 20, TextAlignmentOptions.Center); t.fontStyle = FontStyles.Bold; t.text = texto;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
        return (RectTransform)g.transform;
    }
}
