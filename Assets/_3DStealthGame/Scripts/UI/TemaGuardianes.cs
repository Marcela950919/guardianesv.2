using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Identidad visual de Guardianes del Carnaval: "Dark Purple Glassmorphism + Fuchsia accents".
/// - Colores: negro berenjena, morado nocturno, morado profundo, lavanda, fucsia y turquesa ocasional.
/// - Letras: Marcellus para títulos, Montserrat SemiBold para encabezados y botones, Montserrat Regular para textos.
/// - Ventanas de vidrio oscuro translúcido con borde luminoso, botones de acrílico y estado activo fucsia.
///
/// Se aplica sola a todas las escenas al cargarlas (ventanas, botones, textos y barras de las escenas)
/// y las ventanas que se crean por código la usan con TemaGuardianes.AplicarA(...).
/// Para que un objeto no cambie, ponle el componente TemaIgnorar.
/// Letras: Assets/Resources/Fuentes. Si agregas Marcellus-Regular.ttf ahí, los títulos la usan;
/// mientras no esté, usan Cardo (otra letra clásica).
/// </summary>
public static class TemaGuardianes
{
    // ---------- Colores ----------
    public static readonly Color Berenjena = Hex(0x17121D);
    public static readonly Color MoradoNocturno = Hex(0x291A35);
    public static readonly Color MoradoProfundo = Hex(0x49305D);
    public static readonly Color Lavanda = Hex(0x9869B9);
    public static readonly Color LavandaClaro = Hex(0xD6BDEB);
    public static readonly Color Fucsia = Hex(0xD83B9D);
    public static readonly Color Turquesa = Hex(0x72C9C2);
    public static readonly Color Marfil = Hex(0xF6F1E7);

    /// <summary>Colores para escribir en texto enriquecido de TextMesh Pro, por ejemplo "&lt;color=#...&gt;".</summary>
    public const string HexLavandaClaro = "#D6BDEB", HexFucsia = "#D83B9D", HexTurquesa = "#72C9C2", HexApagado = "#8E7FA0";

    public enum Estilo { Principal, Secundario, Fucsia }
    public enum Letra { Titulo, Encabezado, Texto, Boton }

    // ---------- Letras ----------
    static TMP_FontAsset s_Titulos, s_Encabezados, s_Texto;
    static bool s_FuentesCargadas;

    public static TMP_FontAsset FuenteTitulos { get { CargarFuentes(); return s_Titulos; } }
    public static TMP_FontAsset FuenteEncabezados { get { CargarFuentes(); return s_Encabezados; } }
    public static TMP_FontAsset FuenteTexto { get { CargarFuentes(); return s_Texto; } }

