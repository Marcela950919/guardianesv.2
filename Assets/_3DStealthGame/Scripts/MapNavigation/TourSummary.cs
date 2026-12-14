using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// On the map: when arriving at each sector it records it as visited.
/// With the "Terminar recorrido" button (or after visiting all of them) it shows a summary of everything learned.
/// </summary>
public class TourSummary : MonoBehaviour
{
    [SerializeField] private AjMapNavigator _navigator;
    [FormerlySerializedAs("_sectores")] [SerializeField] private MapDestination[] _sectors;
    [FormerlySerializedAs("_fuente")] [SerializeField] private TMP_FontAsset _font;
    [Tooltip("Scene the summary's \"Salir\" button loads outside the web version (on the web the page reloads and shows the Play button).")]
    [FormerlySerializedAs("_escenaAlSalir")] [SerializeField] private string _sceneOnExit = "VideoIntro";

    GameObject m_Blocker, m_Card, m_Summary;
    TMP_Text m_CardTitle, m_CardSubtitle, m_CardText, m_CardCounter, m_SummaryTitle, m_SummarySubtitle, m_Progress;
    Transform m_List;
    ScrollRect m_CardScroll, m_SummaryScroll;
    Button m_KeepExploringButton;
    RectTransform m_ExitButton;
    bool m_CompleteAlreadyShown;

    /// <summary>Called when the player closes a sector card (with the sector and how many have been visited).</summary>
    public event System.Action<MapDestination, int> CardClosed;
    MapDestination m_CardSector;
    public bool IsPanelOpen => (m_Card != null && m_Card.activeSelf) || (m_Summary != null && m_Summary.activeSelf);

    void Awake()
    {
        if (_navigator == null) _navigator = FindAnyObjectByType<AjMapNavigator>();
        if (_sectors == null || _sectors.Length == 0) _sectors = FindObjectsByType<MapDestination>(FindObjectsInactive.Exclude);
        System.Array.Sort(_sectors, (a, b) => string.CompareOrdinal(a.Title, b.Title));
        if (_font == null) _font = TMP_Settings.defaultFontAsset;
        BuildUI();
        if (FindAnyObjectByType<MapWelcome>() == null) new GameObject("BienvenidaMapa").AddComponent<MapWelcome>();
    }

    void Start()
    {
        // back from a mini-game: if that point completed the tour, the final window appears
        if (!MapTour.FinalSummaryShown && VisitedCount() >= _sectors.Length) StartCoroutine(FinalSummaryLater());
    }

    IEnumerator FinalSummaryLater()
    {
        yield return new WaitForSecondsRealtime(1f);
        while (MapWelcome.IsOpen || PointVideo.IsPlaying) yield return null;
        MapTour.FinalSummaryShown = true;
        ShowSummary();
    }

    void OnEnable() { if (_navigator != null) _navigator.DestinationReached += OnArrived; }
    void OnDisable() { if (_navigator != null) _navigator.DestinationReached -= OnArrived; }

    void OnArrived(MapDestination sector)
    {
        if (sector == null) return;
        MapTour.Register(sector.name);
        UpdateProgress();
        // the information no longer pops up on arrival: it is saved if the video is watched completely
        // and everything appears together at the end of the tour
        bool hasVideo = PointVideo.Play(sector, () => AfterPoint(sector), () => AfterPoint(sector));
        if (!hasVideo) { MapTour.MarkLearned(sector.name); AfterPoint(sector); }
    }

    void AfterPoint(MapDestination sector) => StartCoroutine(AfterPointLater(sector));

    IEnumerator AfterPointLater(MapDestination sector)
    {
        // one frame later: if the point opens a mini-game, the scene has already changed and this does not continue
        yield return null;
        if (!MapTour.FinalSummaryShown && VisitedCount() >= _sectors.Length)
        {
            MapTour.FinalSummaryShown = true;
            ShowSummary();
        }
        else CardClosed?.Invoke(sector, VisitedCount());
    }

    int VisitedCount()
    {
        int n = 0;
        foreach (var s in _sectors) if (s != null && MapTour.WasVisited(s.name)) n++;
        return n;
    }

    void UpdateProgress()
    {
        if (m_Progress != null) m_Progress.text = $"Sectores visitados: {VisitedCount()} / {_sectors.Length}";
    }

