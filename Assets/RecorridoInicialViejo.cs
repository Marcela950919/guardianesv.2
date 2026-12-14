using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Juego del Año Viejo:
/// - La cámara queda más cerca del personaje.
/// - Al empezar, la cámara hace un pequeño recorrido: la silla del Año Viejo (junto al taller) y los
///   tres personajes que dan las piezas. Después vuelve al personaje y empieza el juego.
///   Se puede saltar con el botón "Saltar recorrido". Sale solo la primera vez que se entra al juego.
/// - Corrige los textos viejos (troncos → bloques de icopor, anillo amarillo → silla, nombres nuevos).
/// No cambia la escena guardada: todo se hace al darle Play.
/// </summary>
public class RecorridoInicialViejo : MonoBehaviour
{
    // ---- para ajustar ----
    const string Escena = "Juegoviejo";
    const float Acercar = 0.7f;          // 1 = como estaba; más pequeño = cámara más cerca
    const float DistanciaVista = 8f;     // qué tan lejos mira la cámara cada lugar del recorrido
    const float TiempoViaje = 1.6f;      // segundos que tarda en ir de un lugar a otro
    const float TiempoQuieta = 2.2f;     // segundos que se queda mirando cada lugar
    const float TamanoJugador = 1.8f;    // 1 = como estaba; más grande = personaje más grande

    const string TextoInstrucciones =
        "<b>W A S D</b>: caminar\n" +
        "Visita al <b>Artesano</b>, al <b>Año Viejo Viajero</b> y al <b>Año Viejo Bailarín</b> para ganar las piezas del Año Viejo\n" +
        "Camina sobre una pieza para recogerla y llévala a la <b><color=#D83B9D>silla</color></b> que está junto al taller\n" +
        "<b>ESPACIO</b>: bailar con el Año Viejo Bailarín\n" +
        "¡Cuidado con los <b>bloques de icopor</b> y el <b>aserrín</b>: te hacen soltar la pieza!";
    const string MensajeInicial = "Visita al Artesano y a los dos Años Viejos para ganar las piezas";
    const string MensajeGolpe = "¡Te golpeó un bloque de icopor! La pieza volvió a su lugar";

    static bool s_YaSeMostro;

    struct Parada { public Vector3 punto; public string texto; }

