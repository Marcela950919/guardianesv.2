using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// When arriving at the map (after choosing a character) it shows the welcome and how to play in the center,
/// with the W A S D keys and the arrow keys drawn. It appears only the first time; the "?" button opens it again.
/// </summary>
public class MapWelcome : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static bool s_AlreadyShown;

    [FormerlySerializedAs("_fuente")] [SerializeField] private TMP_FontAsset _font;
    [FormerlySerializedAs("_titulo")] [SerializeField] private string _title = "¡Bienvenido a Pasto!";
    [FormerlySerializedAs("_introduccion")] [TextArea(2, 4)] [SerializeField] private string _introduction =
        "Explora los lugares más representativos del Carnaval de Negros y Blancos, conoce sus tradiciones, conversa con sus personajes y supera los desafíos del Fantasma del Olvido.";
    [FormerlySerializedAs("_pasoMapa")] [TextArea(1, 3)] [SerializeField] private string _mapStep =
        "<b>Viaja por el mapa:</b> haz clic en un marcador morado y tu personaje irá hasta ese lugar. Al llegar, lee lo que aprendes del sector.";
    [FormerlySerializedAs("_pasoMover")] [TextArea(1, 3)] [SerializeField] private string _moveStep =
        "<b>Muévete en los juegos:</b> usa las teclas <b>W A S D</b> o las <b>flechas</b> del teclado.";
    [FormerlySerializedAs("_pasoFantasma")] [TextArea(1, 3)] [SerializeField] private string _ghostStep =
        "<b>Cuidado con el Fantasma del Olvido:</b> responde bien sus preguntas sobre el carnaval para poder avanzar.";
    [FormerlySerializedAs("_pasoFinal")] [TextArea(1, 3)] [SerializeField] private string _finalStep =
        "<b>Al terminar:</b> pulsa «Terminar recorrido» para ver todo lo que aprendiste.";
    [FormerlySerializedAs("_boton")] [SerializeField] private string _buttonLabel = "¡La aventura comienza!";

    GameObject m_Panel;
    float m_TimeScaleBefore = 1f;
    static Sprite s_Triangle;

    void Awake()
    {
        if (_font == null) _font = TMP_Settings.defaultFontAsset;
        BuildUI();
        if (!s_AlreadyShown) Open();
    }

    void OnDestroy()
    {
        if (IsOpen) { IsOpen = false; Time.timeScale = 1f; }
    }

    /// <summary>So the welcome appears again in a new tour.</summary>
    public static void Reset() => s_AlreadyShown = false;

    public void Open()
    {
        if (IsOpen) return;
        s_AlreadyShown = true;
        IsOpen = true;
        m_TimeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        m_Panel.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        m_Panel.SetActive(false);
        Time.timeScale = m_TimeScaleBefore;
        IsOpen = false;
    }

    // ---------- UI ----------
    void BuildUI()
    {
        var cgo = new GameObject("UI Bienvenida", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        // "?" button to see the explanation again
        var help = MakeButton("BotonAyuda", cgo.transform, "?", new Color(0.35f, 0.25f, 0.6f), Open, 28);
        Place(help, new Vector2(0, 1), new Vector2(24, -24), new Vector2(52, 52));

        // dark background that blocks the map
        m_Panel = new GameObject("Bienvenida", typeof(RectTransform), typeof(Image));
        m_Panel.transform.SetParent(cgo.transform, false);
        var fr = (RectTransform)m_Panel.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        m_Panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);

        // central card
        var card = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(m_Panel.transform, false);
        var tr = (RectTransform)card.transform; Place(tr, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 640));
        card.GetComponent<Image>().color = new Color(0.2f, 0.12f, 0.06f, 0.97f);
        var o = card.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(3, -3);
        var t = card.transform;

        var title = MakeText("Titulo", t, 40, TextAlignmentOptions.Center, _title);
        title.fontStyle = FontStyles.Bold; title.color = new Color(1f, 0.83f, 0.29f);
        Strip(title.rectTransform, 18, 52);
        var intro = MakeText("Introduccion", t, 21, TextAlignmentOptions.Center, _introduction);
        Strip(intro.rectTransform, 76, 64, 50);

        var howTo = MakeText("ComoJugar", t, 24, TextAlignmentOptions.Center, "¿Cómo se juega?");
        howTo.fontStyle = FontStyles.Bold; howTo.color = new Color(1f, 0.83f, 0.29f);
        Strip(howTo.rectTransform, 152, 32);

        float y = 192;
        Step(t, "1", _mapStep, ref y, 58);
        Step(t, "2", _moveStep, ref y, 34);
        Keys(t, ref y);
        Step(t, "3", _ghostStep, ref y, 58);
        Step(t, "4", _finalStep, ref y, 34);

        var ok = MakeButton("Comenzar", t, _buttonLabel, new Color(0.25f, 0.55f, 0.3f), Close, 24);
        Place(ok, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(340, 58));

        m_Panel.SetActive(false);
        // Guardianes visual identity
        GuardianesTheme.ApplyTo(cgo);
        GuardianesTheme.StyleText(title, GuardianesTheme.FontRole.Title);
        GuardianesTheme.DecorativeLine(t, new Vector2(450 - 160, -68), 320);
        GuardianesTheme.StyleText(howTo, GuardianesTheme.FontRole.Heading); howTo.color = GuardianesTheme.LightLavender;
    }

    void Step(Transform parent, string number, string text, ref float y, float height)
    {
        var circle = new GameObject("Num" + number, typeof(RectTransform), typeof(Image));
        circle.transform.SetParent(parent, false);
        var cr = (RectTransform)circle.transform; cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0, 1);
        cr.anchoredPosition = new Vector2(60, -y); cr.sizeDelta = new Vector2(34, 34);
        circle.AddComponent<ThemeIgnore>();
        var ci = circle.GetComponent<Image>(); ci.sprite = GuardianesTheme.CircleSprite; ci.color = GuardianesTheme.Fuchsia;
        var n = MakeText("Texto", circle.transform, 18, TextAlignmentOptions.Center, number);
        GuardianesTheme.StyleText(n, GuardianesTheme.FontRole.Heading); Fill(n.rectTransform);

        var tx = MakeText("Paso" + number, parent, 20, TextAlignmentOptions.TopLeft, text);
        var r = tx.rectTransform; r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(110, -y - height); r.offsetMax = new Vector2(-60, -y + 2);
        y += height + 6;
    }

    /// <summary>Draws W A S D  or  the four arrows, as keys.</summary>
    void Keys(Transform parent, ref float y)
    {
        const float k = 44f, gap = 6f;
        var group = new GameObject("Teclas", typeof(RectTransform)); group.transform.SetParent(parent, false);
        var gr = (RectTransform)group.transform; Place(gr, new Vector2(0.5f, 1), new Vector2(0, -y), new Vector2(500, k * 2 + gap));
        gr.pivot = new Vector2(0.5f, 1); gr.anchoredPosition = new Vector2(0, -y);
        var g = group.transform;

        float block = k * 3 + gap * 2;
        float left = -block - 50, right = 50;
        // W A S D
        Key(g, "W", left + k + gap, 0, k);
        Key(g, "A", left, -(k + gap), k); Key(g, "S", left + k + gap, -(k + gap), k); Key(g, "D", left + 2 * (k + gap), -(k + gap), k);
        var or = MakeText("o", g, 24, TextAlignmentOptions.Center, "o"); or.fontStyle = FontStyles.Bold;
        var orr = or.rectTransform; orr.anchorMin = orr.anchorMax = new Vector2(0.5f, 1); orr.pivot = new Vector2(0.5f, 0.5f);
        orr.anchoredPosition = new Vector2(0, -(k + gap / 2f)); orr.sizeDelta = new Vector2(60, 40);
        // arrows
        Arrow(g, right + k + gap, 0, k, 0f);
        Arrow(g, right, -(k + gap), k, 90f); Arrow(g, right + k + gap, -(k + gap), k, 180f); Arrow(g, right + 2 * (k + gap), -(k + gap), k, -90f);
        y += k * 2 + gap + 12;
    }

    RectTransform Key(Transform parent, string letter, float x, float y, float k)
    {
        var g = new GameObject("Tecla" + letter, typeof(RectTransform), typeof(Image)); g.transform.SetParent(parent, false);
        var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(k, k);
        g.AddComponent<ThemeIgnore>();
        var gi = g.GetComponent<Image>(); gi.sprite = GuardianesTheme.SecondaryButtonSprite; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 1.6f; gi.color = Color.white;
        if (!string.IsNullOrEmpty(letter))
        {
            var t = MakeText("Letra", g.transform, 22, TextAlignmentOptions.Center, letter);
            GuardianesTheme.StyleText(t, GuardianesTheme.FontRole.Heading); t.color = GuardianesTheme.LightLavender; Fill(t.rectTransform);
        }
        return r;
    }

    void Arrow(Transform parent, float x, float y, float k, float rotation)
    {
        var key = Key(parent, "", x, y, k);
        key.name = "TeclaFlecha";
        var f = new GameObject("Flecha", typeof(RectTransform), typeof(Image)); f.transform.SetParent(key, false);
        var r = (RectTransform)f.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(k * 0.5f, k * 0.45f); r.localEulerAngles = new Vector3(0, 0, rotation);
        var img = f.GetComponent<Image>(); img.sprite = Triangle(); img.color = GuardianesTheme.LightLavender; img.raycastTarget = false;
    }

    /// <summary>Upward-pointing triangle (made in code, so it does not depend on the font having arrows).</summary>
    static Sprite Triangle()
    {
        if (s_Triangle != null) return s_Triangle;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            float half = (1f - (y + 0.5f) / n) * n * 0.5f; // width at each height: base at the bottom, tip at the top
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(x + 0.5f - n * 0.5f);
                float a = Mathf.Clamp01(half - d + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        s_Triangle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        return s_Triangle;
    }

    // ---------- helpers ----------
    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
    static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    /// <summary>Horizontal strip starting "top" pixels below the upper edge, "height" pixels tall.</summary>
    static void Strip(RectTransform r, float top, float height, float margin = 30)
    {
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.offsetMin = new Vector2(margin, -top - height); r.offsetMax = new Vector2(-margin, -top);
    }

    TMP_Text MakeText(string objectName, Transform parent, float size, TextAlignmentOptions align, string text)
    {
        var g = new GameObject(objectName, typeof(RectTransform)); g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (_font != null) t.font = _font;
        t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal; t.text = text;
        return t;
    }

    RectTransform MakeButton(string objectName, Transform parent, string text, Color color, UnityEngine.Events.UnityAction action, float size)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(action);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = MakeText("Texto", g.transform, size, TextAlignmentOptions.Center, text); t.fontStyle = FontStyles.Bold;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
        return (RectTransform)g.transform;
    }
}
