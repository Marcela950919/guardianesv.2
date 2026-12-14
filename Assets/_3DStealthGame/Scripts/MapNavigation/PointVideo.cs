using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Video of each map point. When arriving at a point its video plays full screen,
/// with the buttons "Saltar video" (skip video) and "Salir" (exit).
/// - Saltar video (or when the video ends): continues with what comes next (the sector card or the mini-game).
/// - Salir: leaves the game and goes back to the start, where the Play button is.
/// - The Esc key closes the video and stays on the map, without opening the mini-game.
///
/// It does not need to be placed in the scene: it creates itself. The videos are in Assets/Resources/Videos.
/// To change a video, add this component to the map scene and fill the "Videos" list.
/// </summary>
public class PointVideo : MonoBehaviour
{
    [Serializable]
    public class SectorVideo
    {
        [Tooltip("Name of the point on the map (Display Name or title), for example Colorado or Concha Acústica.")]
        public string sector;
        public VideoClip video;
    }

    [Tooltip("Video of each point. Points not listed here use the videos in Resources/Videos.")]
    public List<SectorVideo> videos = new List<SectorVideo>();
    [Tooltip("Font of the texts. If empty, the default TextMesh Pro font is used.")]
    [FormerlySerializedAs("fuente")] public TMP_FontAsset font;

    /// <summary>Video of each point (in order from December 28 to January 6).</summary>
    static readonly Dictionary<string, string> s_Defaults = new Dictionary<string, string>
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

    /// <summary>Points whose video cannot be skipped.</summary>
    static readonly HashSet<string> s_NoSkip = new HashSet<string> { "conchaacustica" };

    /// <summary>Final video of the Concha Acústica (after the Queen game).</summary>
    public const string FinalShellVideo = "Videos/concha2";

    static PointVideo s_Instance;

    /// <summary>A video is on screen.</summary>
    public static bool IsPlaying => s_Instance != null && s_Instance.m_Active;

    VideoPlayer m_Player;
    RenderTexture m_Texture;
    GameObject m_Screen;
    RawImage m_Image;
    AspectRatioFitter m_AspectFitter;
    TMP_Text m_Title;
    GameObject m_SkipButton;
    bool m_Active;
    bool m_KeepScreen;
    MapDestination m_Sector;
    readonly List<Action> m_OnFinish = new List<Action>();
    readonly List<Action> m_OnBack = new List<Action>();
    readonly List<AudioSource> m_Paused = new List<AudioSource>();

    // ---------- For other scripts ----------

    /// <summary>
    /// Plays the point's video, if it has one. Returns false if the point has no video
    /// (then the caller continues as usual). If the video is already playing for that point,
    /// it only adds what to do when it finishes or when going back.
    /// </summary>
    public static bool Play(MapDestination sector, Action onFinish, Action onBack = null)
    {
        if (sector == null) return false;
        if (s_Instance == null)
        {
            s_Instance = FindAnyObjectByType<PointVideo>();
            if (s_Instance == null) s_Instance = new GameObject("VideoPunto").AddComponent<PointVideo>();
        }
        return s_Instance.Begin(sector, onFinish, onBack);
    }

    /// <summary>
    /// Call it inside the on-finish action when what follows is loading another scene:
    /// the video screen stays up (without showing the map) until the new scene appears.
    /// </summary>
    public static void KeepScreen()
    {
        if (s_Instance != null) s_Instance.m_KeepScreen = true;
    }

    /// <summary>Finds the video of a point: first in the Inspector list, then in Resources/Videos.</summary>
    public VideoClip VideoFor(MapDestination sector)
    {
        var keys = new[] { Normalize(sector.DisplayName), Normalize(sector.Title), Normalize(sector.name) };
        foreach (var v in videos)
        {
            if (v == null || v.video == null) continue;
            string k = Normalize(v.sector);
            foreach (var c in keys) if (c.Length > 0 && c == k) return v.video;
        }
        foreach (var c in keys)
            if (s_Defaults.TryGetValue(c, out var path)) return Resources.Load<VideoClip>(path);
        return null;
    }

    // ---------- Playback ----------

    void Awake()
    {
        if (s_Instance != null && s_Instance != this) { Destroy(gameObject); return; }
        s_Instance = this;
    }

    void OnDestroy()
    {
        if (s_Instance == this) s_Instance = null;
        if (m_Texture != null) m_Texture.Release();
    }

    /// <summary>The Resources path of a point's video (used by the web version).</summary>
    string ResourceFor(MapDestination sector)
    {
        foreach (var c in new[] { Normalize(sector.DisplayName), Normalize(sector.Title), Normalize(sector.name) })
            if (s_Defaults.TryGetValue(c, out var path)) return path;
        return null;
    }

