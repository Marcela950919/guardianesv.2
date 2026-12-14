using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Video de cada punto del mapa. Al llegar a un punto se reproduce su video en pantalla completa,
/// con los botones "Saltar video" y "Regresar al mapa".
/// - Saltar video (o cuando el video termina): sigue lo que tocaba (la tarjeta del sector o el minijuego).
/// - Regresar al mapa (o la tecla Esc): cierra el video y se queda en el mapa, sin abrir el minijuego.
///
/// No hay que ponerlo en la escena: se crea solo. Los videos están en Assets/Resources/Videos.
/// Para cambiar un video, pon este componente en la escena del mapa y llena la lista "Videos".
/// </summary>
public class VideoPunto : MonoBehaviour
{
    [Serializable]
    public class VideoDeSector
    {
        [Tooltip("Nombre del punto en el mapa (Display Name o título), por ejemplo Colorado o Concha Acústica.")]
        public string sector;
        public VideoClip video;
    }

    [Tooltip("Video de cada punto. Los puntos que no estén aquí usan los videos de Resources/Videos.")]
    public List<VideoDeSector> videos = new List<VideoDeSector>();
    [Tooltip("Letra de los textos. Si está vacío, usa la de TextMesh Pro por defecto.")]
    public TMP_FontAsset fuente;

    /// <summary>Video que va en cada punto (en orden del 28 de diciembre al 6 de enero).</summary>
    static readonly Dictionary<string, string> s_PorDefecto = new Dictionary<string, string>
    {
        { "colorado", "Videos/1_colorado" },
        { "museotaminango", "Videos/2_el_ano_viejo" },
        { "inem", "Videos/3_carnavalito" },
        { "estadiolibertad", "Videos/4_canto" },
        { "parquenarino", "Videos/5_pericles" },
        { "plazacarnaval", "Videos/6_negritos" },
        { "plazadelcarnaval", "Videos/6_negritos" },
        { "museocarnaval", "Videos/7_blancos" },
        { "museodelcarnaval", "Videos/7_blancos" },
        { "conchaacustica", "Videos/concha1" },
    };

    /// <summary>Puntos cuyo video no se puede saltar (solo se puede regresar al mapa).</summary>
    static readonly HashSet<string> s_SinSaltar = new HashSet<string> { "conchaacustica" };

    /// <summary>Video del final de la Concha Acústica (después del juego de la Reina).</summary>
    public const string VideoFinalConcha = "Videos/concha2";

    static VideoPunto s_Instancia;

    /// <summary>Hay un video en pantalla.</summary>
    public static bool Reproduciendo => s_Instancia != null && s_Instancia.m_Activo;

    VideoPlayer m_Player;
    RenderTexture m_Textura;
    GameObject m_Pantalla;
    RawImage m_Imagen;
    AspectRatioFitter m_Proporcion;
    TMP_Text m_Titulo;
    GameObject m_BotonSaltar;
    bool m_Activo;
    bool m_Mantener;
    MapDestination m_Sector;
    readonly List<Action> m_AlTerminar = new List<Action>();
    readonly List<Action> m_AlRegresar = new List<Action>();
    readonly List<AudioSource> m_Pausados = new List<AudioSource>();

    // ---------- Para los demás scripts ----------

    /// <summary>
    /// Reproduce el video del punto, si tiene. Devuelve false si el punto no tiene video
    /// (entonces quien llamó debe seguir como siempre). Si el video ya está sonando para ese punto,
    /// solo agrega lo que hay que hacer al terminar o al regresar.
    /// </summary>
    public static bool Reproducir(MapDestination sector, Action alTerminar, Action alRegresar = null)
    {
        if (sector == null) return false;
        if (s_Instancia == null)
        {
            s_Instancia = FindAnyObjectByType<VideoPunto>();
            if (s_Instancia == null) s_Instancia = new GameObject("VideoPunto").AddComponent<VideoPunto>();
        }
        return s_Instancia.Iniciar(sector, alTerminar, alRegresar);
    }

    /// <summary>
    /// Llamar dentro de lo que se hace al terminar el video cuando lo que sigue es cargar otra escena:
    /// la pantalla del video se queda puesta (sin mostrar el mapa) hasta que la escena nueva aparezca.
    /// </summary>
    public static void MantenerPantalla()
    {
        if (s_Instancia != null) s_Instancia.m_Mantener = true;
    }