    // ---------- card of one sector ----------
    void ShowCard(MapDestination sector)
    {
        m_CardSector = sector;
        // "Calle del Colorado – Arcoíris en el Asfalto": the place on top, the theme below
        string title = sector.Title ?? "";
        int dash = title.IndexOf(" – ");
        m_CardTitle.text = dash > 0 ? title.Substring(0, dash) : title;
        m_CardSubtitle.text = dash > 0 ? title.Substring(dash + 3) : "";
        m_CardText.text = string.IsNullOrEmpty(sector.Information) ? "(Sin información todavía)" : sector.Information;
        m_CardCounter.text = $"Sectores visitados: {VisitedCount()} / {_sectors.Length}";
        m_Card.SetActive(true);
        StartCoroutine(ScrollCardToTop());
    }

    IEnumerator ScrollCardToTop()
    {
        yield return null;
        if (m_CardScroll != null) m_CardScroll.verticalNormalizedPosition = 1f;
    }

    public void CloseCard()
    {
        m_Card.SetActive(false);
        if (!m_CompleteAlreadyShown && VisitedCount() >= _sectors.Length)
        {
            m_CompleteAlreadyShown = true;
            ShowSummary();
        }
        else CardClosed?.Invoke(m_CardSector, VisitedCount());
    }

    // ---------- summary ----------
    public void ShowSummary()
    {
        m_Card.SetActive(false);
        foreach (Transform child in m_List) Destroy(child.gameObject);
        int visited = VisitedCount(), total = _sectors.Length;
        bool complete = visited >= total;
        int saved = 0;
        foreach (var s in _sectors) if (s != null && MapTour.WasLearned(s.name)) saved++;
        m_SummaryTitle.text = "Esta es la información de tu recorrido";
        m_SummarySubtitle.text = visited == 0
            ? "Todavía no has visitado ningún lugar. Haz clic en un lugar del mapa para ir hasta allá."
            : saved == 0
                ? $"Visitaste {visited} de {total} lugares. La información se guarda cuando ves el video completo."
                : $"Visitaste {visited} de {total} lugares y guardaste la información de {saved}.";

        // first what was saved (in the order it was watched), then visited without watching the video, then what is missing
        var order = new List<MapDestination>();
        foreach (var name in MapTour.Learned) foreach (var s in _sectors) if (s != null && s.name == name) order.Add(s);
        foreach (var name in MapTour.Visited) foreach (var s in _sectors) if (s != null && s.name == name && !order.Contains(s)) order.Add(s);
        foreach (var s in _sectors) if (s != null && !order.Contains(s)) order.Add(s);

        int i = 0;
        foreach (var s in order)
        {
            var item = MakeText("Sector " + s.name, m_List, 20, TextAlignmentOptions.TopLeft);
            GuardianesTheme.StyleText(item, GuardianesTheme.FontRole.Body);
            if (MapTour.WasLearned(s.name))
            {
                i++;
                item.text = $"<size=24><color={GuardianesTheme.HexLightLavender}><b>{i}. {ShortName(s.Title)}</b></color></size>\n" +
                            (string.IsNullOrEmpty(s.Summary) ? "(Sin información todavía)" : s.Summary);
            }
            else if (MapTour.WasVisited(s.name))
                item.text = $"<color={GuardianesTheme.HexMuted}><b>{ShortName(s.Title)}</b> · saltaste el video</color>";
            else
                item.text = $"<color={GuardianesTheme.HexMuted}><b>{ShortName(s.Title)}</b> · todavía no lo visitas</color>";
            item.gameObject.AddComponent<LayoutElement>();
        }
        m_KeepExploringButton.gameObject.SetActive(!complete);
        m_ExitButton.anchoredPosition = new Vector2(complete ? 0f : 130f, 20f);
        m_Summary.SetActive(true);
        m_Blocker.SetActive(true);
        StartCoroutine(ScrollToTop());
    }

    /// <summary>Only the place name, without the subtitle ("Parque Nariño – El corazón..." → "Parque Nariño").</summary>
    static string ShortName(string title)
    {
        if (string.IsNullOrEmpty(title)) return title;
        int dash = title.IndexOf(" – ");
        return dash > 0 ? title.Substring(0, dash) : title;
    }

    IEnumerator ScrollToTop()
    {
        yield return null;
        var sr = m_Summary.GetComponentInChildren<ScrollRect>();
        if (sr != null) sr.verticalNormalizedPosition = 1f;
    }

    public void KeepExploring()
    {
        m_Summary.SetActive(false);
        m_Blocker.SetActive(false);
    }

