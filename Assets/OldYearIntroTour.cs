using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Año Viejo game:
/// - The camera is closer to the character.
/// - At the start, the camera makes a short tour: the Año Viejo chair (next to the workshop) and the
///   three characters who give the pieces. Then it goes back to the character and the game starts.
///   It can be skipped with the "Saltar recorrido" button. It only appears the first time the game is entered.
/// - Fixes old texts (logs → styrofoam blocks, yellow ring → chair, new names).
/// It does not change the saved scene: everything happens when pressing Play.
/// </summary>
public class OldYearIntroTour : MonoBehaviour
{
    // ---- to adjust ----
    const string SceneName = "Juegoviejo";
    const float CameraCloser = 0.7f;     // 1 = as it was; smaller = camera closer
    const float ViewDistance = 8f;       // how far the camera looks at each place of the tour
    const float TravelTime = 1.6f;       // seconds to go from one place to another
    const float StillTime = 2.2f;        // seconds it keeps looking at each place
    const float PlayerSize = 1.8f;       // 1 = as it was; bigger = bigger character

    const string InstructionsText =
        "<b>W A S D</b>: caminar\n" +
        "Visita al <b>Artesano</b>, al <b>Año Viejo Viajero</b> y al <b>Año Viejo Bailarín</b> para ganar las piezas del Año Viejo\n" +
        "Camina sobre una pieza para recogerla y llévala a la <b><color=#D83B9D>silla</color></b> que está junto al taller\n" +
        "<b>ESPACIO</b>: bailar con el Año Viejo Bailarín\n" +
        "¡Cuidado con los <b>bloques de icopor</b> y el <b>aserrín</b>: te hacen soltar la pieza!";
    const string StartMessage = "Visita al Artesano y a los dos Años Viejos para ganar las piezas";
    const string HitMessage = "¡Te golpeó un bloque de icopor! La pieza volvió a su lugar";

    static bool s_AlreadyShown;

    struct Stop { public Vector3 point; public string text; }