    static void CargarFuentes()
    {
        if (s_FuentesCargadas) return;
        s_FuentesCargadas = true;
        s_Texto = CrearFuente("Fuentes/Montserrat-Regular");
        s_Encabezados = CrearFuente("Fuentes/Montserrat-SemiBold") ?? s_Texto;
        s_Titulos = CrearFuente("Fuentes/Marcellus-Regular") ?? CrearFuente("Fuentes/Cardo-Regular") ?? s_Encabezados;

        // si a una letra le falta algún carácter, lo busca en la letra por defecto de TextMesh Pro
        var defecto = TMP_Settings.defaultFontAsset;
        foreach (var f in new[] { s_Titulos, s_Encabezados, s_Texto })
        {
            if (f == null || defecto == null || f == defecto) continue;
            if (f.fallbackFontAssetTable == null) f.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!f.fallbackFontAssetTable.Contains(defecto)) f.fallbackFontAssetTable.Add(defecto);
        }
    }

    static TMP_FontAsset CrearFuente(string ruta)
    {
        var font = Resources.Load<Font>(ruta);
        if (font == null) return null;
        var fa = TMP_FontAsset.CreateFontAsset(font);
        if (fa != null) fa.name = font.name + " (Guardianes)";
        return fa;
    }

    // ---------- Piezas de vidrio ----------
    static readonly Dictionary<string, Sprite> s_Sprites = new Dictionary<string, Sprite>();
    static Sprite Pieza(string nombre)
    {
        if (!s_Sprites.TryGetValue(nombre, out var s) || s == null)
            s_Sprites[nombre] = s = Resources.Load<Sprite>("UI/" + nombre);
        return s;
    }
    public static Sprite SpritePanel => Pieza("panel_vidrio");
    public static Sprite SpriteBotonPrincipal => Pieza("boton_principal");
    public static Sprite SpriteBotonSecundario => Pieza("boton_secundario");
    public static Sprite SpriteBotonFucsia => Pieza("boton_fucsia");
    public static Sprite SpriteBarraFondo => Pieza("barra_fondo");
    public static Sprite SpriteBarraRelleno => Pieza("barra_relleno");
    public static Sprite SpriteCirculo => Pieza("circulo_lavanda");
    public static Sprite SpriteLinea => Pieza("linea_decorativa");

    // ---------- Aplicar a piezas sueltas ----------

    /// <summary>Ventana de vidrio oscuro con borde luminoso y sombra.</summary>
    public static void Panel(Image img)
    {
        if (img == null || SpritePanel == null) return;
        QuitarEfectos(img.gameObject);
        img.sprite = SpritePanel;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.color = Color.white;
    }

    /// <summary>Fondo que cubre toda la pantalla (detrás de una ventana): berenjena translúcido.</summary>
    public static void Velo(Image img, float alfa = -1f)
    {
        if (img == null) return;
        QuitarEfectos(img.gameObject);
        float a = alfa >= 0f ? alfa : Mathf.Clamp(img.color.a, 0.35f, 0.75f);
        img.sprite = null;
        img.color = new Color(Berenjena.r, Berenjena.g, Berenjena.b, a);
    }

    /// <summary>Botón de acrílico. Al pasar el mouse o presionarlo se pone fucsia.</summary>
    public static void Boton(Button b, Estilo estilo)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img == null) img = b.GetComponent<Image>();
        if (img == null) return;
        var normal = estilo == Estilo.Fucsia ? SpriteBotonFucsia : estilo == Estilo.Secundario ? SpriteBotonSecundario : SpriteBotonPrincipal;
        if (normal == null) return;

        QuitarEfectos(b.gameObject);
        img.sprite = normal;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var r = img.rectTransform.rect;
        float lado = Mathf.Min(r.width, r.height);
        img.pixelsPerUnitMultiplier = lado > 1f && lado < 64f ? 64f / lado * 1.1f : 1f; // esquinas proporcionadas en botones pequeños

        b.transition = Selectable.Transition.SpriteSwap;
        var ss = b.spriteState;
        ss.highlightedSprite = SpriteBotonFucsia;
        ss.pressedSprite = SpriteBotonFucsia;
        ss.selectedSprite = null;
        ss.disabledSprite = SpriteBotonSecundario;
        b.spriteState = ss;

        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
        {
            Texto(t, Letra.Boton);
            t.color = estilo == Estilo.Secundario ? LavandaClaro : Marfil;
            AjustarAlBoton(t);
        }
    }

    /// <summary>
    /// El texto del botón se achica solo si no cabe (nunca crece más del tamaño que tiene en el Inspector).
    /// Para cambiar el tamaño de un botón de una escena: selecciona su texto y cambia "Font Size".
    /// </summary>
    public static void AjustarAlBoton(TMP_Text t)
    {
        if (t == null) return;
        float maximo = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMax = maximo;
        t.fontSizeMin = Mathf.Min(11f, maximo);
        t.overflowMode = TextOverflowModes.Overflow;
        // en una sola línea: si no cabe, se achica (antes se partía en dos y se salía del botón)
        t.textWrappingMode = TextWrappingModes.NoWrap;
        if (t.margin == Vector4.zero) t.margin = new Vector4(12f, 2f, 12f, 2f);
    }

    /// <summary>Barra (por ejemplo la del aserrín): fondo oscuro y relleno fucsia.</summary>
    public static void Barra(Slider s)
    {
        if (s == null) return;
        if (s.fillRect != null && s.fillRect.TryGetComponent<Image>(out var relleno)) { relleno.sprite = SpriteBarraRelleno; relleno.type = Image.Type.Sliced; relleno.color = Color.white; }
        var fondo = s.transform.Find("Background");
        if (fondo != null && fondo.TryGetComponent<Image>(out var f)) { f.sprite = SpriteBarraFondo; f.type = Image.Type.Sliced; f.color = Color.white; }
        if (s.handleRect != null && s.handleRect.TryGetComponent<Image>(out var manija)) { manija.sprite = SpriteCirculo; manija.type = Image.Type.Simple; manija.color = Color.white; }
    }

    /// <summary>Pone la letra y el color que tocan según el papel del texto.</summary>
    public static void Texto(TMP_Text t, Letra letra)
    {
        if (t == null) return;
        var fuente = letra == Letra.Titulo ? FuenteTitulos : letra == Letra.Texto ? FuenteTexto : FuenteEncabezados;
        if (fuente != null) t.font = fuente;
        t.fontStyle &= ~FontStyles.Bold;
        switch (letra)
        {
            case Letra.Titulo:
                t.color = Marfil; t.characterSpacing = 1f; break;
            case Letra.Encabezado:
                t.color = Marfil; t.characterSpacing = 0.5f; break;
            case Letra.Texto:
                t.color = Marfil; t.characterSpacing = 0f; break;
            case Letra.Boton:
                t.fontStyle |= FontStyles.UpperCase; t.characterSpacing = 3f; t.color = Marfil; break;
        }
    }

    /// <summary>Contorno oscuro para textos que van directo sobre el escenario (contadores, letreros del mapa).</summary>
    public static void Contorno(TMP_Text t, float grosor = 0.18f)
    {
        if (t == null) return;
        // si el texto está oculto, se pone cuando aparezca (TextMesh Pro falla si se hace antes)
        if (!t.gameObject.activeInHierarchy || t.fontSharedMaterial == null)
        {
            var pendiente = t.GetComponent<TemaContorno>();
            if (pendiente == null) pendiente = t.gameObject.AddComponent<TemaContorno>();
            pendiente.grosor = grosor;
            return;
        }
        t.outlineWidth = grosor;
        t.outlineColor = (Color32)Berenjena;
    }

    /// <summary>Línea decorativa morada con un rombo fucsia (va debajo del título de una ventana).</summary>
    public static RectTransform Linea(Transform padre, Vector2 posArribaIzquierda, float ancho = 300f)
    {
        var g = new GameObject("LineaDecorativa", typeof(RectTransform), typeof(Image), typeof(TemaIgnorar));
        g.transform.SetParent(padre, false);
        var r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = posArribaIzquierda; r.sizeDelta = new Vector2(ancho, 12);
        var img = g.GetComponent<Image>(); img.sprite = SpriteLinea; img.raycastTarget = false; img.color = Color.white;
        return r;
    }

    // ---------- Aplicar a una pantalla completa ----------

    static readonly HashSet<Object> s_Hechos = new HashSet<Object>();
    static readonly string[] s_Secundarios = { "cerrar", "saltar", "volver", "regresar", "seguir", "ayuda", "atras", "omitir" };

    /// <summary>
    /// Recorre una pantalla y le pone el estilo: botones, barras, ventanas, fondos y textos.
    /// Deja igual las imágenes con dibujo propio (retratos, íconos), los videos y los botones invisibles.
    /// </summary>
    public static void AplicarA(GameObject raiz)
    {
        if (raiz == null) return;
        var canvas = raiz.GetComponentInParent<Canvas>(true);
        bool enMundo = canvas != null && canvas.renderMode == RenderMode.WorldSpace;

        foreach (var b in raiz.GetComponentsInChildren<Button>(true))
        {
            if (Ignorar(b) || !Marcar(b)) continue;
            var img = b.targetGraphic as Image;
            if (img == null) img = b.GetComponent<Image>();
            if (img == null || (img.sprite == null && img.color.a < 0.05f) || img.color.a < 0.02f) continue; // botón invisible sobre un video o dibujo
            Seguro(() => Boton(b, EstiloDe(b)), b);
        }

        foreach (var s in raiz.GetComponentsInChildren<Slider>(true))
            if (!Ignorar(s) && Marcar(s)) Seguro(() => Barra(s), s);

        foreach (var img in raiz.GetComponentsInChildren<Image>(true))
        {
            if (Ignorar(img) || s_Hechos.Contains(img)) continue;
            if (img.GetComponentInParent<Button>(true) != null || img.GetComponentInParent<Slider>(true) != null) continue;
            if (!Marcar(img)) continue;
            if (PantallaCompleta(img.rectTransform))
            {
                // fondo de video (negro opaco) se queda; los velos translúcidos pasan a berenjena
                bool sinDibujo = img.sprite == null || img.sprite.name == "Background" || img.sprite.name == "UISprite";
                if (sinDibujo && img.color.a < 0.99f) Seguro(() => Velo(img), img);
                continue;
            }
            if (!FondoGenerico(img)) continue; // retrato, ícono o dibujo propio
            var r = img.rectTransform.rect;
            if (img.transform.childCount > 0 && r.width >= 120f && r.height >= 70f) Seguro(() => Panel(img), img);
        }

        foreach (var t in raiz.GetComponentsInChildren<TMP_Text>(true))
        {
            if (Ignorar(t) || !Marcar(t)) continue;
            if (t.GetComponentInParent<Button>(true) != null) continue; // ya lo hizo el botón
            Seguro(() =>
            {
                if (enMundo) return; // los nombres sobre el mapa 3D se quedan como están en la escena (su letra, color y borde)
                string n = t.name.ToLowerInvariant();
                bool titulo = t.fontSize >= 40f || n.Contains("titulo") || n.Contains("title");
                Texto(t, titulo ? Letra.Titulo : Letra.Texto);
                if (SobreElEscenario(t)) { Texto(t, titulo ? Letra.Titulo : Letra.Encabezado); Contorno(t); }
            }, t);
        }
    }

    static Estilo EstiloDe(Button b)
    {
        string n = b.name.ToLowerInvariant();
        var t = b.GetComponentInChildren<TMP_Text>(true);
        string texto = t != null && !string.IsNullOrEmpty(t.text) ? t.text.Trim().ToLowerInvariant() : ""; // puede no tener texto todavía
        // el botón de la ventana final (cuando se gana) es la acción principal
        if (b.transform.parent != null && b.transform.parent.name.ToLowerInvariant().Contains("victoria")) return Estilo.Principal;
        if (texto == "x" || texto == "?") return Estilo.Secundario;
        foreach (var s in s_Secundarios) if (n.Contains(s) || texto.StartsWith(s)) return Estilo.Secundario;
        return Estilo.Principal;
    }

    /// <summary>El estilo nunca debe detener el juego: si una pieza falla, se avisa y se sigue con las demás.</summary>
    static void Seguro(System.Action accion, Object pieza)
    {
        try { accion(); }
        catch (System.Exception e) { Debug.Log($"[Guardianes] No se pudo poner el estilo a {pieza.name}: {e.Message}"); }
    }

    static bool Ignorar(Component c) => c.GetComponentInParent<TemaIgnorar>(true) != null;
    static bool Marcar(Object o) => s_Hechos.Add(o);

    static bool PantallaCompleta(RectTransform r) =>
        r.anchorMin == Vector2.zero && r.anchorMax == Vector2.one && r.offsetMin.sqrMagnitude < 400f && r.offsetMax.sqrMagnitude < 400f;

    static bool FondoGenerico(Image img)
    {
        var s = img.sprite;
        // los cuadros sin dibujo propio y casi opacos son ventanas; los fondos muy transparentes (listas) se quedan
        if (s == null) return img.color.a >= 0.45f;
        string n = s.name;
        if (n == "Background" || n == "UISprite" || n == "InputFieldBackground") return img.color.a >= 0.45f;
        if (n == "panel_vidrio") return true;
        var tex = s.texture != null ? s.texture.name.ToLowerInvariant() : "";
        return tex.Contains("dialogue_box"); // el cuadro de madera de los diálogos pasa a vidrio
    }

    /// <summary>Texto suelto sobre el escenario 3D (sin ventana detrás), como un contador.</summary>
    static bool SobreElEscenario(TMP_Text t)
    {
        for (var p = t.transform.parent; p != null; p = p.parent)
        {
            if (p.GetComponent<Canvas>() != null) return true;
            if (p.TryGetComponent<Image>(out var img) && img.enabled && img.color.a > 0.05f) return false;
        }
        return true;
    }

    static void QuitarEfectos(GameObject g)
    {
        foreach (var e in g.GetComponents<Shadow>()) // Outline también es Shadow
            if (Application.isPlaying) Object.Destroy(e); else Object.DestroyImmediate(e);
    }

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // ---------- Se aplica solo a cada escena ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (var raiz in escena.GetRootGameObjects())
        {
            foreach (var c in raiz.GetComponentsInChildren<Canvas>(true))
                if (c.transform.parent == null || c.transform.parent.GetComponentInParent<Canvas>(true) == null)
                    AplicarA(c.gameObject);
            // letreros de texto 3D en el escenario (por ejemplo el de la silla del Año Viejo)
            foreach (var t in raiz.GetComponentsInChildren<TextMeshPro>(true))
                if (!Ignorar(t) && Marcar(t)) Seguro(() => Letrero3D(t), t);
        }
    }

    /// <summary>Letrero en el escenario: letra Montserrat marfil sobre una placa de vidrio oscuro.</summary>
    public static void Letrero3D(TextMeshPro t)
    {
        Texto(t, Letra.Encabezado);
        if (t.transform.Find("Fondo del letrero") != null || SpritePanel == null) return;
        t.ForceMeshUpdate();
        var b = t.textBounds;
        if (b.size.x <= 0.001f || b.size.y <= 0.001f) return;

        var g = new GameObject("Fondo del letrero", typeof(SpriteRenderer));
        g.layer = t.gameObject.layer;
        g.transform.SetParent(t.transform, false);
        // detrás del texto (el texto se lee mirando hacia +Z, así que el fondo va un poco más allá)
        g.transform.localPosition = new Vector3(b.center.x, b.center.y, 0.03f);
        var sr = g.GetComponent<SpriteRenderer>();
        sr.sprite = SpritePanel;
        sr.drawMode = SpriteDrawMode.Sliced;
        float margen = Mathf.Max(b.size.y * 0.35f, 0.15f);
        // las esquinas del vidrio miden 0,44 unidades; en letreros pequeños se escala para que se vean proporcionadas
        float escala = Mathf.Clamp((b.size.y + margen * 2f) / 1.2f, 0.15f, 1f);
        g.transform.localScale = Vector3.one * escala;
        sr.size = new Vector2((b.size.x + margen * 2f) / escala, (b.size.y + margen * 2f) / escala);
        var mr = t.GetComponent<MeshRenderer>();
        sr.sortingLayerID = mr != null ? mr.sortingLayerID : 0;
        sr.sortingOrder = (mr != null ? mr.sortingOrder : 0) - 1;
    }
}