    /// <summary>"Salir" button: goes back to the start of the game (where the Play button is).</summary>
    public void Exit() => ExitToStart.Go(_sceneOnExit);

    // ---------- UI (built when the scene opens) ----------
    void BuildUI()
    {
        var cgo = new GameObject("UI Recorrido", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
        var root = cgo.transform;

        // button to finish the tour
        var bt = MakeButton("BotonTerminar", root, "Terminar recorrido", new Color(0.55f, 0.2f, 0.15f), ShowSummary);
        Place(bt, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(230, 52));
        m_Progress = MakeText("Progreso", root, 20, TextAlignmentOptions.Right);
        Place(m_Progress.rectTransform, new Vector2(1, 1), new Vector2(-24, -84), new Vector2(320, 30));
        m_Progress.fontStyle = FontStyles.Bold;
        UpdateProgress();

        // blocks clicks on the map while the summary is open
        m_Blocker = new GameObject("Bloqueo", typeof(RectTransform), typeof(Image)); m_Blocker.transform.SetParent(root, false);
        var br = (RectTransform)m_Blocker.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        m_Blocker.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        m_Blocker.SetActive(false);

        // sector card
        // big card with the text inside a scrolling list (the texts of each point are long)
        m_Card = MakePanel("TarjetaSector", root, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(880, 580));
        // place name, decorative line and subtitle with the historical theme
        m_CardTitle = MakeText("Titulo", m_Card.transform, 34, TextAlignmentOptions.BottomLeft);
        Stretch(m_CardTitle.rectTransform, new Vector2(32, -64), new Vector2(-76, -16), true);
        m_CardTitle.enableAutoSizing = true; m_CardTitle.fontSizeMin = 22; m_CardTitle.fontSizeMax = 34;
        GuardianesTheme.DecorativeLine(m_Card.transform, new Vector2(32, -70), 320);
        m_CardSubtitle = MakeText("Subtitulo", m_Card.transform, 20, TextAlignmentOptions.TopLeft);
        Stretch(m_CardSubtitle.rectTransform, new Vector2(32, -112), new Vector2(-32, -84), true);
        var cardScroll = new GameObject("Texto con scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        cardScroll.transform.SetParent(m_Card.transform, false);
        Stretch((RectTransform)cardScroll.transform, new Vector2(24, 76), new Vector2(-48, -120), false); // the scroll bar goes on the right
        cardScroll.GetComponent<Image>().color = new Color(0, 0, 0, 0f);
        var cardContent = new GameObject("Contenido", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        cardContent.transform.SetParent(cardScroll.transform, false);
        var ctr = (RectTransform)cardContent.transform; ctr.anchorMin = new Vector2(0, 1); ctr.anchorMax = new Vector2(1, 1); ctr.pivot = new Vector2(0.5f, 1); ctr.offsetMin = ctr.offsetMax = Vector2.zero;
        var vlt = cardContent.GetComponent<VerticalLayoutGroup>(); vlt.padding = new RectOffset(16, 16, 12, 12); vlt.childControlHeight = true; vlt.childControlWidth = true; vlt.childForceExpandHeight = false;
        cardContent.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        m_CardScroll = cardScroll.GetComponent<ScrollRect>(); m_CardScroll.content = ctr; m_CardScroll.horizontal = false; m_CardScroll.scrollSensitivity = 30; m_CardScroll.movementType = ScrollRect.MovementType.Clamped;
        m_CardText = MakeText("Texto", cardContent.transform, 19, TextAlignmentOptions.TopLeft);
        m_CardText.gameObject.AddComponent<LayoutElement>();
        m_CardCounter = MakeText("Contador", m_Card.transform, 18, TextAlignmentOptions.Left); m_CardCounter.color = new Color(0.8f, 0.8f, 0.8f);
        Place(m_CardCounter.rectTransform, new Vector2(0, 0), new Vector2(24, 18), new Vector2(320, 34));
        var bc = MakeButton("Continuar", m_Card.transform, "Continuar", new Color(0.25f, 0.55f, 0.3f), CloseCard);
        Place(bc, new Vector2(1, 0), new Vector2(-20, 14), new Vector2(170, 44));
        var bx = MakeButton("Cerrar", m_Card.transform, "X", new Color(0.75f, 0.2f, 0.15f), CloseCard);
        Place(bx, new Vector2(1, 1), new Vector2(-12, -12), new Vector2(42, 42));
        m_Card.SetActive(false);

        // final summary
        m_Summary = MakePanel("ResumenRecorrido", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 600));
        m_SummaryTitle = MakeText("Titulo", m_Summary.transform, 34, TextAlignmentOptions.Center); m_SummaryTitle.fontStyle = FontStyles.Bold; m_SummaryTitle.color = new Color(1f, 0.83f, 0.29f);
        Stretch(m_SummaryTitle.rectTransform, new Vector2(60, -64), new Vector2(-60, -16), true);
        m_SummarySubtitle = MakeText("Subtitulo", m_Summary.transform, 20, TextAlignmentOptions.Center);
        Stretch(m_SummarySubtitle.rectTransform, new Vector2(30, -118), new Vector2(-30, -68), true);
        var bxr = MakeButton("Cerrar", m_Summary.transform, "X", new Color(0.75f, 0.2f, 0.15f), KeepExploring);
        Place(bxr, new Vector2(1, 1), new Vector2(-12, -12), new Vector2(42, 42));

        // scrolling list
        var scroll = new GameObject("Lista", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
        scroll.transform.SetParent(m_Summary.transform, false);
        Stretch((RectTransform)scroll.transform, new Vector2(30, 86), new Vector2(-54, -126), false); // the scroll bar goes on the right
        scroll.GetComponent<Image>().color = new Color(0, 0, 0, 0.92f); // black background so the text reads well
        var content = new GameObject("Contenido", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(scroll.transform, false);
        var crt = (RectTransform)content.transform; crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1); crt.offsetMin = crt.offsetMax = Vector2.zero;
        var vl = content.GetComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(18, 18, 14, 14); vl.spacing = 14; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = scroll.GetComponent<ScrollRect>(); sr.content = crt; sr.horizontal = false; sr.scrollSensitivity = 30; sr.movementType = ScrollRect.MovementType.Clamped;
        m_List = content.transform;
        m_SummaryScroll = sr;

        m_KeepExploringButton = MakeButton("Seguir", m_Summary.transform, "Seguir recorriendo", new Color(0.25f, 0.45f, 0.6f), KeepExploring).GetComponent<Button>();
        Place((RectTransform)m_KeepExploringButton.transform, new Vector2(0.5f, 0), new Vector2(-130, 20), new Vector2(240, 50));
        var bs = m_ExitButton = MakeButton("Salir", m_Summary.transform, "Salir", new Color(0.55f, 0.2f, 0.15f), Exit);
        Place(bs, new Vector2(0.5f, 0), new Vector2(130, 20), new Vector2(240, 50));
        m_Summary.SetActive(false);

        // Guardianes visual identity (dark glass, Marcellus / Montserrat fonts)
        GuardianesTheme.ApplyTo(cgo);
        GuardianesTheme.StyleText(m_CardTitle, GuardianesTheme.FontRole.Title);
        GuardianesTheme.StyleText(m_CardSubtitle, GuardianesTheme.FontRole.Heading); m_CardSubtitle.color = GuardianesTheme.LightLavender;
        GuardianesTheme.StyleText(m_SummaryTitle, GuardianesTheme.FontRole.Title);
        GuardianesTheme.StyleText(m_SummarySubtitle, GuardianesTheme.FontRole.Body); m_SummarySubtitle.color = GuardianesTheme.LightLavender;
        GuardianesTheme.StyleText(m_CardCounter, GuardianesTheme.FontRole.Body); m_CardCounter.color = GuardianesTheme.Lavender;
        m_Blocker.GetComponent<Image>().color = new Color(0, 0, 0, 0.82f); // the map stays dark behind the summary
        m_SummaryTitle.enableAutoSizing = true; m_SummaryTitle.fontSizeMin = 22; m_SummaryTitle.fontSizeMax = 32;

        // scroll bars (many people do not know they can scroll with the mouse wheel)
        AddScrollBar(m_Card.transform, m_CardScroll, new Vector2(-42, 76), new Vector2(-26, -120));
        AddScrollBar(m_Summary.transform, m_SummaryScroll, new Vector2(-48, 86), new Vector2(-30, -126));
    }

    /// <summary>Thin vertical bar on the right of a list (lavender track, fuchsia handle): drag it or click it to scroll up and down.</summary>
    static void AddScrollBar(Transform parent, ScrollRect sr, Vector2 min, Vector2 max)
    {
        var g = new GameObject("Barra para bajar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        g.transform.SetParent(parent, false);
        // the bar is attached to the right edge (before, it stretched over the whole card and covered it in yellow)
        var gr = (RectTransform)g.transform;
        gr.anchorMin = new Vector2(1, 0); gr.anchorMax = new Vector2(1, 1); gr.pivot = new Vector2(1, 0.5f);
        gr.offsetMin = min; gr.offsetMax = max;
        var track = g.GetComponent<Image>(); track.color = new Color(GuardianesTheme.Lavender.r, GuardianesTheme.Lavender.g, GuardianesTheme.Lavender.b, 0.25f);
        g.AddComponent<ThemeIgnore>(); // keeps these colors (the theme does not restyle the bar)
        var area = new GameObject("Area", typeof(RectTransform));
        area.transform.SetParent(g.transform, false);
        var ar = (RectTransform)area.transform; ar.anchorMin = Vector2.zero; ar.anchorMax = Vector2.one; ar.offsetMin = ar.offsetMax = Vector2.zero;
        var handle = new GameObject("Mango", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(area.transform, false);
        var hr = (RectTransform)handle.transform; hr.anchorMin = Vector2.zero; hr.anchorMax = new Vector2(1, 0.3f); hr.offsetMin = hr.offsetMax = Vector2.zero;
        var img = handle.GetComponent<Image>(); img.color = GuardianesTheme.Fuchsia; // Guardianes palette: fuchsia handle
        var sb = g.GetComponent<Scrollbar>();
        sb.handleRect = hr; sb.targetGraphic = img; sb.direction = Scrollbar.Direction.BottomToTop;
        var c = sb.colors; c.normalColor = Color.white; c.highlightedColor = new Color(1.15f, 1.15f, 1.15f); c.pressedColor = new Color(0.8f, 0.8f, 0.8f); sb.colors = c;
        sr.verticalScrollbar = sb;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; // only visible when there is more text below
    }

    // ---------- scrolling with the keyboard arrows (and Page Up / Page Down) ----------
    void Update()
    {
        ScrollRect sr = m_Summary != null && m_Summary.activeInHierarchy ? m_SummaryScroll
                      : m_Card != null && m_Card.activeInHierarchy ? m_CardScroll : null;
        var k = Keyboard.current;
        if (sr == null || k == null || sr.content == null) return;
        float overflow = sr.content.rect.height - ((RectTransform)sr.transform).rect.height;
        if (overflow <= 1f) return;
        float px = 0f;
        if (k.downArrowKey.isPressed || k.sKey.isPressed) px += 700f * Time.unscaledDeltaTime;
        if (k.upArrowKey.isPressed || k.wKey.isPressed) px -= 700f * Time.unscaledDeltaTime;
        float page = ((RectTransform)sr.transform).rect.height * 0.9f;
        if (k.pageDownKey.wasPressedThisFrame) px += page;
        if (k.pageUpKey.wasPressedThisFrame) px -= page;
        if (k.homeKey.wasPressedThisFrame) { sr.verticalNormalizedPosition = 1f; return; }
        if (k.endKey.wasPressedThisFrame) { sr.verticalNormalizedPosition = 0f; return; }
        if (px != 0f) sr.verticalNormalizedPosition = Mathf.Clamp01(sr.verticalNormalizedPosition - px / overflow);
    }

    GameObject MakePanel(string objectName, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image)); g.transform.SetParent(parent, false);
        var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        g.GetComponent<Image>().color = new Color(0.2f, 0.12f, 0.06f, 0.95f);
        var o = g.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(3, -3);
        return g;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }

    /// <summary>Stretches the rect inside its parent with margins. top=true: only a strip attached to the top (y offsets relative to the upper edge).</summary>
    static void Stretch(RectTransform r, Vector2 min, Vector2 max, bool top)
    {
        r.anchorMin = top ? new Vector2(0, 1) : Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = min; r.offsetMax = max;
    }

    TMP_Text MakeText(string objectName, Transform parent, float size, TextAlignmentOptions align)
    {
        var g = new GameObject(objectName, typeof(RectTransform)); g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (_font != null) t.font = _font;
        t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    RectTransform MakeButton(string objectName, Transform parent, string text, Color color, UnityEngine.Events.UnityAction action)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(action);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = MakeText("Texto", g.transform, 20, TextAlignmentOptions.Center); t.fontStyle = FontStyles.Bold; t.text = text;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
        return (RectTransform)g.transform;
    }
}
