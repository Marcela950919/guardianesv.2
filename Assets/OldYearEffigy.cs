using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Assembles the Año Viejo (old-year effigy) little by little at the delivery point. It has two modes:
///
/// - Stack on the chair: each piece the player delivers (clothes, sack, mask) stays placed
///   on the empty chair. When all are delivered, the complete Año Viejo appears with a bounce and the chair
///   and the stacked pieces hide.
/// - Fill parts: the clothes start empty and flattened and fill with sawdust with each delivery.
///
/// The "Año Viejo > Connect 3D models" menu sets it up in the scene. If it is not in the
/// scene, it adds itself in "Fill parts" mode with the GameManager's complete Año Viejo.
/// </summary>
public class OldYearEffigy : MonoBehaviour
{
    public enum Mode { FillParts, StackOnChair }

    [Tooltip("Stack on the chair: delivered pieces stay on the chair. Fill parts: the clothes fill up with each delivery.")]
    [FormerlySerializedAs("modo")] public Mode mode = Mode.FillParts;

    [Header("Stack on the chair")]
    [Tooltip("Where delivered pieces are placed (on the chair seat).")]
    [FormerlySerializedAs("puntoApilar")] public Transform stackPoint;
    [Tooltip("Height between one stacked piece and the next.")]
    [FormerlySerializedAs("separacionApilado")] public float stackSpacing = 0.3f;
    [Tooltip("Size of the stacked piece compared to its size on the ground.")]
    [FormerlySerializedAs("escalaApilado")] [Range(0.2f, 1.5f)] public float stackScale = 0.7f;
    [Tooltip("Seconds the complete Año Viejo takes to appear with its bounce.")]
    [FormerlySerializedAs("duracionAparicion")] [Min(0.05f)] public float appearDuration = 0.8f;

    [Header("Fill parts (bottom to top)")]
    [Tooltip("Garments that fill with sawdust. If empty, the GameManager's complete Año Viejo is used.")]
    [FormerlySerializedAs("partes")] public Transform[] parts;
    [Tooltip("How flattened the empty clothes look (1 = normal size).")]
    [FormerlySerializedAs("altoVacia")] [Range(0.02f, 1f)] public float emptyHeight = 0.12f;
    [Tooltip("How spread out the empty clothes look on the ground (1 = normal size).")]
    [FormerlySerializedAs("anchoVacia")] [Range(1f, 1.6f)] public float emptyWidth = 1.2f;
    [Tooltip("The first garment looks empty from the start, so the player knows where the Año Viejo is assembled.")]
    [FormerlySerializedAs("mostrarPrimeraVacia")] public bool showFirstEmpty = true;
    [Tooltip("If you use your own garments, hides the GameManager's complete Año Viejo so both are not shown.")]
    [FormerlySerializedAs("ocultarModeloCompletoAlGanar")] public bool hideFullModelOnWin = true;

    [Header("Animation")]
    [FormerlySerializedAs("duracionRelleno")] [Min(0.05f)] public float fillDuration = 0.7f;
    [Tooltip("How much it overshoots when growing before settling.")]
    [FormerlySerializedAs("rebote")] [Range(0f, 0.5f)] public float bounce = 0.18f;
    [Tooltip("Degrees it wobbles when appearing or filling.")]
    [FormerlySerializedAs("bamboleo")] [Range(0f, 25f)] public float wobble = 8f;

    [Header("Effects (optional)")]
    [Tooltip("Sawdust particles when a piece is placed or filled (prefab or scene object).")]
    [FormerlySerializedAs("efectoAserrin")] public ParticleSystem sawdustEffect;
    [FormerlySerializedAs("sonidoRelleno")] public AudioClip fillSound;
    [Tooltip("If empty, the GameManager's AudioSource is used.")]
    public AudioSource audioSource;

