using UnityEngine;

public class PieceHighlight : MonoBehaviour
{
    [Header("Float and spin")]
    public float floatAmplitude = 0.15f;
    public float floatFrequency = 2.5f;
    public float rotateSpeed = 60f;

    [Header("Emission glow (optional)")]
    public bool pulseEmission = true;
    public Color emissionColor = new Color(1f, 0.8f, 0.2f); // warm gold
    public float minIntensity = 0.5f;
    public float maxIntensity = 2.0f;
    public float pulseSpeed = 3f;

    private Vector3 startPos;
    private Material matInstance;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void OnEnable()
    {
        // when activated again (for example, if the piece fell somewhere else) it floats from its new position
        startPos = transform.position;
        RaiseAboveWhatIsBelow();
    }

    private void Start()
    {
        startPos = transform.position;
        RaiseAboveWhatIsBelow();

        // the first visible renderer (the original shape may be hidden under the 3D model)
        Renderer rend = null;
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.enabled) { rend = r; break; }
        if (rend != null)
        {
            matInstance = rend.material; // own instance so other objects are not changed
            if (pulseEmission && matInstance.HasProperty(EmissionColorId))
            {
                matInstance.EnableKeyword("_EMISSION");
            }
        }
    }

    /// <summary>
    /// If the piece ended up inside a table or other furniture (for example, after making it bigger), it is raised
    /// so it floats and spins on top instead of going through it.
    /// </summary>
    private void RaiseAboveWhatIsBelow()
    {
        var b = new Bounds(transform.position, Vector3.zero);
        bool any = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        float from = b.max.y + 3f;
        float highest = float.MinValue;
        foreach (var hit in Physics.RaycastAll(new Vector3(b.center.x, from, b.center.z), Vector3.down, from - b.min.y + 0.01f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider is TerrainCollider || hit.collider.CompareTag("Player")) continue;
            if (hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic) continue; // something that moves
            if (hit.point.y > highest) highest = hit.point.y;
        }
        if (highest == float.MinValue) return;
        float raise = highest + floatAmplitude + 0.1f - b.min.y;
        if (raise > 0f) startPos.y += raise;
    }

    private void Update()
    {
        // float up and down smoothly
        float newY = startPos.y + Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        transform.position = new Vector3(startPos.x, newY, startPos.z);

        // spin around the vertical axis
        transform.Rotate(Vector3.up * rotateSpeed * Time.deltaTime, Space.World);

        // pulse the glow if the material supports emission
        if (pulseEmission && matInstance != null && matInstance.HasProperty(EmissionColorId))
        {
            float lerp = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            float intensity = Mathf.Lerp(minIntensity, maxIntensity, lerp);
            matInstance.SetColor(EmissionColorId, emissionColor * intensity);
        }
    }
}
