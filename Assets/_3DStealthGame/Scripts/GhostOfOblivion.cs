using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// The Ghost of Oblivion (Fantasma del Olvido) wants everyone to forget the Carnaval de Negros y Blancos.
/// - On the map: it introduces itself when the tour starts and appears again after visiting certain sectors.
/// - In Guardianes_reina: it appears when certain pieces are collected.
/// Each time it asks a question about the carnival: the player cannot go on until answering correctly
/// (with a wrong answer, the ghost tells the right one and asks another question).
/// </summary>
public class GhostOfOblivion : MonoBehaviour
{
    public enum GameScene { Mapa, Reina }

    [System.Serializable]
    public class Question
    {
        [FormerlySerializedAs("texto")] [TextArea(1, 3)] public string text;
        [FormerlySerializedAs("opciones")] public string[] options = new string[3];
        [Tooltip("Index (0, 1 or 2) of the correct option.")]
        [FormerlySerializedAs("correcta")] public int correct;
    }

    [Header("Where it is")]
    [FormerlySerializedAs("escena")] public GameScene scene = GameScene.Mapa;
    [Tooltip("Map: appears after visiting these numbers of sectors. Queen: after collecting these numbers of pieces.")]
    [FormerlySerializedAs("aparecerEn")] public int[] appearAt = { 2, 4, 6 };

    [Header("References")]
    [Tooltip("Ghost prefab.")]
    [FormerlySerializedAs("prefabFantasma")] public GameObject ghostPrefab;
    [FormerlySerializedAs("jugador")] public Transform player;

    [Tooltip("How tall the ghost looks (fraction of the screen height).")]
    [FormerlySerializedAs("alturaEnPantalla")] [Range(0.2f, 0.8f)] public float screenHeight = 0.42f;
    [Tooltip("Where the ghost appears on the screen (0,0 bottom left; 1,1 top right).")]
    [FormerlySerializedAs("posicionEnPantalla")] public Vector2 screenPosition = new Vector2(0.1f, 0.55f);
    [FormerlySerializedAs("fuente")] public TMP_FontAsset font;

    [Header("Messages")]
    [FormerlySerializedAs("presentacion")] [TextArea(2, 5)] public string introduction = "¡Buuu! Soy el <b>Fantasma del Olvido</b>. ¡No voy a permitir que avances! El carnaval no es importante... quiero que todos lo olviden. Si quieres seguir tu recorrido, tendrás que demostrarme que lo recuerdas.";
    [FormerlySerializedAs("antesDePreguntar")] [TextArea(2, 5)] public string beforeAsking = "¡Otra vez yo, el Fantasma del Olvido! Voy a detener tu avance... a menos que respondas bien:";
    [FormerlySerializedAs("alAcertar")] [TextArea(2, 5)] public string onCorrect = "¡No puede ser! Todavía recuerdas el carnaval. Puedes avanzar... pero volveré.";
    [FormerlySerializedAs("alFallar")] [TextArea(2, 5)] public string onWrong = "¡Ja, ja! Te equivocaste: la respuesta era «{0}». No avanzarás hasta que respondas bien. Escucha otra:";

    [Tooltip("After the first time, the ghost uses one of these short lines (they rotate).")]
    [FormerlySerializedAs("avisosCortos")] [TextArea(2, 4)] public string[] shortWarnings =
    {
        "Soy el <b>Fantasma del Olvido</b> y voy a detener tu recorrido si no contestas bien:",
        "¡Otra vez yo, el <b>Fantasma del Olvido</b>! Si no contestas bien, tu recorrido se detiene aquí:",
        "¡Buuu! El <b>Fantasma del Olvido</b> no se rinde. Contesta bien o no podrás seguir:",
    };

