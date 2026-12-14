using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Año Viejo ghost: at the start it warns that there is a time limit. If time runs out before
/// assembling the Año Viejo, it appears next to the player and asks a question: a right answer gives more time;
/// a wrong answer restarts the game.
/// </summary>
public class GhostQuestions : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        [FormerlySerializedAs("texto")] [TextArea(1, 3)] public string text;
        [FormerlySerializedAs("opciones")] public string[] options = new string[3];
        [Tooltip("Index (0, 1 or 2) of the correct option.")]
        [FormerlySerializedAs("correcta")] public int correct;
    }

    [Header("Time")]
    [Tooltip("Seconds the player has before the ghost appears.")]
    [FormerlySerializedAs("tiempoLimite")] public float timeLimit = 150f;
    [Tooltip("Seconds gained with a right answer.")]
    [FormerlySerializedAs("tiempoExtra")] public float extraTime = 60f;

    [Header("Ghost")]
    [Tooltip("Ghost model in the scene (starts hidden).")]
    [FormerlySerializedAs("fantasma")] public GameObject ghost;
    [FormerlySerializedAs("jugador")] public Transform player;
    [Tooltip("Instructions panel: the ghost's warning waits until the player closes it.")]
    [FormerlySerializedAs("panelInstrucciones")] public GameObject instructionsPanel;
    [FormerlySerializedAs("fuente")] public TMP_FontAsset font;

    [Header("Messages")]
    [FormerlySerializedAs("mensajeAviso")] [TextArea(2, 4)] public string warningMessage = "¡Buuu! Soy el fantasma del Año Viejo. Si no armas el Año Viejo antes de que se acabe el tiempo, volveré con una pregunta. Si aciertas, sigues jugando. Si fallas... ¡empiezas de nuevo!";
    [FormerlySerializedAs("mensajeTiempo")] [TextArea(2, 4)] public string timeUpMessage = "¡Se acabó el tiempo! Responde bien mi pregunta para seguir jugando:";
    [FormerlySerializedAs("mensajeCorrecto")] [TextArea(2, 4)] public string correctMessage = "¡Correcto! Te doy {0} segundos más. ¡Apúrate!";
    [FormerlySerializedAs("mensajeIncorrecto")] [TextArea(2, 4)] public string wrongMessage = "¡Incorrecto! La respuesta era: {0}. Vas a empezar de nuevo...";

    [Header("Questions")]
    [FormerlySerializedAs("preguntas")] public List<Question> questions = new List<Question>
    {
        new Question { text = "¿Qué día se quema el Año Viejo?", options = new[] { "El 24 de diciembre", "El 31 de diciembre", "El 6 de enero" }, correct = 1 },
        new Question { text = "¿A qué hora se quema el Año Viejo?", options = new[] { "A la medianoche", "Al mediodía", "Al amanecer" }, correct = 0 },
        new Question { text = "¿Con qué se rellena el Año Viejo?", options = new[] { "Con agua", "Con piedras", "Con aserrín y papel" }, correct = 2 },
        new Question { text = "¿Qué ropa se le pone al Año Viejo?", options = new[] { "Ropa vieja y usada", "Ropa nueva de tienda", "Ninguna" }, correct = 0 },
        new Question { text = "¿Qué significa quemar el Año Viejo?", options = new[] { "Celebrar un cumpleaños", "Despedir lo malo del año que termina", "Empezar la Navidad" }, correct = 1 },
    };

    float m_Remaining;
    bool m_Counting;
    bool m_InDialogue;
    readonly List<int> m_Pending = new List<int>();

    // UI created at runtime
    TMP_Text m_TimerText;
    GameObject m_Panel;
    TMP_Text m_PanelText;
    readonly List<Button> m_Buttons = new List<Button>();
    Button m_OkButton;
    int m_Answer = -1;

    void Start()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; }
        if (ghost != null) ghost.SetActive(false);
        BuildUI();
        m_Remaining = timeLimit;
        UpdateTimer();
        StartCoroutine(Warning());
    }

    void OnDestroy() => Time.timeScale = 1f;

    void Update()
    {
        if (GameManager.instance != null && GameManager.instance.HasWon) { m_Counting = false; if (m_TimerText != null) m_TimerText.gameObject.SetActive(false); return; }
        if (!m_Counting || m_InDialogue) return;
        m_Remaining -= Time.deltaTime;
        UpdateTimer();
        if (m_Remaining <= 0f) StartCoroutine(Ask());
    }

    void UpdateTimer()
    {
        if (m_TimerText == null) return;
        int s = Mathf.Max(0, Mathf.CeilToInt(m_Remaining));
        m_TimerText.text = $"El fantasma llega en {s / 60}:{s % 60:00}";
        m_TimerText.color = s <= 20 ? GuardianesTheme.Fuchsia : GuardianesTheme.LightLavender;
    }

    IEnumerator Warning()
    {
        // waits until the player closes the instructions
        while (instructionsPanel != null && instructionsPanel.activeInHierarchy) yield return null;
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Dialogue(warningMessage, null, "¡Entendido!");
        m_Counting = true;
    }

    IEnumerator Ask()
    {
        m_InDialogue = true;
        if (m_Pending.Count == 0) for (int i = 0; i < questions.Count; i++) m_Pending.Add(i);
        int idx = m_Pending[Random.Range(0, m_Pending.Count)];
        m_Pending.Remove(idx);
        var q = questions[idx];

        yield return Dialogue(timeUpMessage + "\n\n<b>" + q.text + "</b>", q.options, null);
        if (m_Answer == q.correct)
        {
            m_Remaining = extraTime;
            UpdateTimer();
            yield return Dialogue(string.Format(correctMessage, Mathf.RoundToInt(extraTime)), null, "¡Seguir!");
            m_InDialogue = false;
        }
        else
        {
            string right = q.correct >= 0 && q.correct < q.options.Length ? q.options[q.correct] : "";
            ShowPanel(string.Format(wrongMessage, right), null, null);
            yield return new WaitForSecondsRealtime(3.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    /// <summary>Pauses the game, makes the ghost appear and waits for an answer or the continue button.</summary>
    IEnumerator Dialogue(string text, string[] options, string okText)
    {
        Time.timeScale = 0f;
        ShowGhost(true);
        m_Answer = -1;
        ShowPanel(text, options, okText);
        while (m_Answer < 0) yield return null;
        // an answer to a question is returned as it is (in m_Answer)
        if (okText != null)
        {
            m_Panel.SetActive(false);
            ShowGhost(false);
            Time.timeScale = 1f;
        }
    }

    void ShowPanel(string text, string[] options, string okText)
    {
        m_Panel.SetActive(true);
        m_Panel.transform.SetAsLastSibling();
        m_PanelText.text = text;
        for (int i = 0; i < m_Buttons.Count; i++)
        {
            bool has = options != null && i < options.Length;
            m_Buttons[i].gameObject.SetActive(has);
            if (has) m_Buttons[i].GetComponentInChildren<TMP_Text>().text = options[i];
        }
        m_OkButton.gameObject.SetActive(okText != null);
        if (okText != null) m_OkButton.GetComponentInChildren<TMP_Text>().text = okText;
    }

    void ShowGhost(bool show)
    {
        if (ghost == null) return;
        if (!show) { ghost.SetActive(false); return; }
        if (player != null)
        {
            var cam = Camera.main != null ? Camera.main.transform : null;
            Vector3 towardsCam = cam != null ? Vector3.ProjectOnPlane(cam.position - player.position, Vector3.up).normalized : Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, towardsCam);
            Vector3 pos = player.position - towardsCam * 1.2f + side * 2.2f; // to one side and a little behind, so it shows above the panel
            pos.y = player.position.y - 0.9f;
            ghost.transform.position = pos;
            if (cam != null) ghost.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.position - pos, Vector3.up));
        }
        ghost.SetActive(true);
        StartCoroutine(Float());
    }

    IEnumerator Float()
    {
        var t = ghost.transform; float baseY = t.position.y; float start = Time.unscaledTime;
        while (ghost.activeSelf)
        {
            float e = Time.unscaledTime - start;
            float rise = Mathf.Clamp01(e / 0.6f); // rises from the ground
            t.position = new Vector3(t.position.x, baseY + rise * 0.9f + Mathf.Sin(e * 2.5f) * 0.12f, t.position.z);
            yield return null;
        }
    }

    // ---------- UI ----------
    void BuildUI()
    {
        var canvas = GameManager.instance != null && GameManager.instance.scoreText != null ? GameManager.instance.scoreText.canvas.transform : FindAnyObjectByType<Canvas>().transform;
        if (font == null && GameManager.instance != null && GameManager.instance.scoreText != null) font = GameManager.instance.scoreText.font;

        m_TimerText = MakeText("RelojFantasma", canvas, 26, TextAlignmentOptions.Center);
        var rr = (RectTransform)m_TimerText.transform; rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0.5f, 1f); rr.anchoredPosition = new Vector2(0, -22); rr.sizeDelta = new Vector2(420, 40);
        m_TimerText.fontStyle = FontStyles.Bold;

        m_Panel = new GameObject("PanelFantasma", typeof(RectTransform), typeof(Image)); m_Panel.layer = 5;
        m_Panel.transform.SetParent(canvas, false);
        var pr = (RectTransform)m_Panel.transform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0f); pr.anchoredPosition = new Vector2(0, 30); pr.sizeDelta = new Vector2(760, 235);
        m_Panel.GetComponent<Image>().color = new Color(0.16f, 0.1f, 0.3f, 0.95f);
        var border = m_Panel.AddComponent<Outline>(); border.effectColor = new Color(0.75f, 0.65f, 1f); border.effectDistance = new Vector2(3, -3);

        var title = MakeText("Titulo", m_Panel.transform, 24, TextAlignmentOptions.Left); title.text = "FANTASMA DEL AÑO VIEJO"; title.fontStyle = FontStyles.Bold; title.color = new Color(0.8f, 0.72f, 1f);
        var tr = (RectTransform)title.transform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0.5f, 1); tr.anchoredPosition = new Vector2(0, -12); tr.sizeDelta = new Vector2(-48, 32);

        m_PanelText = MakeText("Texto", m_Panel.transform, 21, TextAlignmentOptions.TopLeft);
        var xr = (RectTransform)m_PanelText.transform; xr.anchorMin = new Vector2(0, 0); xr.anchorMax = new Vector2(1, 1); xr.offsetMin = new Vector2(24, 70); xr.offsetMax = new Vector2(-24, -48);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var b = MakeButton("Opcion" + (i + 1), m_Panel.transform, new Color(0.35f, 0.25f, 0.6f));
            var br = (RectTransform)b.transform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0f);
            br.sizeDelta = new Vector2(232, 50); br.anchoredPosition = new Vector2((i - 1) * 244, 14);
            b.onClick.AddListener(() => m_Answer = index);
            m_Buttons.Add(b);
        }
        m_OkButton = MakeButton("Continuar", m_Panel.transform, new Color(0.25f, 0.55f, 0.3f));
        var or = (RectTransform)m_OkButton.transform; or.anchorMin = or.anchorMax = or.pivot = new Vector2(0.5f, 0f); or.sizeDelta = new Vector2(240, 50); or.anchoredPosition = new Vector2(0, 14);
        m_OkButton.onClick.AddListener(() => m_Answer = 99);
        m_Panel.SetActive(false);
        ApplyGuardianesStyle();
    }

    /// <summary>Guardianes visual identity; answers are not upper-case so they fit.</summary>
    void ApplyGuardianesStyle()
    {
        GuardianesTheme.ApplyTo(m_Panel);
        foreach (var b in m_Buttons)
        {
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t == null) continue;
            t.fontStyle &= ~FontStyles.UpperCase; t.characterSpacing = 0f;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
        }
        var title = m_Panel.transform.Find("Titulo")?.GetComponent<TMP_Text>();
        if (title != null) { GuardianesTheme.StyleText(title, GuardianesTheme.FontRole.Heading); title.color = GuardianesTheme.LightLavender; title.characterSpacing = 8f; }
        GuardianesTheme.StyleText(m_TimerText, GuardianesTheme.FontRole.Heading);
        GuardianesTheme.AddOutline(m_TimerText);
    }

    TMP_Text MakeText(string objectName, Transform parent, float size, TextAlignmentOptions align)
    {
        var g = new GameObject(objectName, typeof(RectTransform)); g.layer = 5; g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
        t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    Button MakeButton(string objectName, Transform parent, Color color)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); g.layer = 5; g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img;
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var t = MakeText("Texto", g.transform, 19, TextAlignmentOptions.Center);
        var r = (RectTransform)t.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(8, 4); r.offsetMax = new Vector2(-8, -4);
        return b;
    }

    /// <summary>For testing: makes the time run out now.</summary>
    public void EndTimeNow() => m_Remaining = 0.01f;
    public bool InDialogue => m_InDialogue || (m_Panel != null && m_Panel.activeSelf);
}
