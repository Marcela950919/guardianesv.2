using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Visual identity of Guardianes del Carnaval: "Dark Purple Glassmorphism + Fuchsia accents".
/// - Colors: eggplant black, night purple, deep purple, lavender, fuchsia and occasional turquoise.
/// - Fonts: Marcellus for titles, Montserrat SemiBold for headings and buttons, Montserrat Regular for body text.
/// - Translucent dark-glass windows with a glowing border, acrylic buttons and a fuchsia active state.
///
/// It is applied automatically to every scene when it loads (windows, buttons, texts and bars of the scenes),
/// and windows created from code use it through GuardianesTheme.ApplyTo(...).
/// To keep an object unchanged, add the ThemeIgnore component to it.
/// Fonts: Assets/Resources/Fuentes. If Marcellus-Regular.ttf is added there, titles use it;
/// until then they use Cardo (another classic font).
/// </summary>
public static class GuardianesTheme
{
    // ---------- Colors ----------
    public static readonly Color Eggplant = Hex(0x17121D);
    public static readonly Color NightPurple = Hex(0x291A35);
    public static readonly Color DeepPurple = Hex(0x49305D);
    public static readonly Color Lavender = Hex(0x9869B9);
    public static readonly Color LightLavender = Hex(0xD6BDEB);
    public static readonly Color Fuchsia = Hex(0xD83B9D);
    public static readonly Color Turquoise = Hex(0x72C9C2);
    public static readonly Color Ivory = Hex(0xF6F1E7);

    /// <summary>Colors for TextMesh Pro rich text, for example "&lt;color=#...&gt;".</summary>
    public const string HexLightLavender = "#D6BDEB", HexFuchsia = "#D83B9D", HexTurquoise = "#72C9C2", HexMuted = "#8E7FA0";

    public enum ButtonStyle { Primary, Secondary, Fuchsia }
    public enum FontRole { Title, Heading, Body, Button }

    // ---------- Fonts ----------
    static TMP_FontAsset s_TitleFont, s_HeadingFont, s_BodyFont;
    static bool s_FontsLoaded;

    public static TMP_FontAsset TitleFont { get { LoadFonts(); return s_TitleFont; } }
    public static TMP_FontAsset HeadingFont { get { LoadFonts(); return s_HeadingFont; } }
    public static TMP_FontAsset BodyFont { get { LoadFonts(); return s_BodyFont; } }