    class Part
    {
        public Transform t;
        public Vector3 scale;
        public Quaternion rotation;
        public float baseY;     // floor height of the finished garment: the garment inflates from there
        public int upAxis;      // local axis (0 x, 1 y, 2 z) pointing up in the world
        public float fill;
        public Coroutine animation;
    }

    class TrackedPiece
    {
        public GameObject piece;
        public Transform visual;
        public Vector3 worldScale;
        public bool seen;
        public bool delivered;
    }

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    GameManager m_GM;
    bool m_Ready;
    int m_Delivered;

    // Fill parts
    Part[] m_Parts;
    bool m_UsesFullModel;

    // Stack on the chair
    readonly List<TrackedPiece> m_Tracked = new List<TrackedPiece>();
    readonly List<GameObject> m_Stacked = new List<GameObject>();
    Vector3 m_FullModelScale = Vector3.one;
    bool m_Completed;

    // ---------- Adds itself in the Año Viejo scene ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (FindAnyObjectByType<OldYearEffigy>(FindObjectsInactive.Include) != null) return;
        var gm = FindAnyObjectByType<GameManager>();
        if (gm == null || gm.fullAnoViejoModel == null) return;
        new GameObject("AnoViejoArmable").AddComponent<OldYearEffigy>();
    }

    // ---------- Setup ----------

    void Start() => StartCoroutine(Prepare());

    IEnumerator Prepare()
    {
        yield return null; // waits for the GameManager to finish its Start (it hides the complete Año Viejo there)

        m_GM = GameManager.instance != null ? GameManager.instance : FindAnyObjectByType<GameManager>();
        if (m_GM == null) { enabled = false; yield break; }
        if (audioSource == null) audioSource = m_GM.audioSource;

        if (mode == Mode.StackOnChair) PrepareStacking();
        else if (!PrepareParts()) { enabled = false; yield break; }

        m_Delivered = m_GM.Delivered;
        m_Ready = true;
    }

    void PrepareStacking()
    {
        if (stackPoint == null) stackPoint = transform;
        FitToChair();
        if (m_GM.fullAnoViejoModel != null) m_FullModelScale = m_GM.fullAnoViejoModel.transform.localScale;

        foreach (var cp in FindObjectsByType<CollectiblePiece>(FindObjectsInactive.Include))
        {
            var visual = cp.transform.Find("Modelo 3D");
            if (visual == null) visual = cp.transform;
            m_Tracked.Add(new TrackedPiece
            {
                piece = cp.gameObject,
                visual = visual,
                worldScale = visual.lossyScale, // size on the ground, before the player carries it
                seen = cp.gameObject.activeInHierarchy,
            });
        }
    }

    bool PrepareParts()
    {
        if (parts == null || parts.Length == 0)
        {
            if (m_GM.fullAnoViejoModel == null) return false;
            parts = new[] { m_GM.fullAnoViejoModel.transform };
            m_UsesFullModel = true;
        }

        m_Parts = new Part[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var t = parts[i];
            if (t == null) continue;
            t.gameObject.SetActive(true); // active to measure its real size
            m_Parts[i] = new Part
            {
                t = t,
                scale = t.localScale,
                rotation = t.localRotation,
                baseY = Bottom(t),
                upAxis = UpAxis(t),
            };
            Apply(m_Parts[i], 0f, 0f);
            t.gameObject.SetActive(i == 0 && showFirstEmpty);
        }
        Recalculate();
        return true;
    }

    // ---------- Each delivery ----------

    void Update()
    {
        if (!m_Ready || m_GM == null) return;

        if (mode == Mode.StackOnChair)
        {
            CheckDeliveries();
            if (m_GM.HasWon && !m_Completed) StartCoroutine(Complete());
            return;
        }

        if (m_GM.Delivered != m_Delivered)
        {
            m_Delivered = m_GM.Delivered;
            Recalculate();
        }

        if (m_GM.HasWon && !m_UsesFullModel && hideFullModelOnWin &&
            m_GM.fullAnoViejoModel != null && m_GM.fullAnoViejoModel.activeSelf)
            m_GM.fullAnoViejoModel.SetActive(false);
    }

    // ---------- Stack on the chair ----------

    /// <summary>A piece that was in the game and disappears is a delivered piece: it is placed on the chair.</summary>
    void CheckDeliveries()
    {
        foreach (var s in m_Tracked)
        {
            if (s.delivered || s.piece == null) continue;
            if (s.piece.activeInHierarchy) { s.seen = true; continue; }
            if (!s.seen) continue; // not won yet (it is hidden)
            s.delivered = true;
            Stack(s);
        }
    }

    void Stack(TrackedPiece s)
    {
        if (s.visual == null) return;
        var copy = Instantiate(s.visual.gameObject);
        copy.name = "Apilada - " + s.piece.name;
        copy.SetActive(true);

        // only what is visible stays: no pickup, floating or collisions
        foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
            foreach (var m in r.materials) // removes the golden "piece to pick up" glow
            {
                if (!m.HasProperty(EmissionId)) continue;
                m.SetColor(EmissionId, Color.black);
                m.DisableKeyword("_EMISSION");
            }
        }

        Vector3 scale = s.worldScale * stackScale;
        Vector3 where = stackPoint.position + Vector3.up * (m_Stacked.Count * stackSpacing);
        copy.transform.SetPositionAndRotation(where, Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * stackPoint.rotation);
        m_Stacked.Add(copy);

        PlayEffects(where);
        StartCoroutine(Grow(copy.transform, scale, fillDuration));
    }

    /// <summary>
    /// If the chair was moved or resized, the pieces are stacked on it and the complete Año Viejo
    /// appears right there, facing the same way and with the same size as the chair.
    /// </summary>
    void FitToChair()
    {
        var point = FindAnyObjectByType<DeliveryPoint>();
        Transform chair = point != null ? point.Chair : null;
        if (chair == null) return;
        if (!MeshBounds(chair, out var bs)) return;

        // seat: a little above the middle of the chair
        stackPoint.position = new Vector3(bs.center.x, bs.min.y + bs.size.y * 0.5f + bs.size.y * 0.3f, bs.center.z);
        stackPoint.rotation = chair.rotation;

        var full = m_GM.fullAnoViejoModel;
        if (full == null) return;
        var t = full.transform;
        var model = t.Find("Modelo 3D");
        // same rotation as the chair (the complete model comes with its own chair)
        if (model != null) t.rotation = chair.rotation * Quaternion.Inverse(model.localRotation);
        // same size: the seated Año Viejo is 1.45 times as tall as the chair alone
        if (MeshBounds(t, out var bc) && bc.size.y > 0.001f)
            t.localScale *= bs.size.y * (SeatedHeightOverChair) / bc.size.y;
        // same place: centered on the chair and resting on the same floor
        if (MeshBounds(t, out bc))
            t.position += new Vector3(bs.center.x - bc.center.x, bs.min.y - bc.min.y, bs.center.z - bc.center.z);
    }

    const float SeatedHeightOverChair = 1.45f / 0.95f;

    /// <summary>Space taken by an object's meshes (works even if it is inactive).</summary>
    static bool MeshBounds(Transform root, out Bounds b)
    {
        b = default;
        bool any = false;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || !r.enabled) continue;
            var lb = mf.sharedMesh.bounds;
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return any;
    }

    IEnumerator Complete()
    {
        m_Completed = true;
        foreach (var a in m_Stacked) if (a != null) a.SetActive(false);

        var full = m_GM.fullAnoViejoModel;
        if (full == null) yield break;
        full.SetActive(true);
        PlayEffects(full.transform.position + Vector3.up * 0.5f);
        yield return Grow(full.transform, m_FullModelScale, appearDuration);
    }

    /// <summary>Makes an object appear from very small, overshooting a little and settling.</summary>
    IEnumerator Grow(Transform t, Vector3 finalScale, float duration)
    {
        if (t == null) yield break;
        Quaternion rot = t.rotation;
        for (float k = 0f; k < 1f; k += Time.deltaTime / duration)
        {
            if (t == null) yield break;
            float eased = 1f - Mathf.Pow(1f - k, 3f);
            float value = eased + Mathf.Sin(k * Mathf.PI) * bounce;
            t.localScale = finalScale * Mathf.Max(0.01f, value);
            t.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * wobble * (1f - k));
            yield return null;
        }
        if (t == null) yield break;
        t.localScale = finalScale;
        t.rotation = rot;
    }

    // ---------- Fill parts ----------

    /// <summary>Spreads the delivered pieces among the garments: they fill one after another.</summary>
    void Recalculate()
    {
        int total = Mathf.Max(1, m_GM.Total);
        float filled = (float)m_Delivered / total * m_Parts.Length;
        for (int i = 0; i < m_Parts.Length; i++)
        {
            var p = m_Parts[i];
            if (p == null) continue;
            float target = Mathf.Clamp01(filled - i);
            if (target > p.fill + 0.001f)
            {
                if (p.animation != null) StopCoroutine(p.animation);
                p.animation = StartCoroutine(Fill(p, target));
            }
        }
    }

    IEnumerator Fill(Part p, float target)
    {
        p.t.gameObject.SetActive(true);
        float from = p.fill;
        p.fill = target;
        PlayEffects(new Vector3(p.t.position.x, Bottom(p.t) + 0.3f, p.t.position.z));

        for (float t = 0f; t < 1f; t += Time.deltaTime / fillDuration)
        {
            // inflates fast, overshoots a little and settles
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float value = from + (target - from) * eased + Mathf.Sin(t * Mathf.PI) * bounce * (target - from);
            float tilt = Mathf.Sin(t * Mathf.PI * 4f) * wobble * (1f - t);
            Apply(p, value, tilt);
            yield return null;
        }
        Apply(p, target, 0f);
        p.animation = null;
    }

    /// <summary>Sets the garment to a fill level (0 empty and flattened, 1 full), resting on the ground.</summary>
    void Apply(Part p, float fill, float tilt)
    {
        float height = Mathf.LerpUnclamped(emptyHeight, 1f, fill);
        float width = Mathf.LerpUnclamped(emptyWidth, 1f, fill);
        var factor = new Vector3(width, width, width);
        factor[p.upAxis] = height;

        p.t.localRotation = p.rotation * Quaternion.Euler(0f, 0f, tilt);
        p.t.localScale = Vector3.Scale(p.scale, factor);

        // it should not float or sink: its bottom stays where the finished garment's bottom was
        p.t.position += Vector3.up * (p.baseY - Bottom(p.t));
    }

    // ---------- Helpers ----------

    static float Bottom(Transform t)
    {
        bool any = false;
        Bounds b = default;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return any ? b.min.y : t.position.y;
    }

    static int UpAxis(Transform t)
    {
        float x = Mathf.Abs(Vector3.Dot(t.right, Vector3.up));
        float y = Mathf.Abs(Vector3.Dot(t.up, Vector3.up));
        float z = Mathf.Abs(Vector3.Dot(t.forward, Vector3.up));
        return y >= x && y >= z ? 1 : (x >= z ? 0 : 2);
    }

    void PlayEffects(Vector3 where)
    {
        if (audioSource != null && fillSound != null) audioSource.PlayOneShot(fillSound);
        if (sawdustEffect == null) return;

        if (sawdustEffect.gameObject.scene.IsValid())
        {
            sawdustEffect.transform.position = where; // scene object: it is moved and played
            sawdustEffect.Play(true);
        }
        else
        {
            var fx = Instantiate(sawdustEffect, where, Quaternion.identity); // prefab
            fx.Play(true);
            Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax + 0.5f);
        }
    }
}
