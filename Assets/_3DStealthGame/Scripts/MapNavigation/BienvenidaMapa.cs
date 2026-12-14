using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Al llegar al mapa (después de elegir personaje) muestra en el centro la bienvenida y cómo se juega,
/// con las teclas W A S D y las flechas dibujadas. Sale solo la primera vez; el botón "?" la vuelve a abrir.
/// </summary>
public class BienvenidaMapa : MonoBehaviour
{
    public static bool Abierta { get; private set; }
    static bool s_YaMostrada;

    [SerializeField] private TMP_FontAsset _fuente;
    [SerializeField] private string _titulo = "¡Bienvenido a Pasto!";
    [TextArea(2, 4)] [SerializeField] private string _introduccion =
        "Explora los lugares más representativos del Carnaval de Negros y Blancos, conoce sus tradiciones, conversa con sus personajes y supera los desafíos del Fantasma del Olvido.";
    [TextArea(1, 3)] [SerializeField] private string _pasoMapa =
        "<b>Viaja por el mapa:</b> haz clic en un marcador morado y tu personaje irá hasta ese lugar. Al llegar, lee lo que aprendes del sector.";
    [TextArea(1, 3)] [SerializeField] private string _pasoMover =
        "<b>Muévete en los juegos:</b> usa las teclas <b>W A S D</b> o las <b>flechas</b> del teclado.";
    [TextArea(1, 3)] [SerializeField] private string _pasoFantasma =
        "<b>Cuidado con el Fantasma del Olvido:</b> responde bien sus preguntas sobre el carnaval para poder avanzar.";
    [TextArea(1, 3)] [SerializeField] private string _pasoFinal =
        "<b>Al terminar:</b> pulsa «Terminar recorrido» para ver todo lo que aprendiste.";
    [SerializeField] private string _boton = "¡La aventura comienza!";

    GameObject m_Panel;
    float m_EscalaAntes = 1f;
    static Sprite s_Triangulo;

    void Awake()
    {
        if (_fuente == null) _fuente = TMP_Settings.defaultFontAsset;
        CrearInterfaz();
        if (!s_YaMostrada) Abrir();
    }

    void OnDestroy()
    {
        if (Abierta) { Abierta = false; Time.timeScale = 1f; }
    }

    /// <summary>Para que la bienvenida vuelva a salir en un recorrido nuevo.</summary>
    public static void Reiniciar() => s_YaMostrada = false;

    public void Abrir()
    {
        if (Abierta) return;
        s_YaMostrada = true;
        Abierta = true;
        m_EscalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        m_Panel.SetActive(true);
    }

    public void Cerrar()
    {
        if (!Abierta) return;
        m_Panel.SetActive(false);
        Time.timeScale = m_EscalaAntes;
        Abierta = false;
    }

    // ---------- interfaz ----------
    void CrearInterfaz()
    {
        var cgo = new GameObject("UI Bienvenida", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        // botón "?" para volver a ver la explicación
        var ayuda = Boton("BotonAyuda", cgo.transform, "?", new Color(0.35f, 0.25f, 0.6f), Abrir, 28);
        Poner(ayuda, new Vector2(0, 1), new Vector2(24, -24), new Vector2(52, 52));

        // fondo oscuro que bloquea el mapa
        m_Panel = new GameObject("Bienvenida", typeof(RectTransform), typeof(Image));
        m_Panel.transform.SetParent(cgo.transform, false);
        var fr = (RectTransform)m_Panel.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        m_Panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);

        // tarjeta central
        var tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
        tarjeta.transform.SetParent(m_Panel.transform, false);
        var tr = (RectTransform)tarjeta.transform; Poner(tr, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 640));
        tarjeta.GetComponent<Image>().color = new Color(0.2f, 0.12f, 0.06f, 0.97f);
        var o = tarjeta.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(3, -3);
        var t = tarjeta.transform;

        var titulo = Texto("Titulo", t, 40, TextAlignmentOptions.Center, _titulo);
        titulo.fontStyle = FontStyles.Bold; titulo.color = new Color(1f, 0.83f, 0.29f);
        Franja(titulo.rectTransform, 18, 52);
        var intro = Texto("Introduccion", t, 21, TextAlignmentOptions.Center, _introduccion);
        Franja(intro.rectTransform, 76, 64, 50);

        var como = Texto("ComoJugar", t, 24, TextAlignmentOptions.Center, "¿Cómo se juega?");
        como.fontStyle = FontStyles.Bold; como.color = new Color(1f, 0.83f, 0.29f);
        Franja(como.rectTransform, 152, 32);

        float y = 192;
        Paso(t, "1", _pasoMapa, ref y, 58);
        Paso(t, "2", _pasoMover, ref y, 34);
        Teclas(t, ref y);
        Paso(t, "3", _pasoFantasma, ref y, 58);
        Paso(t, "4", _pasoFinal, ref y, 34);

        var ok = Boton("Comenzar", t, _boton, new Color(0.25f, 0.55f, 0.3f), Cerrar, 24);
        Poner(ok, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(340, 58));