    Camera m_Cam;
    CameraFollow m_Follow;
    Vector3 m_GameOffset;
    Quaternion m_GameRotation;
    bool m_Skip;
    readonly List<Canvas> m_Hidden = new List<Canvas>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;
        FixTexts(scene);
        SawdustPiles();
        if (FindAnyObjectByType<OldYearIntroTour>() == null) new GameObject("Recorrido inicial (cámara)").AddComponent<OldYearIntroTour>();
    }

    // ---------- every sawdust pile makes the player drop the piece ----------
    static void SawdustPiles()
    {
        int added = 0;
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            var m = r.sharedMaterial;
            if (m == null) continue;
            var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
            bool isSawdust = m.name.StartsWith("Aserrin") || (tex != null && tex.name.Contains("Aserrin"));
            if (!isSawdust) continue;
            if (r.GetComponentInParent<TripObstacle>() != null || r.GetComponentInParent<CollectiblePiece>() != null) continue;
            if (r.GetComponentInParent<OldYearEffigy>() != null) continue;

            var b = r.bounds;
            var go = r.gameObject;
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            float scale = Mathf.Max(0.0001f, Mathf.Abs(go.transform.lossyScale.x));
            sphere.radius = Mathf.Max(b.extents.x, b.extents.z) * 0.9f / scale;
            sphere.center = go.transform.InverseTransformPoint(b.center);
            go.AddComponent<TripObstacle>().message = "¡Resbalaste en el aserrín! La pieza volvió a su lugar";
            added++;
        }
        if (added > 0) Debug.Log($"[Año Viejo] {added} sawdust piles now make the player drop the piece");
    }

    // ---------- texts ----------
    static void FixTexts(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var s = t.text;
                if (string.IsNullOrEmpty(s)) continue;
                if (s.Contains("anillo amarillo") || (s.Contains("W A S D") && s.Contains("troncos"))) t.text = InstructionsText;
                else if (s.Contains("Negrito") || s.Contains("Danzante") || s.Contains("tronco"))
                    t.text = s.Replace("el Negrito", "el Año Viejo Viajero").Replace("al Negrito", "al Año Viejo Viajero")
                              .Replace("el Danzante", "el Año Viejo Bailarín").Replace("al Danzante", "al Año Viejo Bailarín")
                              .Replace("los troncos", "los bloques de icopor").Replace("un tronco", "un bloque de icopor");
            }
        var gm = FindAnyObjectByType<GameManager>();
        if (gm != null) gm.startMessage = StartMessage;
        foreach (var o in FindObjectsByType<MovingObstacle>(FindObjectsInactive.Include)) o.message = HitMessage;
    }

    // ---------- camera ----------
    IEnumerator Start()
    {
        m_Cam = Camera.main;
        m_Follow = m_Cam != null ? m_Cam.GetComponent<CameraFollow>() : FindAnyObjectByType<CameraFollow>();
        if (m_Follow == null) yield break;
        if (m_Cam == null) m_Cam = m_Follow.GetComponent<Camera>();

        CharactersLookAtPlayer();
        StartCoroutine(ArrangeScoreboard());

        m_Follow.offset *= CameraCloser;
        m_GameOffset = m_Follow.offset;
        m_GameRotation = m_Follow.transform.rotation;

        yield return null; // let everything finish starting (windows, chair placed, chosen character)
        // every time the game is entered (not only the first): big character and upright rewards
        StartCoroutine(PlayerScaler.Enlarge(PlayerSize));
        StraightenRewards();

        if (s_AlreadyShown) yield break;
        s_AlreadyShown = true;
        var stops = Stops();
        if (stops.Count == 0) yield break;

        float timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // game time does not run during the tour
        m_Follow.enabled = false;
        HideScreens();
        var caption = BuildUI();

        var cam = m_Follow.transform;
        Vector3 backwards = -m_GameOffset.normalized; // same tilt as the game camera
        foreach (var p in stops)
        {
            if (m_Skip) break;
            caption.text = p.text;
            Vector3 target = p.point - backwards * ViewDistance;
            Quaternion look = Quaternion.LookRotation(p.point - target, Vector3.up);
            yield return Move(cam, target, look, TravelTime);
            float t = 0f;
            while (t < StillTime && !m_Skip) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // back to the character
        caption.text = "¡Ahora te toca a ti!";
        if (m_Follow.target != null && !m_Skip)
            yield return Move(cam, m_Follow.target.position + m_GameOffset, m_GameRotation, TravelTime);

        cam.rotation = m_GameRotation;
        if (m_Follow.target != null) cam.position = m_Follow.target.position + m_GameOffset;
        m_Follow.enabled = true;
        Destroy(caption.canvas.gameObject);
        ShowScreens();
        Time.timeScale = timeScaleBefore;
    }

    IEnumerator Move(Transform cam, Vector3 target, Quaternion rot, float duration)
    {
        Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
        float t = 0f;
        while (t < 1f && !m_Skip)
        {
            t += Time.unscaledDeltaTime / duration;
            float s = Mathf.SmoothStep(0f, 1f, t);
            cam.position = Vector3.Lerp(p0, target, s);
            cam.rotation = Quaternion.Slerp(r0, rot, s);
            yield return null;
        }
    }

    List<Stop> Stops()
    {
        var list = new List<Stop>();
        var delivery = FindAnyObjectByType<DeliveryPoint>();
        if (delivery != null)
        {
            Vector3 p = delivery.Chair != null ? delivery.Chair.position : delivery.transform.position;
            list.Add(new Stop { point = p + Vector3.up * 0.5f, text = "La silla del Año Viejo: aquí llevas las piezas para armarlo" });
        }
        AddStop(list, new[] { "artesano" }, "El Artesano: te da una pieza del Año Viejo");
        AddStop(list, new[] { "viajero", "negrito" }, "El Año Viejo Viajero: también tiene una pieza para ti");
        AddStop(list, new[] { "bailarin", "bailarín", "danzante" }, "El Año Viejo Bailarín: baila con él (ESPACIO) para ganar su pieza");
        return list;
    }

    static void AddStop(List<Stop> list, string[] names, string text)
    {
        Transform best = null;
        foreach (var npc in FindObjectsByType<NPCInteraction>(FindObjectsInactive.Exclude))
            if (Matches(npc.name, names)) { best = npc.transform; break; }
        if (best == null)
            foreach (var d in FindObjectsByType<DancerMiniGame>(FindObjectsInactive.Exclude))
                if (Matches(d.name, names)) { best = d.transform; break; }
        if (best == null)
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.GetComponentInChildren<Renderer>() != null && Matches(t.name, names) && !t.name.ToLowerInvariant().Contains("modelo")) { best = t; break; }
        if (best == null) return;
        list.Add(new Stop { point = best.position + Vector3.up * 1f, text = text });
    }

    static bool Matches(string name, string[] keys)
    {
        string n = name.ToLowerInvariant();
        foreach (var k in keys) if (n.Contains(k)) return true;
        return false;
    }

    // ---------- rewards (clothes, full sack, mask) upright ----------
    // The Meshy models have their own rotation that was lost when they were put in the pieces: that is why they
    // appeared lying down (the sack), facing the floor (the mask) or upside down. Here each reward is always
    // left upright the same way, no matter how the piece was rotated in the scene.
    static void StraightenRewards()
    {
        foreach (var piece in FindObjectsByType<CollectiblePiece>(FindObjectsInactive.Include))
        {
            Transform model = null;
            foreach (var t in piece.GetComponentsInChildren<Transform>(true))
                if (t.name == "Modelo 3D") { model = t; break; }
            if (model == null) continue;

            string kind = "";
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                var tex = m != null && m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m != null ? m.mainTexture : null);
                kind += (m != null ? m.name : "") + " " + (tex != null ? tex.name : "") + " ";
            }

            Quaternion rotation;
            if (kind.Contains("Careta")) rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(90f, 0f, 0f); // hat up, face towards the camera
            else if (kind.Contains("Costal") || kind.Contains("Clothes") || kind.Contains("Ropa")) rotation = Quaternion.Euler(-90f, 0f, 0f); // as the model comes: standing
            else continue;

            piece.transform.rotation = Quaternion.identity; // the piece itself not tilted (it only spins while floating)
            model.localRotation = rotation;
            if (model.GetComponent<UprightMask>() == null) model.gameObject.AddComponent<UprightMask>();
        }
    }

    // ---------- characters facing forward ----------
    static void CharactersLookAtPlayer()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (t.name.StartsWith("NPC_") && t.GetComponent<LookAtPlayer>() == null)
                t.gameObject.AddComponent<LookAtPlayer>();
    }

    // ---------- top scoreboard: "Piezas entregadas" should not stick to the timer ----------
    IEnumerator ArrangeScoreboard()
    {
        yield return null; // the GameManager has already written its texts
        TMP_Text pieces = null, timer = null;
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            var s = t.text ?? "";
            if (pieces == null && s.StartsWith("Piezas entregadas")) pieces = t;
            else if (timer == null && s.Contains("fantasma llega")) timer = t;
        }
        if (pieces != null)
        {
            float size = pieces.enableAutoSizing ? pieces.fontSizeMax : pieces.fontSize;
            pieces.enableAutoSizing = false;
            pieces.fontSize = size * 0.75f;
            pieces.horizontalAlignment = HorizontalAlignmentOptions.Right;
        }
        if (timer != null)
        {
            float size = timer.enableAutoSizing ? timer.fontSizeMax : timer.fontSize;
            timer.enableAutoSizing = false;
            timer.fontSize = size * 0.85f;
            timer.horizontalAlignment = HorizontalAlignmentOptions.Center;
        }
        // the timer goes on the left, under the "Regresar al mapa" button (away from "Piezas entregadas")
        if (timer != null)
        {
            Button back = null;
            foreach (var bt in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            {
                var tx = bt.GetComponentInChildren<TMP_Text>(true);
                if (tx != null && tx.text.ToLowerInvariant().Contains("regresar")) { back = bt; break; }
            }
            if (back != null)
            {
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                ((RectTransform)back.transform).GetWorldCorners(corners); // 0 = bottom left
                var r = timer.rectTransform;
                float scale = timer.canvas != null ? timer.canvas.scaleFactor : 1f;
                r.pivot = new Vector2(0f, 1f);
                r.position = corners[0] + new Vector3(0f, -10f * scale, 0f);
                timer.horizontalAlignment = HorizontalAlignmentOptions.Left;
                timer.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
    }

    // ---------- screen ----------
    void HideScreens()
    {
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; m_Hidden.Add(c); }
    }

    void ShowScreens()
    {
        foreach (var c in m_Hidden) if (c != null) c.enabled = true;
        m_Hidden.Clear();
    }

    TMP_Text BuildUI()
    {
        var cgo = new GameObject("UI Recorrido inicial", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = 0.5f;
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        // glass strip at the bottom with the place name
        var strip = new GameObject("Franja", typeof(RectTransform), typeof(Image));
        strip.transform.SetParent(cgo.transform, false);
        var fr = (RectTransform)strip.transform;
        fr.anchorMin = new Vector2(0.5f, 0f); fr.anchorMax = new Vector2(0.5f, 0f); fr.pivot = new Vector2(0.5f, 0f);
        fr.anchoredPosition = new Vector2(0, 30); fr.sizeDelta = new Vector2(860, 90);
        var img = strip.GetComponent<Image>();
        img.sprite = GuardianesTheme.PanelSprite; img.type = Image.Type.Sliced; img.color = Color.white;

        var tgo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(strip.transform, false);
        var tr = (RectTransform)tgo.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(30, 10); tr.offsetMax = new Vector2(-30, -10);
        var text = tgo.GetComponent<TextMeshProUGUI>();
        GuardianesTheme.StyleText(text, GuardianesTheme.FontRole.Heading);
        text.fontSize = 26; text.enableAutoSizing = true; text.fontSizeMin = 16; text.fontSizeMax = 26;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;

        // skip button
        var bgo = new GameObject("Saltar recorrido", typeof(RectTransform), typeof(Image), typeof(Button));
        bgo.transform.SetParent(cgo.transform, false);
        var br = (RectTransform)bgo.transform;
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 1f);
        br.anchoredPosition = new Vector2(-24, -24); br.sizeDelta = new Vector2(220, 52);
        var bl = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        bl.transform.SetParent(bgo.transform, false);
        var blr = (RectTransform)bl.transform; blr.anchorMin = Vector2.zero; blr.anchorMax = Vector2.one; blr.offsetMin = blr.offsetMax = Vector2.zero;
        var bt = bl.GetComponent<TextMeshProUGUI>(); bt.text = "Saltar recorrido"; bt.fontSize = 18; bt.alignment = TextAlignmentOptions.Center;
        var button = bgo.GetComponent<Button>();
        button.onClick.AddListener(() => m_Skip = true);
        GuardianesTheme.StyleButton(button, GuardianesTheme.ButtonStyle.Secondary);
        return text;
    }
}
