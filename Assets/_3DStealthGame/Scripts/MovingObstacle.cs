using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Obstacle that goes back and forth between two points (for example a rolling styrofoam block).
/// If it hits the player it pushes them and, if they were carrying a piece, the piece is dropped and goes back to its place.
/// If it finds something solid on its way (a table, a character, the player), it bounces and turns back
/// instead of going through it.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class MovingObstacle : MonoBehaviour
{
    [Tooltip("How far it moves from its starting position (there and back).")]
    [FormerlySerializedAs("recorrido")] public Vector3 path = new Vector3(8f, 0f, 0f);
    [Tooltip("Speed in meters per second.")]
    [FormerlySerializedAs("velocidad")] public float speed = 3f;
    [Tooltip("Pause at each end, in seconds.")]
    [FormerlySerializedAs("pausa")] public float pause = 0.6f;
    [Tooltip("Spins while moving, like a rolling log (degrees per meter). 0 = no spin.")]
    [FormerlySerializedAs("giroPorMetro")] public float spinPerMeter = 0f;
    [Tooltip("Local axis it rolls around.")]
    [FormerlySerializedAs("ejeDeGiro")] public Vector3 spinAxis = Vector3.up;
    [Tooltip("Offset so not every obstacle moves the same way (0 to 1).")]
    [FormerlySerializedAs("desfase")] [Range(0f, 1f)] public float phaseOffset = 0f;
    [Tooltip("If on, it goes up and down with the terrain so it does not float or sink.")]
    [FormerlySerializedAs("seguirTerreno")] public bool followTerrain = true;
    [Tooltip("Height above the terrain (for example, the log radius).")]
    [FormerlySerializedAs("alturaSobreSuelo")] public float heightAboveGround = 0.45f;
    [Tooltip("Bounces and turns back when there is something solid ahead (tables, characters, the player).")]
    [FormerlySerializedAs("rebotarConObstaculos")] public bool bounceOnObstacles = true;

    [Header("Hitting the player")]
    [FormerlySerializedAs("fuerzaEmpuje")] public float pushForce = 7f;
    [FormerlySerializedAs("mensaje")] [TextArea] public string message = "¡Te golpeó un tronco! La pieza volvió a su lugar";

    Rigidbody m_Rb;
    Vector3 m_Start;
    Quaternion m_StartRotation;
    float m_Pos;          // 0 = start, 1 = end of the path
    float m_Dir = 1f;     // 1 = going, -1 = coming back
    float m_Wait;
    float m_AccumulatedSpin;
    float m_LastHit = -10f;
    readonly HashSet<Collider> m_OwnColliders = new HashSet<Collider>();
    readonly HashSet<Collider> m_TouchingAtStart = new HashSet<Collider>();
    static readonly Collider[] s_Found = new Collider[24];
    float m_HalfLength;   // half the block length along its axis (it is a cylinder lying down)
    float m_Min = 0f, m_Max = 1f; // part of the path free of obstacles

    void Awake()
    {
        m_Rb = GetComponent<Rigidbody>();
        m_Rb.isKinematic = true;
        m_Rb.interpolation = RigidbodyInterpolation.Interpolate;
        m_Start = transform.position;
        m_StartRotation = transform.rotation;
        foreach (var c in GetComponentsInChildren<Collider>(true)) m_OwnColliders.Add(c);

        // the offset starts each obstacle at a different point of the path
        float d = phaseOffset * 2f;
        if (d <= 1f) { m_Pos = d; m_Dir = 1f; } else { m_Pos = 2f - d; m_Dir = -1f; }

        AlignModel();
        if (clearThingsInTheWay) ClearPath();
    }

    /// <summary>
    /// The block drawing (its 3D model) is laid along the spin axis and centered,
    /// so it rolls straight and does not wobble (like a propeller) even if it was rotated in the scene.
    /// </summary>
    void AlignModel()
    {
        Vector3 axis = transform.TransformDirection(spinAxis.sqrMagnitude > 0.0001f ? spinAxis.normalized : Vector3.forward);
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.transform == transform || mf.sharedMesh == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            var t = mf.transform;
            var mb = mf.sharedMesh.bounds;
            Vector3 size = Vector3.Scale(mb.size, t.lossyScale);
            Vector3 localLength = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            Vector3 length = t.TransformDirection(localLength);
            if (Vector3.Dot(length, axis) < 0f) length = -length;
            t.rotation = Quaternion.FromToRotation(length, axis) * t.rotation;
            // its center on the block axis
            Vector3 center = t.TransformPoint(mb.center);
            t.position += transform.position - center;
        }
    }

    [Tooltip("At start, moves aside the furniture and decorations in the block's way, so it does not go through them.")]
    [FormerlySerializedAs("correrCosasDelCamino")] public bool clearThingsInTheWay = true;

    /// <summary>Workshop furniture and sawdust decorations (bags, radio, boards) that can be moved aside.</summary>
    static List<Transform> MovableThings()
    {
        var list = new List<Transform>();
        foreach (var root in SceneRoots())
        {
            if (root.name != "Taller") continue;
            foreach (Transform zone in root.transform)
            {
                if (zone.GetComponent<Renderer>() != null || zone.name.Contains("Edificio")) continue;
                foreach (Transform furniture in zone) list.Add(furniture);
            }
        }
        foreach (var trip in FindObjectsByType<TripObstacle>(FindObjectsInactive.Exclude))
            foreach (Transform child in trip.transform)
                // decorations only: whatever has a collider (the zone that makes the piece drop) stays in place
                if (child.name != "Modelo 3D" && child.GetComponentInChildren<Renderer>() != null && child.GetComponentInChildren<Collider>(true) == null) list.Add(child);
        list.RemoveAll(t => t.GetComponentInChildren<MovingObstacle>(true) != null || t.GetComponentInChildren<CollectiblePiece>(true) != null);
        return list;
    }

    static IEnumerable<Transform> SceneRoots()
    {
        foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) yield return g.transform;
    }

    static bool VisibleBounds(Transform t, out Bounds b)
    {
        b = default; bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }

    /// <summary>Moves aside whatever is inside the strip where the block rolls.</summary>
    void ClearPath()
    {
        Vector3 dir = path; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

        if (!VisibleBounds(transform, out var own)) return;
        float halfLength = Mathf.Max(Radius(), Mathf.Max(own.extents.x, own.extents.z) * 0.9f);
        Vector3 axis = transform.TransformDirection(spinAxis.sqrMagnitude > 0.0001f ? spinAxis.normalized : Vector3.forward);
        axis.y = 0f; axis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.forward;

        Vector3 p0 = Center(PositionAt(0f)), p1 = Center(PositionAt(1f));
        float halfWidth = Mathf.Abs(Vector3.Dot(axis, perp)) * halfLength + Radius() + 0.25f;
        float extraLength = Mathf.Abs(Vector3.Dot(axis, dir)) * halfLength + Radius() + 0.25f;
        float c = Vector3.Dot(p0, perp);
        float d0 = Mathf.Min(Vector3.Dot(p0, dir), Vector3.Dot(p1, dir)) - extraLength;
        float d1 = Mathf.Max(Vector3.Dot(p0, dir), Vector3.Dot(p1, dir)) + extraLength;
        float y = p0.y;

        foreach (var thing in MovableThings())
        {
            if (!VisibleBounds(thing, out var b)) continue;
            if (b.max.y < y - Radius() * 0.6f || b.min.y > y + Radius() * 2f) continue; // flat on the floor or up high
            if (b.size.x > 8f || b.size.z > 8f) continue; // something very big: better not to move it
            float pMin = float.MaxValue, pMax = float.MinValue, qMin = float.MaxValue, qMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, 0f, (i & 2) == 0 ? b.min.z : b.max.z);
                float pp = Vector3.Dot(corner, perp), qq = Vector3.Dot(corner, dir);
                pMin = Mathf.Min(pMin, pp); pMax = Mathf.Max(pMax, pp); qMin = Mathf.Min(qMin, qq); qMax = Mathf.Max(qMax, qq);
            }
            if (qMax < d0 || qMin > d1 || pMax < c - halfWidth || pMin > c + halfWidth) continue;
            float shift = (pMin + pMax) * 0.5f >= c ? (c + halfWidth) - pMin : (c - halfWidth) - pMax;
            thing.position += perp * shift;
        }
        Physics.SyncTransforms();
    }

    void Start()
    {
        // whatever it already touched at the start (for example the workshop floor) does not make it bounce
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in GetComponentsInChildren<Renderer>()) if (r.enabled) b.Encapsulate(r.bounds);
        m_HalfLength = Mathf.Max(Radius(), Mathf.Max(b.extents.x, b.extents.z) * 0.9f);
        int n = Contacts(PositionAt(m_Pos));
        for (int i = 0; i < n; i++) m_TouchingAtStart.Add(s_Found[i]);
        ComputeFreeStretch();
        m_Rb.position = PositionAt(m_Pos);
    }

    /// <summary>
    /// Shortens the path so the block never reaches anything in its way
    /// (tables, characters, walls), even without a collider. It is measured with what is visible.
    /// </summary>
    void ComputeFreeStretch()
    {
        float length = path.magnitude;
        if (length < 0.01f) return;
        var obstacles = new List<Bounds>();
        foreach (var r in FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
            if (r.transform.IsChildOf(transform)) continue;
            if (r.GetComponentInParent<MovingObstacle>() != null || r.GetComponentInParent<CollectiblePiece>(true) != null) continue;
            if (r.GetComponentInParent<TripObstacle>() != null) continue; // spilled sawdust can be stepped on
            var root = r.transform.root;
            if (root.CompareTag("Player") || r.CompareTag("Player")) continue;
            obstacles.Add(r.bounds);
        }
        float y = Center(PositionAt(m_Pos)).y;
        obstacles.RemoveAll(b => b.max.y < y - Radius() * 0.5f || b.min.y > y + Radius() * 2f); // floor or things up high

        // whatever already touches where it starts does not count (otherwise the block would have nowhere to move)
        obstacles.RemoveAll(o => BoxAt(m_Pos).Intersects(o));
        float step = 0.1f / length, margin = 0.15f / length;
        float t = m_Pos;
        while (t < 1f) { float next = Mathf.Min(1f, t + step); if (TouchesAny(next, obstacles)) { t = Mathf.Max(m_Pos, t - margin); break; } t = next; }
        m_Max = t;
        t = m_Pos;
        while (t > 0f) { float next = Mathf.Max(0f, t - step); if (TouchesAny(next, obstacles)) { t = Mathf.Min(m_Pos, t + margin); break; } t = next; }
        m_Min = t;
    }

    bool TouchesAny(float t, List<Bounds> obstacles)
    {
        var box = BoxAt(t);
        foreach (var b in obstacles) if (box.Intersects(b)) return true;
        return false;
    }

    Bounds BoxAt(float t)
    {
        Vector3 c = Center(PositionAt(t));
        Vector3 axis = transform.TransformDirection(spinAxis.sqrMagnitude > 0.0001f ? spinAxis.normalized : Vector3.forward);
        axis.y = 0f; axis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.forward;
        float h = Mathf.Max(0f, m_HalfLength - Radius()), r = Radius();
        return new Bounds(c, new Vector3(Mathf.Abs(axis.x) * h * 2f + r * 2f, r * 2f, Mathf.Abs(axis.z) * h * 2f + r * 2f));
    }

    void FixedUpdate()
    {
        float length = path.magnitude;
        if (length < 0.01f) return;
        if (m_Wait > 0f) { m_Wait -= Time.fixedDeltaTime; return; }

        // starts and stops smoothly near the ends
        if (m_Max - m_Min < 0.001f) return; // it has nowhere to roll
        float near = Mathf.Min(m_Pos - m_Min, m_Max - m_Pos) * length;
        float factor = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(near / 1.2f));
        float next = Mathf.Clamp(m_Pos + m_Dir * speed * factor * Time.fixedDeltaTime / length, m_Min, m_Max);

        Vector3 target = PositionAt(next);
        if (bounceOnObstacles && IsBlocked(target))
        {
            m_Dir = -m_Dir;
            m_Wait = pause * 0.5f;
            return;
        }

        float advance = (next - m_Pos) * length;
        m_Pos = next;
        m_Rb.MovePosition(target);
        if (spinPerMeter != 0f)
        {
            m_AccumulatedSpin += advance * spinPerMeter;
            m_Rb.MoveRotation(m_StartRotation * Quaternion.AngleAxis(m_AccumulatedSpin, spinAxis));
        }

        if (m_Pos >= m_Max || m_Pos <= m_Min) { m_Dir = m_Pos >= m_Max ? -1f : 1f; m_Wait = pause; }
    }

    Vector3 PositionAt(float t)
    {
        Vector3 p = m_Start + path * t;
        var ter = Terrain.activeTerrain;
        if (followTerrain && ter != null)
        {
            p.y = Mathf.Max(ter.SampleHeight(p) + ter.transform.position.y, FlatFloor(p, ter.transform.position.y - 1f)) + heightAboveGround;
            // if it was placed higher in the scene (for example on a platform), it never goes below that height
            p.y = Mathf.Max(p.y, m_Start.y);
        }
        return p;
    }

    // colored floors (flat platforms over the terrain): the block rolls on top of them, not through them
    static List<Bounds> s_Floors;
    static string s_FloorsScene;

    static float FlatFloor(Vector3 p, float minimum)
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        if (s_Floors == null || s_FloorsScene != scene)
        {
            s_FloorsScene = scene;
            s_Floors = new List<Bounds>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is SkinnedMeshRenderer) continue;
                var b = r.bounds;
                if (b.size.y < 0.3f && b.size.x > 3f && b.size.z > 3f && b.max.y < 1f) s_Floors.Add(b);
            }
        }
        float y = minimum;
        foreach (var b in s_Floors)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) y = Mathf.Max(y, b.max.y);
        return y;
    }

    float Radius() => Mathf.Max(0.2f, heightAboveGround * 0.9f);
    Vector3 Center(Vector3 pos) => pos + Vector3.up * (Radius() * 0.15f);

    /// <summary>What the block (a capsule along its axis) would touch if it were at that position.</summary>
    int Contacts(Vector3 pos)
    {
        Vector3 c = Center(pos);
        Vector3 axis = transform.TransformDirection(spinAxis.sqrMagnitude > 0.0001f ? spinAxis.normalized : Vector3.forward);
        axis.y = 0f;
        if (axis.sqrMagnitude < 0.0001f) axis = Vector3.forward;
        axis.Normalize();
        float h = Mathf.Max(0f, m_HalfLength - Radius());
        return Physics.OverlapCapsuleNonAlloc(c - axis * h, c + axis * h, Radius(), s_Found, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Is there something solid where it is going to be? (the floor and what it touched at the start do not count)</summary>
    bool IsBlocked(Vector3 target)
    {
        Vector3 center = Center(target);
        int n = Contacts(target);
        for (int i = 0; i < n; i++)
        {
            var c = s_Found[i];
            if (c == null || m_OwnColliders.Contains(c) || m_TouchingAtStart.Contains(c)) continue;
            if (c is TerrainCollider) continue;
            if (c.bounds.max.y < center.y - Radius() * 0.5f) continue; // floor or something low
            if (c.CompareTag("Player")) Hit(c);
            return true;
        }
        return false;
    }

    void OnCollisionEnter(Collision c) => Hit(c.collider);
    void OnTriggerEnter(Collider c) => Hit(c);

    void Hit(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time - m_LastHit < 1f) return;
        m_LastHit = Time.time;
        var rb = other.attachedRigidbody;
        Vector3 where = rb != null ? rb.position : other.transform.position;
        if (rb != null)
        {
            Vector3 dir = rb.position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            rb.linearVelocity = dir.normalized * pushForce + Vector3.up * 2.5f;
        }
        // the piece falls where the player was when hit
        if (GameManager.instance != null) GameManager.instance.DropPieces(message, where);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? m_Start : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(a, a + path);
        Gizmos.DrawWireSphere(a + path, 0.3f);
    }
}