    // It has a different name than before ("preguntas") so the scenes use these new questions
    // and not the ones they had saved (one of them said the Carnavalito was on January 3).
    [Header("Questions about the carnival")]
    [FormerlySerializedAs("preguntasCarnaval")] public List<Question> carnivalQuestions = new List<Question>
    {
        new Question { text = "¿En qué ciudad se celebra el Carnaval de Negros y Blancos?", options = new[] { "Cali", "Pasto", "Medellín" }, correct = 1 },
        new Question { text = "¿Qué organización declaró el Carnaval de Negros y Blancos Patrimonio Cultural Inmaterial de la Humanidad?", options = new[] { "La UNESCO", "La FIFA", "La NASA" }, correct = 0 },
        new Question { text = "¿Qué se celebra el 28 de diciembre en la Calle del Colorado?", options = new[] { "Arcoíris en el Asfalto", "El Desfile Magno", "La llegada de la Familia Castañeda" }, correct = 0 },
        new Question { text = "En Arcoíris en el Asfalto, ¿con qué convierten las calles en lienzos?", options = new[] { "Con tizas de colores", "Con talco", "Con barro" }, correct = 0 },
        new Question { text = "¿Qué día es el Desfile de Años Viejos?", options = new[] { "El 31 de diciembre", "El 15 de agosto", "El 1 de mayo" }, correct = 0 },
        new Question { text = "¿Qué día es el Carnavalito, el carnaval de los niños?", options = new[] { "El 2 de enero", "El 31 de diciembre", "El 6 de enero" }, correct = 0 },
        new Question { text = "¿Qué se celebra el 3 de enero?", options = new[] { "El Canto a la Tierra", "El Día de Blancos", "El Desfile de Años Viejos" }, correct = 0 },
        new Question { text = "¿Quiénes llegan al carnaval el 4 de enero?", options = new[] { "Los Reyes Magos", "La Familia Castañeda", "Los piratas" }, correct = 1 },
        new Question { text = "¿Qué se celebra el 5 de enero?", options = new[] { "El Día de Blancos", "El Desfile de Años Viejos", "El Día de Negros" }, correct = 2 },
        new Question { text = "¿Qué día se celebra el Desfile Magno con las carrozas monumentales?", options = new[] { "El 3 de enero", "El 6 de enero", "El 20 de julio" }, correct = 1 },
        new Question { text = "El 6 de enero, Día de Blancos, ¿con qué se pinta la gente?", options = new[] { "Con talco", "Con barro", "Con pintura verde" }, correct = 0 },
        new Question { text = "En nuestro recorrido, ¿dónde termina la Senda del Carnaval?", options = new[] { "En el Estadio Libertad", "En el Parque Nariño", "En la Calle del Colorado" }, correct = 0 },
        new Question { text = "¿Qué arte de Nariño se conserva en la Casona Taminango?", options = new[] { "El barniz de Pasto o mopa-mopa", "La cerámica china", "El vidrio soplado" }, correct = 0 },
        new Question { text = "¿Dónde se elige y corona a la Reina del Carnaval?", options = new[] { "En la Concha Acústica Agustín Agualongo", "En el Estadio Libertad", "En la Casona Taminango" }, correct = 0 },
        new Question { text = "¿Cómo se llamaba antes el Parque Nariño?", options = new[] { "Plaza de la Constitución", "Plaza de Bolívar", "Plaza del Sol" }, correct = 0 },
        new Question { text = "¿Qué lugar guarda la memoria del carnaval con años viejos, mascarones y carrozas?", options = new[] { "El Museo del Carnaval", "El Estadio Libertad", "El INEM" }, correct = 0 },
        new Question { text = "¿Quiénes construyen las carrozas del carnaval?", options = new[] { "Los artesanos del carnaval", "Robots", "Nadie, se compran hechas" }, correct = 0 },
        new Question { text = "¿En qué país está Pasto, la ciudad del Carnaval de Negros y Blancos?", options = new[] { "Perú", "Ecuador", "Colombia" }, correct = 2 },
    };

    GameObject m_Ghost;
    float m_GhostHeight = 1f;
    GameObject m_Panel, m_Blocker;
    TMP_Text m_Text;
    readonly List<Button> m_Buttons = new List<Button>();
    Button m_OkButton;
    int m_Answer = -1;
    bool m_Busy;
    readonly List<int> m_Pending = new List<int>();
    readonly HashSet<int> m_UsedQueen = new HashSet<int>();
    TourSummary m_Summary;
    PieceCounter m_Counter;
    float m_TimeScaleBefore = 1f;

    public bool IsBusy => m_Busy;