    static void LoadFonts()
    {
        if (s_FontsLoaded) return;
        s_FontsLoaded = true;
        s_BodyFont = CreateFont("Fuentes/Montserrat-Regular");
        s_HeadingFont = CreateFont("Fuentes/Montserrat-SemiBold") ?? s_BodyFont;
        s_TitleFont = CreateFont("Fuentes/Marcellus-Regular") ?? CreateFont("Fuentes/Cardo-Regular") ?? s_HeadingFont;

        // if a font is missing a character, it is taken from the default TextMesh Pro font
        var fallback = TMP_Settings.defaultFontAsset;
        foreach (var f in new[] { s_TitleFont, s_HeadingFont, s_BodyFont })
        {
            if (f == null || fallback == null || f == fallback) continue;
            if (f.fallbackFontAssetTable == null) f.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!f.fallbackFontAssetTable.Contains(fallback)) f.fallbackFontAssetTable.Add(fallback);
        }
    }

    static TMP_FontAsset CreateFont(string path)
    {
        var font = Resources.Load<Font>(path);
        if (font == null) return null;
        var fa = TMP_FontAsset.CreateFontAsset(font);
        if (fa != null) fa.name = font.name + " (Guardianes)";
        return fa;
    }

    // ---------- Glass pieces ----------
    static readonly Dictionary<string, Sprite> s_Sprites = new Dictionary<string, Sprite>();
    static Sprite Piece(string name)
    {
        if (!s_Sprites.TryGetValue(name, out var s) || s == null)
            s_Sprites[name] = s = Resources.Load<Sprite>("UI/" + name);
        return s;
    }
    public static Sprite PanelSprite => Piece("panel_vidrio");
    public static Sprite PrimaryButtonSprite => Piece("boton_principal");
    public static Sprite SecondaryButtonSprite => Piece("boton_secundario");
    public static Sprite FuchsiaButtonSprite => Piece("boton_fucsia");
    public static Sprite BarBackgroundSprite => Piece("barra_fondo");
    public static Sprite BarFillSprite => Piece("barra_relleno");
    public static Sprite CircleSprite => Piece("circulo_lavanda");
    public static Sprite LineSprite => Piece("linea_decorativa");

    // ---------- Apply to single pieces ----------

    /// <summary>Dark-glass window with a glowing border and shadow.</summary>
    public static void Panel(Image img)
    {
        if (img == null || PanelSprite == null) return;
        RemoveEffects(img.gameObject);
        img.sprite = PanelSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.color = Color.white;
    }

    /// <summary>Full-screen background (behind a window): translucent eggplant.</summary>
    public static void Veil(Image img, float alpha = -1f)
    {
        if (img == null) return;
        RemoveEffects(img.gameObject);
        float a = alpha >= 0f ? alpha : Mathf.Clamp(img.color.a, 0.35f, 0.75f);
        img.sprite = null;
        img.color = new Color(Eggplant.r, Eggplant.g, Eggplant.b, a);
    }

    /// <summary>Acrylic button. It turns fuchsia on hover or press.</summary>
    public static void StyleButton(Button b, ButtonStyle style)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img == null) img = b.GetComponent<Image>();
        if (img == null) return;
        var normal = style == ButtonStyle.Fuchsia ? FuchsiaButtonSprite : style == ButtonStyle.Secondary ? SecondaryButtonSprite : PrimaryButtonSprite;
        if (normal == null) return;

        RemoveEffects(b.gameObject);
        img.sprite = normal;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var r = img.rectTransform.rect;
        float side = Mathf.Min(r.width, r.height);
        img.pixelsPerUnitMultiplier = side > 1f && side < 64f ? 64f / side * 1.1f : 1f; // proportional corners on small buttons

        b.transition = Selectable.Transition.SpriteSwap;
        var ss = b.spriteState;
        ss.highlightedSprite = FuchsiaButtonSprite;
        ss.pressedSprite = FuchsiaButtonSprite;
        ss.selectedSprite = null;
        ss.disabledSprite = SecondaryButtonSprite;
        b.spriteState = ss;

        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
        {
            StyleText(t, FontRole.Button);
            t.color = style == ButtonStyle.Secondary ? LightLavender : Ivory;
            FitToButton(t);
        }
    }

    /// <summary>
    /// The button text shrinks only if it does not fit (it never grows beyond its Inspector size).
    /// To change the size of a scene button: select its text and change "Font Size".
    /// </summary>
    public static void FitToButton(TMP_Text t)
    {
        if (t == null) return;
        float max = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMax = max;
        t.fontSizeMin = Mathf.Min(11f, max);
        t.overflowMode = TextOverflowModes.Overflow;
        // single line: if it does not fit it shrinks (before, it wrapped into two lines and overflowed the button)
        t.textWrappingMode = TextWrappingModes.NoWrap;
        if (t.margin == Vector4.zero) t.margin = new Vector4(12f, 2f, 12f, 2f);
    }

    /// <summary>Bar (for example the sawdust one): dark background and fuchsia fill.</summary>
    public static void StyleBar(Slider s)
    {
        if (s == null) return;
        if (s.fillRect != null && s.fillRect.TryGetComponent<Image>(out var fill)) { fill.sprite = BarFillSprite; fill.type = Image.Type.Sliced; fill.color = Color.white; }
        var background = s.transform.Find("Background");
        if (background != null && background.TryGetComponent<Image>(out var bg)) { bg.sprite = BarBackgroundSprite; bg.type = Image.Type.Sliced; bg.color = Color.white; }
        if (s.handleRect != null && s.handleRect.TryGetComponent<Image>(out var handle)) { handle.sprite = CircleSprite; handle.type = Image.Type.Simple; handle.color = Color.white; }
    }

    /// <summary>Sets the font and color that match the role of the text.</summary>
    public static void StyleText(TMP_Text t, FontRole role)
    {
        if (t == null) return;
        var font = role == FontRole.Title ? TitleFont : role == FontRole.Body ? BodyFont : HeadingFont;
        if (font != null) t.font = font;
        t.fontStyle &= ~FontStyles.Bold;
        switch (role)
        {
            case FontRole.Title:
                t.color = Ivory; t.characterSpacing = 1f; break;
            case FontRole.Heading:
                t.color = Ivory; t.characterSpacing = 0.5f; break;
            case FontRole.Body:
                t.color = Ivory; t.characterSpacing = 0f; break;
            case FontRole.Button:
                t.fontStyle |= FontStyles.UpperCase; t.characterSpacing = 3f; t.color = Ivory; break;
        }
    }

    /// <summary>Dark outline for texts placed directly over the scene (counters, map labels).</summary>
    public static void AddOutline(TMP_Text t, float thickness = 0.18f)
    {
        if (t == null) return;
        // if the text is hidden, the outline is added when it appears (TextMesh Pro fails if done earlier)
        if (!t.gameObject.activeInHierarchy || t.fontSharedMaterial == null)
        {
            var pending = t.GetComponent<ThemeOutline>();
            if (pending == null) pending = t.gameObject.AddComponent<ThemeOutline>();
            pending.thickness = thickness;
            return;
        }
        t.outlineWidth = thickness;
        t.outlineColor = (Color32)Eggplant;
    }

    /// <summary>Purple decorative line with a fuchsia diamond (goes under a window title).</summary>
    public static RectTransform DecorativeLine(Transform parent, Vector2 topLeftPosition, float width = 300f)
    {
        var g = new GameObject("LineaDecorativa", typeof(RectTransform), typeof(Image), typeof(ThemeIgnore));
        g.transform.SetParent(parent, false);
        var r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = topLeftPosition; r.sizeDelta = new Vector2(width, 12);
        var img = g.GetComponent<Image>(); img.sprite = LineSprite; img.raycastTarget = false; img.color = Color.white;
        return r;
    }

    // ---------- Apply to a whole screen ----------

    static readonly HashSet<Object> s_Done = new HashSet<Object>();
    // words in button names or labels (in Spanish, as they appear in the game) that mark a secondary button
    static readonly string[] s_SecondaryWords = { "cerrar", "saltar", "volver", "regresar", "seguir", "ayuda", "atras", "omitir" };

    /// <summary>
    /// Walks a screen and styles it: buttons, bars, windows, backgrounds and texts.
    /// Leaves alone images with their own drawing (portraits, icons), videos and invisible buttons.
    /// </summary>
    public static void ApplyTo(GameObject root)
    {
        if (root == null) return;
        var canvas = root.GetComponentInParent<Canvas>(true);
        bool inWorld = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            if (IsIgnored(b) || !MarkDone(b)) continue;
            var img = b.targetGraphic as Image;
            if (img == null) img = b.GetComponent<Image>();
            if (img == null || (img.sprite == null && img.color.a < 0.05f) || img.color.a < 0.02f) continue; // invisible button over a video or drawing
            Safe(() => StyleButton(b, StyleOf(b)), b);
        }

        foreach (var s in root.GetComponentsInChildren<Slider>(true))
            if (!IsIgnored(s) && MarkDone(s)) Safe(() => StyleBar(s), s);

        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (IsIgnored(img) || s_Done.Contains(img)) continue;
            if (img.GetComponentInParent<Button>(true) != null || img.GetComponentInParent<Slider>(true) != null) continue;
            if (!MarkDone(img)) continue;
            if (IsFullScreen(img.rectTransform))
            {
                // a video background (opaque black) stays; translucent veils become eggplant
                bool noDrawing = img.sprite == null || img.sprite.name == "Background" || img.sprite.name == "UISprite";
                if (noDrawing && img.color.a < 0.99f) Safe(() => Veil(img), img);
                continue;
            }
            if (!IsGenericBackground(img)) continue; // portrait, icon or custom drawing
            var r = img.rectTransform.rect;
            if (img.transform.childCount > 0 && r.width >= 120f && r.height >= 70f) Safe(() => Panel(img), img);
        }

        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (IsIgnored(t) || !MarkDone(t)) continue;
            if (t.GetComponentInParent<Button>(true) != null) continue; // the button already did it
            Safe(() =>
            {
                if (inWorld) return; // names over the 3D map keep the font, color and border set in the scene
                string n = t.name.ToLowerInvariant();
                bool isTitle = t.fontSize >= 40f || n.Contains("titulo") || n.Contains("title");
                StyleText(t, isTitle ? FontRole.Title : FontRole.Body);
                if (IsOverScene(t)) { StyleText(t, isTitle ? FontRole.Title : FontRole.Heading); AddOutline(t); }
            }, t);
        }
    }

    static ButtonStyle StyleOf(Button b)
    {
        string n = b.name.ToLowerInvariant();
        var t = b.GetComponentInChildren<TMP_Text>(true);
        string label = t != null && !string.IsNullOrEmpty(t.text) ? t.text.Trim().ToLowerInvariant() : ""; // it may have no text yet
        // the button of the final window (when winning) is the main action
        if (b.transform.parent != null && b.transform.parent.name.ToLowerInvariant().Contains("victoria")) return ButtonStyle.Primary;
        if (label == "x" || label == "?") return ButtonStyle.Secondary;
        foreach (var s in s_SecondaryWords) if (n.Contains(s) || label.StartsWith(s)) return ButtonStyle.Secondary;
        return ButtonStyle.Primary;
    }

    /// <summary>Styling must never stop the game: if a piece fails, it is logged and the rest continue.</summary>
    static void Safe(System.Action action, Object piece)
    {
        try { action(); }
        catch (System.Exception e) { Debug.Log($"[Guardianes] Could not apply the style to {piece.name}: {e.Message}"); }
    }

    static bool IsIgnored(Component c) => c.GetComponentInParent<ThemeIgnore>(true) != null;
    static bool MarkDone(Object o) => s_Done.Add(o);

    static bool IsFullScreen(RectTransform r) =>
        r.anchorMin == Vector2.zero && r.anchorMax == Vector2.one && r.offsetMin.sqrMagnitude < 400f && r.offsetMax.sqrMagnitude < 400f;

    static bool IsGenericBackground(Image img)
    {
        var s = img.sprite;
        // boxes without their own drawing and almost opaque are windows; very transparent backgrounds (lists) stay
        if (s == null) return img.color.a >= 0.45f;
        string n = s.name;
        if (n == "Background" || n == "UISprite" || n == "InputFieldBackground") return img.color.a >= 0.45f;
        if (n == "panel_vidrio") return true;
        var tex = s.texture != null ? s.texture.name.ToLowerInvariant() : "";
        return tex.Contains("dialogue_box"); // the wooden dialogue box becomes glass
    }

    /// <summary>Loose text over the 3D scene (with no window behind it), like a counter.</summary>
    static bool IsOverScene(TMP_Text t)
    {
        for (var p = t.transform.parent; p != null; p = p.parent)
        {
            if (p.GetComponent<Canvas>() != null) return true;
            if (p.TryGetComponent<Image>(out var img) && img.enabled && img.color.a > 0.05f) return false;
        }
        return true;
    }

    static void RemoveEffects(GameObject g)
    {
        foreach (var e in g.GetComponents<Shadow>()) // Outline is also a Shadow
            if (Application.isPlaying) Object.Destroy(e); else Object.DestroyImmediate(e);
    }

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // ---------- Applied automatically to each scene ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                if (c.transform.parent == null || c.transform.parent.GetComponentInParent<Canvas>(true) == null)
                    ApplyTo(c.gameObject);
            // 3D text signs in the scene (for example the one on the Año Viejo chair)
            foreach (var t in root.GetComponentsInChildren<TextMeshPro>(true))
                if (!IsIgnored(t) && MarkDone(t)) Safe(() => Sign3D(t), t);
        }
    }

    /// <summary>Sign in the scene: ivory Montserrat letters over a dark-glass plate.</summary>
    public static void Sign3D(TextMeshPro t)
    {
        StyleText(t, FontRole.Heading);
        if (t.transform.Find("Fondo del letrero") != null || PanelSprite == null) return;
        t.ForceMeshUpdate();
        var b = t.textBounds;
        if (b.size.x <= 0.001f || b.size.y <= 0.001f) return;

        var g = new GameObject("Fondo del letrero", typeof(SpriteRenderer));
        g.layer = t.gameObject.layer;
        g.transform.SetParent(t.transform, false);
        // behind the text (the text is read looking towards +Z, so the background goes a little further)
        g.transform.localPosition = new Vector3(b.center.x, b.center.y, 0.03f);
        var sr = g.GetComponent<SpriteRenderer>();
        sr.sprite = PanelSprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        float margin = Mathf.Max(b.size.y * 0.35f, 0.15f);
        // the glass corners measure 0.44 units; on small signs it is scaled so they look proportional
        float scale = Mathf.Clamp((b.size.y + margin * 2f) / 1.2f, 0.15f, 1f);
        g.transform.localScale = Vector3.one * scale;
        sr.size = new Vector2((b.size.x + margin * 2f) / scale, (b.size.y + margin * 2f) / scale);
        var mr = t.GetComponent<MeshRenderer>();
        sr.sortingLayerID = mr != null ? mr.sortingLayerID : 0;
        sr.sortingOrder = (mr != null ? mr.sortingOrder : 0) - 1;
    }
}
