using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Place where the Año Viejo is assembled: entering with pieces delivers all of them.
/// If the chair ("Silla (modelo 3D)") is inside this object, the delivery zone follows the chair:
/// you can move the chair anywhere and the pieces are delivered there.
/// </summary>
[RequireComponent(typeof(Collider))]
public class DeliveryPoint : MonoBehaviour
{
    [Tooltip("Where the pieces fly when delivered. If empty, to the chair (or the center of this point).")]
    [FormerlySerializedAs("destino")] public Transform target;

    [Tooltip("Minimum size of the delivery zone around the chair, in meters.")]
    [FormerlySerializedAs("tamanoZona")] public float zoneSize = 3.5f;

    [Tooltip("The chair faces the camera (front view, like the character) and the sign stays behind it.")]
    [FormerlySerializedAs("sillaDeFrente")] public bool chairFacesCamera = true;

    [Tooltip("Extra chair rotation in degrees, in case it looks backwards (try 0 or 180). The seated Año Viejo turns with it.")]
    [FormerlySerializedAs("giroDeLaSilla")] public float chairRotation = 0f;

    [Tooltip("The chair has the same height, width and depth scale (otherwise it looks squashed).")]
    [FormerlySerializedAs("sillaProporcionada")] public bool proportionalChair = true;

    [Tooltip("Width of the sign in meters.")]
    [FormerlySerializedAs("anchoDelLetrero")] public float signWidth = 3.2f;

    [Tooltip("How much the sign leans back so it reads well from the camera (degrees).")]
    [FormerlySerializedAs("inclinacionLetrero")] public float signTilt = 20f;

    /// <summary>The Año Viejo chair, if it is inside this point.</summary>
    public Transform Chair { get; private set; }

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Awake()
    {
        Chair = transform.Find("Silla (modelo 3D)");
        if (Chair == null) { var g = GameObject.Find("Silla (modelo 3D)"); if (g != null) Chair = g.transform; }
        if (Chair == null) return;
        if (target == null) target = Chair;
        if (chairFacesCamera) FaceCamera();

        // the delivery zone stays where the chair is, even if it was moved
        if (TryGetComponent<BoxCollider>(out var zone))
        {
            Vector3 local = transform.InverseTransformPoint(Chair.position);
            zone.center = new Vector3(local.x, zone.center.y, local.z);
            Vector3 scale = transform.lossyScale;
            float minimum = zoneSize / Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
            zone.size = new Vector3(Mathf.Max(zone.size.x, minimum), zone.size.y, Mathf.Max(zone.size.z, minimum));
        }
    }

    /// <summary>The chair faces the camera and the sign stays behind the chair, facing the camera.</summary>
    void FaceCamera()
    {
        var cam = Camera.main;
        Vector3 towardsCamera = cam != null ? -cam.transform.forward : Vector3.back;
        towardsCamera.y = 0f;
        if (towardsCamera.sqrMagnitude < 0.0001f) towardsCamera = Vector3.back;
        towardsCamera.Normalize();

        if (proportionalChair)
        {
            float floorBefore = FloorOf(Chair);
            Vector3 e = Chair.localScale;
            Chair.localScale = Vector3.one * ((Mathf.Abs(e.x) + Mathf.Abs(e.z)) * 0.5f);
            // keep it on the floor after changing its height
            Chair.position += Vector3.up * (floorBefore - FloorOf(Chair));
        }

        // the chair faces the camera; chairRotation allows flipping it
        Chair.rotation = Quaternion.LookRotation(towardsCamera, Vector3.up) * Quaternion.Euler(0f, chairRotation, 0f);

        var sign = transform.Find("Letrero");
        if (sign == null) return;
        var b = BoundsOf(Chair);

        // standing, facing the camera, slightly tilted back
        sign.rotation = Quaternion.LookRotation(-towardsCamera, Vector3.up) * Quaternion.Euler(Mathf.Abs(signTilt), 0f, 0f);

        // fixed size: it should not cover the chair or the building
        float height = 0.8f;
        var text = sign.GetComponentInChildren<TMPro.TMP_Text>();
        if (text != null)
        {
            text.ForceMeshUpdate();
            Vector3 size = text.textBounds.size;
            float scaleX = Mathf.Abs(text.transform.lossyScale.x);
            if (size.x > 0.01f && scaleX > 0f)
            {
                float factor = signWidth / (size.x * scaleX);
                sign.localScale *= factor;
                height = size.y * Mathf.Abs(text.transform.lossyScale.y);
            }
        }
        // behind the chair and above it, without covering it
        float back = Mathf.Max(b.extents.x, b.extents.z) + 0.35f;
        sign.position = new Vector3(b.center.x, b.max.y + 0.35f + height * 0.5f, b.center.z) - towardsCamera * back;
    }

    static float FloorOf(Transform root) => BoundsOf(root).min.y;

    /// <summary>Space taken by the meshes (computed from the mesh, it does not depend on them being drawn yet).</summary>
    static Bounds BoundsOf(Transform root)
    {
        var b = new Bounds(root.position, Vector3.zero);
        bool any = false;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = mf.transform.TransformPoint(corner);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    void OnTriggerEnter(Collider other) => Deliver(other);
    void OnTriggerStay(Collider other) => Deliver(other); // in case a piece is picked up while inside

    void Deliver(Collider other)
    {
        if (!other.CompareTag("Player") || GameManager.instance == null || GameManager.instance.Carried == 0) return;
        GameManager.instance.DeliverPieces(target != null ? target : transform);
    }
}