    void Start()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; }
        if (font == null) font = TMP_Settings.defaultFontAsset;
        CreateGhost();
        BuildUI();

        if (scene == GameScene.Mapa)
        {
            m_Summary = FindAnyObjectByType<TourSummary>();
            if (m_Summary != null) m_Summary.CardClosed += OnCardClosed;
            if (!MapTour.GhostIntroduced) StartCoroutine(IntroduceItself());
        }
        else
        {
            m_Counter = PieceCounter.Instance != null ? PieceCounter.Instance : FindAnyObjectByType<PieceCounter>();
            if (m_Counter != null) m_Counter.PieceCollected += OnPieceCollected;
        }
    }

    void OnDestroy()
    {
        if (m_Summary != null) m_Summary.CardClosed -= OnCardClosed;
        if (m_Counter != null) m_Counter.PieceCollected -= OnPieceCollected;
        if (m_Busy) Time.timeScale = 1f;
    }

    // ---------- when it appears ----------
    void OnCardClosed(MapDestination sector, int visited)
    {
        if (m_Busy) return;
        foreach (int n in appearAt)
        {
            if (visited >= n && !MapTour.GhostAppearances.Contains(n))
            {
                MapTour.GhostAppearances.Add(n);
                StartCoroutine(Challenge(null));
                return;
            }
        }
    }

    void OnPieceCollected(int collected)
    {
        if (m_Busy) return;
        foreach (int n in appearAt)
        {
            if (collected >= n && !m_UsedQueen.Contains(n))
            {
                m_UsedQueen.Add(n);
                StartCoroutine(Challenge(null));
                return;
            }
        }
    }

    // ---------- what it does ----------
    IEnumerator IntroduceItself()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        while (m_Busy || MapWelcome.IsOpen) yield return null;
        yield return new WaitForSecondsRealtime(0.4f);
        MapTour.GhostIntroduced = true;
        Begin();
        yield return Show(introduction, null, "¡No me rendiré!");
        Finish();
    }

    /// <summary>Appears and asks until the player answers correctly.</summary>
    public IEnumerator Challenge(string message)
    {
        Begin();
        string intro = string.IsNullOrEmpty(message) ? Greeting() : message;
        while (true)
        {
            var q = NextQuestion();
            yield return Show(intro + "\n\n<b>" + q.text + "</b>", q.options, null);
            if (m_Answer == q.correct) break;
            string right = q.correct >= 0 && q.correct < q.options.Length ? q.options[q.correct] : "";
            intro = string.Format(onWrong, right);
        }
        yield return Show(onCorrect, null, "¡Seguir!");
        Finish();
    }

    /// <summary>
    /// The first time it appears in the game it introduces itself fully; afterwards it only says a short line.
    /// </summary>
    string Greeting()
    {
        if (!MapTour.GhostIntroduced)
        {
            MapTour.GhostIntroduced = true;
            return introduction + "\n\nResponde bien para seguir:";
        }
        if (shortWarnings == null || shortWarnings.Length == 0) return beforeAsking;
        string line = shortWarnings[s_NextWarning % shortWarnings.Length];
        s_NextWarning++;
        return line;
    }

    static int s_NextWarning;

    Question NextQuestion()
    {
        if (m_Pending.Count == 0) for (int i = 0; i < carnivalQuestions.Count; i++) m_Pending.Add(i);
        int idx = m_Pending[Random.Range(0, m_Pending.Count)];
        m_Pending.Remove(idx);
        return carnivalQuestions[idx];
    }

    void Begin()
    {
        m_Busy = true;
        m_TimeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        ShowGhost();
        m_Blocker.SetActive(true);
    }

    void Finish()
    {
        m_Panel.SetActive(false);
        m_Blocker.SetActive(false);
        if (m_Ghost != null) m_Ghost.SetActive(false);
        Time.timeScale = m_TimeScaleBefore;
        m_Busy = false;
    }

    IEnumerator Show(string text, string[] options, string okText)
    {
        m_Answer = -1;
        m_Text.text = text;
        for (int i = 0; i < m_Buttons.Count; i++)
        {
            bool has = options != null && i < options.Length;
            m_Buttons[i].gameObject.SetActive(has);
            if (has) m_Buttons[i].GetComponentInChildren<TMP_Text>().text = options[i];
        }
        m_OkButton.gameObject.SetActive(okText != null);
        if (okText != null) m_OkButton.GetComponentInChildren<TMP_Text>().text = okText;
        m_Panel.SetActive(true);
        while (m_Answer < 0) yield return null;
    }

    // ---------- the 3D ghost ----------
    void CreateGhost()
    {
        if (ghostPrefab == null) return;
        m_Ghost = Instantiate(ghostPrefab);
        m_Ghost.name = "Fantasma del Olvido";
        foreach (var c in m_Ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var rb in m_Ghost.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var an in m_Ghost.GetComponentsInChildren<Animator>()) an.updateMode = AnimatorUpdateMode.UnscaledTime;
        foreach (var smr in m_Ghost.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;

        m_GhostHeight = Mathf.Max(0.1f, HeightOf(m_Ghost.transform));

        var light = new GameObject("Luz").AddComponent<Light>();
        light.transform.SetParent(m_Ghost.transform, false);
        light.transform.position = m_Ghost.transform.position + Vector3.up * m_GhostHeight * 0.6f;
        light.type = LightType.Point; light.color = new Color(0.65f, 0.55f, 1f); light.range = m_GhostHeight * 2.5f; light.intensity = 2.5f;
        m_Ghost.SetActive(false);
    }

    static float HeightOf(Transform t)
    {
        if (t == null) return 0f;
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return 0f;
        var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    void ShowGhost()
    {
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (m_Ghost == null || player == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        m_Ghost.SetActive(true);
        StartCoroutine(Float(cam));
    }

    /// <summary>The ghost stands in front of the camera, to the left of the panel, so it is always visible (also on the map, which is very big).</summary>
    IEnumerator Float(Camera cam)
    {
        var t = m_Ghost.transform; float start = Time.unscaledTime;
        float d = player != null ? Vector3.Distance(cam.transform.position, player.position) * 0.35f : 10f;
        d = Mathf.Max(d, cam.nearClipPlane * 5f);
        float height = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * screenHeight;
        t.localScale *= height / m_GhostHeight;
        m_GhostHeight = height;
        var light = m_Ghost.GetComponentInChildren<Light>(); if (light != null) light.range = height * 2.5f;
        while (m_Ghost.activeSelf)
        {
            float e = Time.unscaledTime - start;
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(e / 0.7f), 3f);
            var center = cam.ViewportToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, d));
            var up = cam.transform.up;
            t.rotation = Quaternion.LookRotation(-cam.transform.forward, up);
            t.position = center - up * height * 0.5f - up * height * (1f - rise) + up * Mathf.Sin(e * 2.5f) * height * 0.04f;
            yield return null;
        }
    }

    // ---------- UI ----------
    void BuildUI()
    {
        var cgo = new GameObject("UI Fantasma del Olvido", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        m_Blocker = new GameObject("Bloqueo", typeof(RectTransform), typeof(Image)); m_Blocker.transform.SetParent(cgo.transform, false);
        var br = (RectTransform)m_Blocker.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
        m_Blocker.GetComponent<Image>().color = new Color(0.05f, 0f, 0.15f, 0.25f);
        m_Blocker.SetActive(false);

        m_Panel = new GameObject("PanelFantasma", typeof(RectTransform), typeof(Image)); m_Panel.transform.SetParent(cgo.transform, false);
        var pr = (RectTransform)m_Panel.transform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f); pr.anchoredPosition = new Vector2(0, 24); pr.sizeDelta = new Vector2(820, 250);
        m_Panel.GetComponent<Image>().color = new Color(0.13f, 0.08f, 0.26f, 0.96f);
        var o = m_Panel.AddComponent<Outline>(); o.effectColor = new Color(0.75f, 0.65f, 1f); o.effectDistance = new Vector2(3, -3);

        var title = MakeText("Titulo", m_Panel.transform, 24, TextAlignmentOptions.Left);
        title.text = "FANTASMA DEL OLVIDO"; title.fontStyle = FontStyles.Bold; title.color = new Color(0.8f, 0.72f, 1f);
        var tr = title.rectTransform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1); tr.anchoredPosition = new Vector2(0, -12); tr.sizeDelta = new Vector2(-48, 32);

        m_Text = MakeText("Texto", m_Panel.transform, 20, TextAlignmentOptions.TopLeft);
        var xr = m_Text.rectTransform; xr.anchorMin = Vector2.zero; xr.anchorMax = Vector2.one; xr.offsetMin = new Vector2(24, 72); xr.offsetMax = new Vector2(-24, -48);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var b = MakeButton("Opcion" + (i + 1), m_Panel.transform, new Color(0.35f, 0.25f, 0.6f));
            var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(252, 52); r.anchoredPosition = new Vector2((i - 1) * 264, 14);
            b.onClick.AddListener(() => m_Answer = index);
            m_Buttons.Add(b);
        }
        m_OkButton = MakeButton("Continuar", m_Panel.transform, new Color(0.25f, 0.55f, 0.3f));
        var or = (RectTransform)m_OkButton.transform; or.anchorMin = or.anchorMax = or.pivot = new Vector2(0.5f, 0f); or.sizeDelta = new Vector2(260, 52); or.anchoredPosition = new Vector2(0, 14);
        m_OkButton.onClick.AddListener(() => m_Answer = 99);
        m_Panel.SetActive(false);
        ApplyGuardianesStyle(cgo);
    }

    /// <summary>Guardianes visual identity; answers are not upper-case so they fit.</summary>
    void ApplyGuardianesStyle(GameObject root)
    {
        GuardianesTheme.ApplyTo(root);
        foreach (var b in m_Buttons)
        {
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t == null) continue;
            t.fontStyle &= ~FontStyles.UpperCase; t.characterSpacing = 0f;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
        }
        var title = m_Panel.transform.Find("Titulo")?.GetComponent<TMP_Text>();
        if (title != null) { GuardianesTheme.StyleText(title, GuardianesTheme.FontRole.Heading); title.color = GuardianesTheme.LightLavender; title.characterSpacing = 8f; }
    }

    TMP_Text MakeText(string objectName, Transform parent, float size, TextAlignmentOptions align)
    {
        var g = new GameObject(objectName, typeof(RectTransform)); g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
        t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    Button MakeButton(string objectName, Transform parent, Color color)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img;
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = MakeText("Texto", g.transform, 18, TextAlignmentOptions.Center);
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(8, 4); r.offsetMax = new Vector2(-8, -4);
        return b;
    }
}