        m_Panel.SetActive(false);
        // identidad visual de Guardianes
        TemaGuardianes.AplicarA(cgo);
        TemaGuardianes.Texto(titulo, TemaGuardianes.Letra.Titulo);
        TemaGuardianes.Linea(t, new Vector2(450 - 160, -68), 320);
        TemaGuardianes.Texto(como, TemaGuardianes.Letra.Encabezado); como.color = TemaGuardianes.LavandaClaro;
    }

    void Paso(Transform padre, string numero, string texto, ref float y, float alto)
    {
        var circulo = new GameObject("Num" + numero, typeof(RectTransform), typeof(Image));
        circulo.transform.SetParent(padre, false);
        var cr = (RectTransform)circulo.transform; cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0, 1);
        cr.anchoredPosition = new Vector2(60, -y); cr.sizeDelta = new Vector2(34, 34);
        circulo.AddComponent<TemaIgnorar>();
        var ci = circulo.GetComponent<Image>(); ci.sprite = TemaGuardianes.SpriteCirculo; ci.color = TemaGuardianes.Fucsia;
        var n = Texto("Texto", circulo.transform, 18, TextAlignmentOptions.Center, numero);
        TemaGuardianes.Texto(n, TemaGuardianes.Letra.Encabezado); Llenar(n.rectTransform);

        var tx = Texto("Paso" + numero, padre, 20, TextAlignmentOptions.TopLeft, texto);
        var r = tx.rectTransform; r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(110, -y - alto); r.offsetMax = new Vector2(-60, -y + 2);
        y += alto + 6;
    }

    /// <summary>Dibuja W A S D  o  las cuatro flechas, como teclas.</summary>
    void Teclas(Transform padre, ref float y)
    {
        const float k = 44f, sep = 6f;
        var grupo = new GameObject("Teclas", typeof(RectTransform)); grupo.transform.SetParent(padre, false);
        var gr = (RectTransform)grupo.transform; Poner(gr, new Vector2(0.5f, 1), new Vector2(0, -y), new Vector2(500, k * 2 + sep));
        gr.pivot = new Vector2(0.5f, 1); gr.anchoredPosition = new Vector2(0, -y);
        var g = grupo.transform;

        float bloque = k * 3 + sep * 2;
        float izq = -bloque - 50, der = 50;
        // W A S D
        Tecla(g, "W", izq + k + sep, 0, k);
        Tecla(g, "A", izq, -(k + sep), k); Tecla(g, "S", izq + k + sep, -(k + sep), k); Tecla(g, "D", izq + 2 * (k + sep), -(k + sep), k);
        var o = Texto("o", g, 24, TextAlignmentOptions.Center, "o"); o.fontStyle = FontStyles.Bold;
        var or = o.rectTransform; or.anchorMin = or.anchorMax = new Vector2(0.5f, 1); or.pivot = new Vector2(0.5f, 0.5f);
        or.anchoredPosition = new Vector2(0, -(k + sep / 2f)); or.sizeDelta = new Vector2(60, 40);
        // flechas
        Flecha(g, der + k + sep, 0, k, 0f);
        Flecha(g, der, -(k + sep), k, 90f); Flecha(g, der + k + sep, -(k + sep), k, 180f); Flecha(g, der + 2 * (k + sep), -(k + sep), k, -90f);
        y += k * 2 + sep + 12;
    }

    RectTransform Tecla(Transform padre, string letra, float x, float y, float k)
    {
        var g = new GameObject("Tecla" + letra, typeof(RectTransform), typeof(Image)); g.transform.SetParent(padre, false);
        var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(k, k);
        g.AddComponent<TemaIgnorar>();
        var gi = g.GetComponent<Image>(); gi.sprite = TemaGuardianes.SpriteBotonSecundario; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 1.6f; gi.color = Color.white;
        if (!string.IsNullOrEmpty(letra))
        {
            var t = Texto("Letra", g.transform, 22, TextAlignmentOptions.Center, letra);
            TemaGuardianes.Texto(t, TemaGuardianes.Letra.Encabezado); t.color = TemaGuardianes.LavandaClaro; Llenar(t.rectTransform);
        }
        return r;
    }

    void Flecha(Transform padre, float x, float y, float k, float giro)
    {
        var tecla = Tecla(padre, "", x, y, k);
        tecla.name = "TeclaFlecha";
        var f = new GameObject("Flecha", typeof(RectTransform), typeof(Image)); f.transform.SetParent(tecla, false);
        var r = (RectTransform)f.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(k * 0.5f, k * 0.45f); r.localEulerAngles = new Vector3(0, 0, giro);
        var img = f.GetComponent<Image>(); img.sprite = Triangulo(); img.color = TemaGuardianes.LavandaClaro; img.raycastTarget = false;
    }

    /// <summary>Triángulo que apunta hacia arriba (se crea por código, así no depende de que la fuente tenga flechas).</summary>
    static Sprite Triangulo()
    {
        if (s_Triangulo != null) return s_Triangulo;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            float mitad = (1f - (y + 0.5f) / n) * n * 0.5f; // ancho a cada altura: base abajo, punta arriba
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(x + 0.5f - n * 0.5f);
                float a = Mathf.Clamp01(mitad - d + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        s_Triangulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        return s_Triangulo;
    }

    // ---------- ayudas ----------
    static void Poner(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam) { r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam; }
    static void Llenar(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    /// <summary>Franja horizontal desde "arriba" píxeles bajo el borde superior, de "alto" píxeles.</summary>
    static void Franja(RectTransform r, float arriba, float alto, float margen = 30)
    {
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(margen, -arriba - alto); r.offsetMax = new Vector2(-margen, -arriba);
    }

    TMP_Text Texto(string nombre, Transform padre, float tam, TextAlignmentOptions alin, string texto)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.transform.SetParent(padre, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (_fuente != null) t.font = _fuente;
        t.fontSize = tam; t.alignment = alin; t.color = Color.white; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal; t.text = texto;
        return t;
    }

    RectTransform Boton(string nombre, Transform padre, string texto, Color color, UnityEngine.Events.UnityAction accion, float tam)
    {
        var g = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(padre, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(accion);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = Texto("Texto", g.transform, tam, TextAlignmentOptions.Center, texto); t.fontStyle = FontStyles.Bold;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
        return (RectTransform)g.transform;
    }
}