    /// <summary>Busca el video de un punto: primero en la lista del Inspector, luego en Resources/Videos.</summary>
    public VideoClip VideoDe(MapDestination sector)
    {
        var claves = new[] { Normalizar(sector.DisplayName), Normalizar(sector.Titulo), Normalizar(sector.name) };
        foreach (var v in videos)
        {
            if (v == null || v.video == null) continue;
            string k = Normalizar(v.sector);
            foreach (var c in claves) if (c.Length > 0 && c == k) return v.video;
        }
        foreach (var c in claves)
            if (s_PorDefecto.TryGetValue(c, out var ruta)) return Resources.Load<VideoClip>(ruta);
        return null;
    }

    // ---------- Reproducción ----------

    void Awake()
    {
        if (s_Instancia != null && s_Instancia != this) { Destroy(gameObject); return; }
        s_Instancia = this;
    }

    void OnDestroy()
    {
        if (s_Instancia == this) s_Instancia = null;
        if (m_Textura != null) m_Textura.Release();
    }

    bool Iniciar(MapDestination sector, Action alTerminar, Action alRegresar)
    {
        if (m_Activo && m_Sector == sector)
        {
            if (alTerminar != null) m_AlTerminar.Add(alTerminar);
            if (alRegresar != null) m_AlRegresar.Add(alRegresar);
            return true;
        }

        var clip = VideoDe(sector);
        if (clip == null) return false;
        if (m_Activo) Cerrar();

        if (m_Pantalla == null) CrearInterfaz();
        m_Sector = sector;
        m_AlTerminar.Clear(); m_AlRegresar.Clear();
        if (alTerminar != null) m_AlTerminar.Add(alTerminar);
        if (alRegresar != null) m_AlRegresar.Add(alRegresar);

        if (m_Textura != null) { m_Textura.Release(); Destroy(m_Textura); }
        m_Textura = new RenderTexture(Mathf.Max(16, (int)clip.width), Mathf.Max(16, (int)clip.height), 0);
        m_Imagen.texture = m_Textura;
        m_Proporcion.aspectRatio = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;
        m_Titulo.text = sector.Titulo;
        bool sinSaltar = false;
        foreach (var c in new[] { Normalizar(sector.DisplayName), Normalizar(sector.Titulo), Normalizar(sector.name) })
            if (s_SinSaltar.Contains(c)) sinSaltar = true;
        if (m_BotonSaltar != null) m_BotonSaltar.SetActive(!sinSaltar);

        PrepararAudio(m_Player, clip);
        m_Player.targetTexture = m_Textura;
        m_Player.clip = clip;
        m_Player.isLooping = false;
        m_Player.Play();

        PausarOtrosSonidos();
        var fila = m_Pantalla.transform.Find("Botones");
        if (fila != null) fila.gameObject.SetActive(true);
        m_Pantalla.SetActive(true);
        m_Activo = true;
        return true;
    }