    bool Begin(MapDestination sector, Action onFinish, Action onBack)
    {
        if (m_Active && m_Sector == sector)
        {
            if (onFinish != null) m_OnFinish.Add(onFinish);
            if (onBack != null) m_OnBack.Add(onBack);
            return true;
        }

        var clip = VideoFor(sector);
        string resource = WebVideo.IsActive ? ResourceFor(sector) : null;
        if (clip == null && resource == null) return false;
        if (m_Active) Close();

        if (m_Screen == null) BuildUI();
        m_Sector = sector;
        m_OnFinish.Clear(); m_OnBack.Clear();
        if (onFinish != null) m_OnFinish.Add(onFinish);
        if (onBack != null) m_OnBack.Add(onBack);

        if (m_Texture != null) { m_Texture.Release(); Destroy(m_Texture); }
        int width = clip != null ? (int)clip.width : 1280, height = clip != null ? (int)clip.height : 720;
        m_Texture = new RenderTexture(Mathf.Max(16, width), Mathf.Max(16, height), 0);
        m_Image.texture = m_Texture;
        m_AspectFitter.aspectRatio = height > 0 ? (float)width / height : 16f / 9f;
        m_Title.text = sector.Title;
        bool noSkip = false;
        foreach (var c in new[] { Normalize(sector.DisplayName), Normalize(sector.Title), Normalize(sector.name) })
            if (s_NoSkip.Contains(c)) noSkip = true;
        if (m_SkipButton != null) m_SkipButton.SetActive(!noSkip);

        PrepareAudio(m_Player, clip);
        m_Player.targetTexture = m_Texture;
        if (!WebVideo.UseResource(m_Player, resource))
        {
            m_Player.source = VideoSource.VideoClip;
            m_Player.clip = clip;
        }
        m_Player.isLooping = false;
        m_Player.Play();

        PauseOtherSounds();
        var row = m_Screen.transform.Find("Botones");
        if (row != null) row.gameObject.SetActive(true);
        m_Screen.SetActive(true);
        m_Active = true;
        return true;
    }

    void Update()
    {
        if (m_Active && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) GoBack();
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        if (!m_Active) return;
        // watched to the end: this point's information is saved for the summary
        if (m_Sector != null) MapTour.MarkLearned(m_Sector.name);
        Skip();
    }

    /// <summary>"Saltar video" button: continues with what comes after the video.</summary>
    public void Skip()
    {
        var actions = new List<Action>(m_OnFinish);
        m_KeepScreen = false;
        foreach (var a in actions) a?.Invoke();
        Close(m_KeepScreen);
    }

    /// <summary>Esc key: closes the video and stays on the map.</summary>
    public void GoBack()
    {
        var actions = new List<Action>(m_OnBack);
        Close();
        foreach (var a in actions) a?.Invoke();
    }

    /// <summary>"Salir" button: closes the video and goes back to the start of the game (Play button).</summary>
    public void Exit()
    {
        Close();
        ExitToStart.Go();
    }

    void Close(bool keepScreen = false)
    {
        m_Active = false;
        m_Sector = null;
        m_KeepScreen = false;
        m_OnFinish.Clear(); m_OnBack.Clear();
        if (keepScreen)
        {
            // another scene is about to load: the last video frame stays, without buttons
            if (m_Player != null) m_Player.Pause();
            var buttons = m_Screen != null ? m_Screen.transform.Find("Botones") : null;
            if (buttons != null) buttons.gameObject.SetActive(false);
            return;
        }
        if (m_Player != null) m_Player.Stop();
        if (m_Screen != null) m_Screen.SetActive(false);
        foreach (var a in m_Paused) if (a != null) a.UnPause();
        m_Paused.Clear();
    }

    void PauseOtherSounds()
    {
        m_Paused.Clear();
        foreach (var a in FindObjectsByType<AudioSource>())
            if (a.isPlaying) { a.Pause(); m_Paused.Add(a); }
    }

    /// <summary>Turns on the video sound (needed when changing the video from code).</summary>
    public static void PrepareAudio(VideoPlayer vp, VideoClip clip)
    {
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        ushort tracks = clip != null ? clip.audioTrackCount : (ushort)1;
        vp.controlledAudioTrackCount = tracks;
        for (ushort i = 0; i < tracks; i++)
        {
            vp.EnableAudioTrack(i, true);
            vp.SetDirectAudioVolume(i, 1f);
        }
    }