    Camera m_Cam;
    CameraFollow m_Seguir;
    Vector3 m_OffsetJuego;
    Quaternion m_RotJuego;
    bool m_Saltar;
    readonly List<Canvas> m_Ocultos = new List<Canvas>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != Escena) return;
        CorregirTextos(escena);
        if (FindAnyObjectByType<RecorridoInicialViejo>() == null) new GameObject("Recorrido inicial (cámara)").AddComponent<RecorridoInicialViejo>();
    }

    // ---------- textos ----------
    static void CorregirTextos(Scene escena)
    {
        foreach (var raiz in escena.GetRootGameObjects())
            foreach (var t in raiz.GetComponentsInChildren<TMP_Text>(true))
            {
                var s = t.text;
                if (string.IsNullOrEmpty(s)) continue;
                if (s.Contains("anillo amarillo") || (s.Contains("W A S D") && s.Contains("troncos"))) t.text = TextoInstrucciones;
                else if (s.Contains("Negrito") || s.Contains("Danzante") || s.Contains("tronco"))
                    t.text = s.Replace("el Negrito", "el Año Viejo Viajero").Replace("al Negrito", "al Año Viejo Viajero")
                              .Replace("el Danzante", "el Año Viejo Bailarín").Replace("al Danzante", "al Año Viejo Bailarín")
                              .Replace("los troncos", "los bloques de icopor").Replace("un tronco", "un bloque de icopor");
            }
        var gm = FindAnyObjectByType<GameManager>();
        if (gm != null) gm.mensajeInicial = MensajeInicial;
        foreach (var o in FindObjectsByType<ObstaculoMovil>(FindObjectsInactive.Include)) o.mensaje = MensajeGolpe;
    }

    // ---------- cámara ----------
    IEnumerator Start()
    {
        m_Cam = Camera.main;
        m_Seguir = m_Cam != null ? m_Cam.GetComponent<CameraFollow>() : FindAnyObjectByType<CameraFollow>();
        if (m_Seguir == null) yield break;
        if (m_Cam == null) m_Cam = m_Seguir.GetComponent<Camera>();

        PersonajesMiranAlJugador();
        StartCoroutine(AcomodarMarcador());

        m_Seguir.offset *= Acercar;
        m_OffsetJuego = m_Seguir.offset;
        m_RotJuego = m_Seguir.transform.rotation;

        if (s_YaSeMostro) yield break;
        s_YaSeMostro = true;

        yield return null; // que todo termine de arrancar (ventanas, silla acomodada, personaje elegido)
        StartCoroutine(AgrandarJugador());
        EnderezarCareta();
        var paradas = Paradas();
        if (paradas.Count == 0) yield break;

        float escalaAntes = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // el tiempo del juego no corre durante el recorrido
        m_Seguir.enabled = false;
        OcultarPantallas();
        var leyenda = CrearInterfaz();

        var cam = m_Seguir.transform;
        Vector3 haciaAtras = -m_OffsetJuego.normalized; // misma inclinación que la cámara del juego
        foreach (var p in paradas)
        {
            if (m_Saltar) break;
            leyenda.text = p.texto;
            Vector3 destino = p.punto - haciaAtras * DistanciaVista;
            Quaternion mira = Quaternion.LookRotation(p.punto - destino, Vector3.up);
            yield return Mover(cam, destino, mira, TiempoViaje);
            float t = 0f;
            while (t < TiempoQuieta && !m_Saltar) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // de vuelta al personaje
        leyenda.text = "¡Ahora te toca a ti!";
        if (m_Seguir.target != null && !m_Saltar)
            yield return Mover(cam, m_Seguir.target.position + m_OffsetJuego, m_RotJuego, TiempoViaje);

        cam.rotation = m_RotJuego;
        if (m_Seguir.target != null) cam.position = m_Seguir.target.position + m_OffsetJuego;
        m_Seguir.enabled = true;
        Destroy(leyenda.canvas.gameObject);
        MostrarPantallas();
        Time.timeScale = escalaAntes;
    }

    IEnumerator Mover(Transform cam, Vector3 destino, Quaternion rot, float duracion)
    {
        Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
        float t = 0f;
        while (t < 1f && !m_Saltar)
        {
            t += Time.unscaledDeltaTime / duracion;
            float s = Mathf.SmoothStep(0f, 1f, t);
            cam.position = Vector3.Lerp(p0, destino, s);
            cam.rotation = Quaternion.Slerp(r0, rot, s);
            yield return null;
        }
    }

    List<Parada> Paradas()
    {
        var lista = new List<Parada>();
        var entrega = FindAnyObjectByType<PuntoEntrega>();
        if (entrega != null)
        {
            Vector3 p = entrega.Silla != null ? entrega.Silla.position : entrega.transform.position;
            lista.Add(new Parada { punto = p + Vector3.up * 0.5f, texto = "La silla del Año Viejo: aquí llevas las piezas para armarlo" });
        }
        Agregar(lista, new[] { "artesano" }, "El Artesano: te da una pieza del Año Viejo");
        Agregar(lista, new[] { "viajero", "negrito" }, "El Año Viejo Viajero: también tiene una pieza para ti");
        Agregar(lista, new[] { "bailarin", "bailarín", "danzante" }, "El Año Viejo Bailarín: baila con él (ESPACIO) para ganar su pieza");
        return lista;
    }

    static void Agregar(List<Parada> lista, string[] nombres, string texto)
    {
        Transform mejor = null;
        foreach (var npc in FindObjectsByType<NPCInteraction>(FindObjectsInactive.Exclude))
            if (Coincide(npc.name, nombres)) { mejor = npc.transform; break; }
        if (mejor == null)
            foreach (var d in FindObjectsByType<DanzanteMiniGame>(FindObjectsInactive.Exclude))
                if (Coincide(d.name, nombres)) { mejor = d.transform; break; }
        if (mejor == null)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.GetComponentInChildren<Renderer>() != null && Coincide(t.name, nombres) && !t.name.ToLowerInvariant().Contains("modelo")) { mejor = t; break; }
        if (mejor == null) return;
        lista.Add(new Parada { punto = mejor.position + Vector3.up * 1f, texto = texto });
    }

    static bool Coincide(string nombre, string[] claves)
    {
        string n = nombre.ToLowerInvariant();
        foreach (var c in claves) if (n.Contains(c)) return true;
        return false;
    }

    // ---------- personaje más grande ----------
    static IEnumerator AgrandarJugador()
    {
        var jugador = GameObject.FindWithTag("Player");
        if (jugador == null || Mathf.Approximately(TamanoJugador, 1f)) yield break;

        // el piso bajo el jugador
        float piso = float.MinValue;
        foreach (var h in Physics.RaycastAll(jugador.transform.position + Vector3.up * 3f, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
            if (!h.collider.transform.IsChildOf(jugador.transform) && h.point.y > piso) piso = h.point.y;

        // los modelos de los personajes (Aj, Michelle...) son hijos directos del jugador con un modelo animado dentro
        var modelos = new List<Transform>();
        foreach (Transform hijo in jugador.transform)
        {
            if (hijo.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue;
            hijo.localScale *= TamanoJugador;
            foreach (var smr in hijo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true; // medida exacta de la pose
            modelos.Add(hijo);
        }
        var gm = FindAnyObjectByType<GameManager>();
        if (gm != null && gm.puntoDeCarga != null) gm.puntoDeCarga.localPosition *= TamanoJugador; // las piezas van sobre la cabeza más alta
        // un personaje más grande da pasos más largos: la animación va más despacio para que los pies no patinen
        var mov = jugador.GetComponent<PlayerMovement>();
        if (mov != null && mov.velocidadNaturalAnimacion > 0f) mov.velocidadNaturalAnimacion *= TamanoJugador;
        if (piso == float.MinValue) yield break;

        // dos cuadros después (ya dibujado con el tamaño nuevo): los pies justo sobre el piso
        yield return null; yield return null;
        foreach (var hijo in modelos)
        {
            if (!hijo.gameObject.activeInHierarchy) continue;
            float pies = float.MaxValue;
            foreach (var smr in hijo.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (smr.enabled) pies = Mathf.Min(pies, smr.bounds.min.y);
            if (pies < float.MaxValue) hijo.position += Vector3.up * (piso + 0.02f - pies);
        }

        // las piezas que carga van por encima de la cabeza (no dentro de ella)
        yield return null;
        if (gm != null && gm.puntoDeCarga != null)
        {
            float cabeza = float.MinValue;
            foreach (var hijo in modelos)
            {
                if (!hijo.gameObject.activeInHierarchy) continue;
                foreach (var smr in hijo.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (smr.enabled) cabeza = Mathf.Max(cabeza, smr.bounds.max.y);
            }
            if (cabeza > float.MinValue)
            {
                var pc = gm.puntoDeCarga;
                pc.position = new Vector3(pc.position.x, cabeza + 0.6f, pc.position.z);
            }
        }
    }

    // ---------- la careta del Año Viejo Viajero venía acostada (mirando al piso) ----------
    static void EnderezarCareta()
    {
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            var m = r.sharedMaterial;
            var tex = m != null && m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m != null ? m.mainTexture : null);
            bool esCareta = (tex != null && tex.name.Contains("Careta")) || (m != null && m.name.Contains("Careta"));
            if (!esCareta) continue;
            var modelo = r.transform;
            while (modelo.parent != null && modelo.name != "Modelo 3D") modelo = modelo.parent;
            if (modelo.name != "Modelo 3D") modelo = r.transform;
            if (modelo.GetComponent<CaretaEnderezada>() != null) continue;
            modelo.gameObject.AddComponent<CaretaEnderezada>();
            modelo.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(90f, 0f, 0f) * modelo.localRotation; // el sombrero arriba y la cara hacia la cámara
        }
    }

    // ---------- personajes de frente ----------
    static void PersonajesMiranAlJugador()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (t.name.StartsWith("NPC_") && t.GetComponent<MirarAlJugador>() == null)
                t.gameObject.AddComponent<MirarAlJugador>();
    }

    // ---------- marcador de arriba: que "Piezas entregadas" no quede pegado al reloj ----------
    IEnumerator AcomodarMarcador()
    {
        yield return null; // el GameManager ya escribió los textos
        TMP_Text piezas = null, reloj = null;
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            var s = t.text ?? "";
            if (piezas == null && s.StartsWith("Piezas entregadas")) piezas = t;
            else if (reloj == null && s.Contains("fantasma llega")) reloj = t;
        }
        if (piezas != null)
        {
            float tam = piezas.enableAutoSizing ? piezas.fontSizeMax : piezas.fontSize;
            piezas.enableAutoSizing = false;
            piezas.fontSize = tam * 0.75f;
            piezas.horizontalAlignment = HorizontalAlignmentOptions.Right;
        }
        if (reloj != null)
        {
            float tam = reloj.enableAutoSizing ? reloj.fontSizeMax : reloj.fontSize;
            reloj.enableAutoSizing = false;
            reloj.fontSize = tam * 0.85f;
            reloj.horizontalAlignment = HorizontalAlignmentOptions.Center;
        }
        // el reloj va a la izquierda, debajo del botón "Regresar al mapa" (lejos de "Piezas entregadas")
        if (reloj != null)
        {
            Button regresar = null;
            foreach (var bt in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            {
                var tx = bt.GetComponentInChildren<TMP_Text>(true);
                if (tx != null && tx.text.ToLowerInvariant().Contains("regresar")) { regresar = bt; break; }
            }
            if (regresar != null)
            {
                Canvas.ForceUpdateCanvases();
                var esquinas = new Vector3[4];
                ((RectTransform)regresar.transform).GetWorldCorners(esquinas); // 0 = abajo a la izquierda
                var r = reloj.rectTransform;
                float escala = reloj.canvas != null ? reloj.canvas.scaleFactor : 1f;
                r.pivot = new Vector2(0f, 1f);
                r.position = esquinas[0] + new Vector3(0f, -10f * escala, 0f);
                reloj.horizontalAlignment = HorizontalAlignmentOptions.Left;
                reloj.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
    }

    static Rect Rect(TMP_Text t)
    {
        var b = t.textBounds; // en el espacio del texto
        var r = t.rectTransform;
        Vector3 min = r.TransformPoint(b.min), max = r.TransformPoint(b.max);
        return new Rect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
    }

    // ---------- pantalla ----------
    void OcultarPantallas()
    {
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; m_Ocultos.Add(c); }
    }

    void MostrarPantallas()
    {
        foreach (var c in m_Ocultos) if (c != null) c.enabled = true;
        m_Ocultos.Clear();
    }

    TMP_Text CrearInterfaz()
    {
        var cgo = new GameObject("UI Recorrido inicial", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        // franja de vidrio abajo con el nombre del lugar
        var franja = new GameObject("Franja", typeof(RectTransform), typeof(Image));
        franja.transform.SetParent(cgo.transform, false);
        var fr = (RectTransform)franja.transform;
        fr.anchorMin = new Vector2(0.5f, 0f); fr.anchorMax = new Vector2(0.5f, 0f); fr.pivot = new Vector2(0.5f, 0f);
        fr.anchoredPosition = new Vector2(0, 30); fr.sizeDelta = new Vector2(860, 90);
        var img = franja.GetComponent<Image>();
        img.sprite = TemaGuardianes.SpritePanel; img.type = Image.Type.Sliced; img.color = Color.white;

        var tgo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(franja.transform, false);
        var tr = (RectTransform)tgo.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(30, 10); tr.offsetMax = new Vector2(-30, -10);
        var texto = tgo.GetComponent<TextMeshProUGUI>();
        TemaGuardianes.Texto(texto, TemaGuardianes.Letra.Encabezado);
        texto.fontSize = 26; texto.enableAutoSizing = true; texto.fontSizeMin = 16; texto.fontSizeMax = 26;
        texto.alignment = TextAlignmentOptions.Center; texto.raycastTarget = false;

        // botón para saltar
        var bgo = new GameObject("Saltar recorrido", typeof(RectTransform), typeof(Image), typeof(Button));
        bgo.transform.SetParent(cgo.transform, false);
        var br = (RectTransform)bgo.transform;
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 1f);
        br.anchoredPosition = new Vector2(-24, -24); br.sizeDelta = new Vector2(220, 52);
        var bl = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        bl.transform.SetParent(bgo.transform, false);
        var blr = (RectTransform)bl.transform; blr.anchorMin = Vector2.zero; blr.anchorMax = Vector2.one; blr.offsetMin = blr.offsetMax = Vector2.zero;
        var bt = bl.GetComponent<TextMeshProUGUI>(); bt.text = "Saltar recorrido"; bt.fontSize = 18; bt.alignment = TextAlignmentOptions.Center;
        var boton = bgo.GetComponent<Button>();
        boton.onClick.AddListener(() => m_Saltar = true);
        TemaGuardianes.Boton(boton, TemaGuardianes.Estilo.Secundario);
        return texto;
    }
}