    void Update()
    {
        if (m_Activo && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Regresar();
    }

    void AlTerminarVideo(VideoPlayer vp)
    {
        if (!m_Activo) return;
        // lo vio hasta el final: la información de este punto queda guardada para el resumen
        if (m_Sector != null) RecorridoMapa.MarcarAprendido(m_Sector.name);
        Saltar();
    }

    /// <summary>Botón "Saltar video": sigue con lo que tocaba después del video.</summary>
    public void Saltar()
    {
        var acciones = new List<Action>(m_AlTerminar);
        m_Mantener = false;
        foreach (var a in acciones) a?.Invoke();
        Cerrar(m_Mantener);
    }

    /// <summary>Botón "Regresar al mapa": cierra el video y se queda en el mapa.</summary>
    public void Regresar()
    {
        var acciones = new List<Action>(m_AlRegresar);
        Cerrar();
        foreach (var a in acciones) a?.Invoke();
    }

    void Cerrar(bool mantenerPantalla = false)
    {
        m_Activo = false;
        m_Sector = null;
        m_Mantener = false;
        m_AlTerminar.Clear(); m_AlRegresar.Clear();
        if (mantenerPantalla)
        {
            // se va a cargar otra escena: queda la última imagen del video, sin botones
            if (m_Player != null) m_Player.Pause();
            var botones = m_Pantalla != null ? m_Pantalla.transform.Find("Botones") : null;
            if (botones != null) botones.gameObject.SetActive(false);
            return;
        }
        if (m_Player != null) m_Player.Stop();
        if (m_Pantalla != null) m_Pantalla.SetActive(false);
        foreach (var a in m_Pausados) if (a != null) a.UnPause();
        m_Pausados.Clear();
    }

    void PausarOtrosSonidos()
    {
        m_Pausados.Clear();
        foreach (var a in FindObjectsByType<AudioSource>())
            if (a.isPlaying) { a.Pause(); m_Pausados.Add(a); }
    }

    /// <summary>Activa el sonido del video (hace falta al cambiar de video desde código).</summary>
    public static void PrepararAudio(VideoPlayer vp, VideoClip clip)
    {
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        ushort pistas = clip != null ? clip.audioTrackCount : (ushort)1;
        vp.controlledAudioTrackCount = pistas;
        for (ushort i = 0; i < pistas; i++)
        {
            vp.EnableAudioTrack(i, true);
            vp.SetDirectAudioVolume(i, 1f);
        }
    }

    // ---------- Interfaz ----------

    void CrearInterfaz()
    {
        AsegurarEventSystem();

        m_Player = gameObject.AddComponent<VideoPlayer>();
        m_Player.playOnAwake = false;
        m_Player.renderMode = VideoRenderMode.RenderTexture;
        m_Player.loopPointReached += AlTerminarVideo;

        var cgo = new GameObject("UI Video del punto", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        // fondo negro que tapa el mapa y no deja hacer clic en él
        m_Pantalla = new GameObject("Pantalla", typeof(RectTransform), typeof(Image));
        m_Pantalla.transform.SetParent(cgo.transform, false);
        Llenar((RectTransform)m_Pantalla.transform);
        m_Pantalla.GetComponent<Image>().color = Color.black;

        var vgo = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        vgo.transform.SetParent(m_Pantalla.transform, false);
        // deja espacio arriba para el título y abajo para los botones, así no tapan el video
        var vr = (RectTransform)vgo.transform;
        vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
        vr.offsetMin = new Vector2(40, 92); vr.offsetMax = new Vector2(-40, -64);
        m_Imagen = vgo.GetComponent<RawImage>(); m_Imagen.raycastTarget = false;
        m_Proporcion = vgo.GetComponent<AspectRatioFitter>(); m_Proporcion.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        m_Titulo = Texto("Titulo", m_Pantalla.transform, 26, TextAlignmentOptions.Left, fuente);
        m_Titulo.fontStyle = FontStyles.Bold; m_Titulo.color = new Color(1f, 0.83f, 0.29f);
        m_Titulo.outlineWidth = 0.2f; m_Titulo.outlineColor = Color.black;
        Poner(m_Titulo.rectTransform, new Vector2(0, 1), new Vector2(24, -20), new Vector2(700, 40));

        var botones = Botones(m_Pantalla.transform, Saltar, Regresar, fuente);
        botones.SetAsLastSibling();
        m_BotonSaltar = botones.Find("Saltar").gameObject;
        m_Pantalla.SetActive(false);
        TemaGuardianes.AplicarA(cgo);
    }

    /// <summary>
    /// Pone los botones "Saltar video" y "Regresar al mapa" abajo a la derecha. Si no se da un padre,
    /// crea su propia capa encima de todo (sirve para videos que no son de este script).
    /// </summary>
    public static RectTransform Botones(Transform padre, UnityEngine.Events.UnityAction saltar, UnityEngine.Events.UnityAction regresar, TMP_FontAsset fuente = null)
    {
        if (padre == null)
        {
            AsegurarEventSystem();
            var cgo = new GameObject("UI Botones del video", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
            padre = cgo.transform;
        }
        var fila = new GameObject("Botones", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        fila.transform.SetParent(padre, false);
        var r = (RectTransform)fila.transform;
        Poner(r, new Vector2(1, 0), new Vector2(-24, 24), new Vector2(460, 52));
        var hl = fila.GetComponent<HorizontalLayoutGroup>(); hl.spacing = 16; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = true;
        Boton("Saltar", fila.transform, "Saltar video  >>", new Color(0.25f, 0.45f, 0.6f), saltar, fuente);
        Boton("RegresarAlMapa", fila.transform, "Regresar al mapa", new Color(0.55f, 0.2f, 0.15f), regresar, fuente);
        TemaGuardianes.AplicarA(fila);
        return r;
    }

    static void AsegurarEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static void Poner(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam) { r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; }
    static void Llenar(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static TMP_Text Texto(string nombre, Transform padre, float tam, TextAlignmentOptions alin, TMP_FontAsset fuente)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.transform.SetParent(padre, false);
        var t = g.AddComponent<TextMeshProUGUI>();
        var f = fuente != null ? fuente : TMP_Settings.defaultFontAsset;
        if (f != null) t.font = f;
        t.fontSize = tam; t.alignment = alin; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static void Boton(string nombre, Transform padre, string texto, Color color, UnityEngine.Events.UnityAction accion, TMP_FontAsset fuente)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(padre, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(accion);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var o = g.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(2, -2);
        var t = Texto("Texto", g.transform, 20, TextAlignmentOptions.Center, fuente); t.fontStyle = FontStyles.Bold; t.text = texto;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
    }

    /// <summary>Quita tildes, espacios y mayúsculas: "Parque Nariño" y "ParqueNarino" quedan iguales.</summary>
    static string Normalizar(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }
}