    // ---------- UI ----------

    void BuildUI()
    {
        EnsureEventSystem();

        m_Player = gameObject.AddComponent<VideoPlayer>();
        m_Player.playOnAwake = false;
        m_Player.renderMode = VideoRenderMode.RenderTexture;
        m_Player.loopPointReached += OnVideoFinished;

        var cgo = new GameObject("UI Video del punto", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;

        // black background that covers the map and blocks clicks on it
        m_Screen = new GameObject("Pantalla", typeof(RectTransform), typeof(Image));
        m_Screen.transform.SetParent(cgo.transform, false);
        Fill((RectTransform)m_Screen.transform);
        m_Screen.GetComponent<Image>().color = Color.black;

        var vgo = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        vgo.transform.SetParent(m_Screen.transform, false);
        // leaves room at the top for the title and at the bottom for the buttons, so they do not cover the video
        var vr = (RectTransform)vgo.transform;
        vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
        vr.offsetMin = new Vector2(40, 92); vr.offsetMax = new Vector2(-40, -64);
        m_Image = vgo.GetComponent<RawImage>(); m_Image.raycastTarget = false;
        m_AspectFitter = vgo.GetComponent<AspectRatioFitter>(); m_AspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        m_Title = MakeText("Titulo", m_Screen.transform, 26, TextAlignmentOptions.Left, font);
        m_Title.fontStyle = FontStyles.Bold; m_Title.color = new Color(1f, 0.83f, 0.29f);
        m_Title.outlineWidth = 0.2f; m_Title.outlineColor = Color.black;
        Place(m_Title.rectTransform, new Vector2(0, 1), new Vector2(24, -20), new Vector2(700, 40));

        var buttons = Buttons(m_Screen.transform, Skip, Exit, font);
        buttons.SetAsLastSibling();
        m_SkipButton = buttons.Find("Saltar").gameObject;
        m_Screen.SetActive(false);
        GuardianesTheme.ApplyTo(cgo);
    }

    /// <summary>
    /// Places the "Saltar video" and "Salir" buttons at the bottom right. If no parent is given,
    /// it creates its own layer above everything (useful for videos that do not belong to this script).
    /// "Salir" goes back to the start of the game unless another action is given.
    /// </summary>
    public static RectTransform Buttons(Transform parent, UnityEngine.Events.UnityAction skip, UnityEngine.Events.UnityAction exit = null, TMP_FontAsset font = null)
    {
        if (parent == null)
        {
            EnsureEventSystem();
            var cgo = new GameObject("UI Botones del video", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
            parent = cgo.transform;
        }
        if (exit == null) exit = () => ExitToStart.Go();
        var row = new GameObject("Botones", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        var r = (RectTransform)row.transform;
        Place(r, new Vector2(1, 0), new Vector2(-24, 24), new Vector2(400, 52));
        var hl = row.GetComponent<HorizontalLayoutGroup>(); hl.spacing = 16; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = true;
        MakeButton("Saltar", row.transform, "Saltar video  >>", new Color(0.25f, 0.45f, 0.6f), skip, font);
        MakeButton("Salir", row.transform, "Salir", new Color(0.55f, 0.2f, 0.15f), exit, font);
        GuardianesTheme.ApplyTo(row);
        return r;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
    static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static TMP_Text MakeText(string objectName, Transform parent, float size, TextAlignmentOptions align, TMP_FontAsset font)
    {
        var g = new GameObject(objectName, typeof(RectTransform)); g.transform.SetParent(parent, false);
        var t = g.AddComponent<TextMeshProUGUI>();
        var f = font != null ? font : TMP_Settings.defaultFontAsset;
        if (f != null) t.font = f;
        t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static void MakeButton(string objectName, Transform parent, string text, Color color, UnityEngine.Events.UnityAction action, TMP_FontAsset font)
    {
        var g = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        var b = g.GetComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(action);
        var c = b.colors; c.highlightedColor = new Color(1.25f, 1.25f, 1.25f); c.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = c;
        var o = g.AddComponent<Outline>(); o.effectColor = new Color(1f, 0.83f, 0.29f); o.effectDistance = new Vector2(2, -2);
        var t = MakeText("Texto", g.transform, 20, TextAlignmentOptions.Center, font); t.fontStyle = FontStyles.Bold; t.text = text;
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 2); r.offsetMax = new Vector2(-6, -2);
    }

    /// <summary>Removes accents, spaces and capitals: "Parque Nariño" and "ParqueNarino" become equal.</summary>
    static string Normalize(string s)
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
