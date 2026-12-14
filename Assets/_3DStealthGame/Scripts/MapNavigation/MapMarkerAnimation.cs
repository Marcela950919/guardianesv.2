using UnityEngine;

/// <summary>
/// Information point of the map: it floats, spins and glows.
/// - Normal: a very subtle lavender glow.
/// - Selected (the character is going to it): fuchsia glow.
/// - Visited: a small turquoise sphere on top.
/// </summary>
public class MapMarkerAnimation : MonoBehaviour
{
    [SerializeField] private float _rotationSpeed = 60f;
    [SerializeField] private float _floatAmplitude = 100f;
    [SerializeField] private float _floatFrequency = 1.5f;
    [SerializeField] private float _maximumGlow = 0.18f;
    [SerializeField] private float _pulseSpeed = 1.5f;
    [Tooltip("Strength of the fuchsia glow when the character is going to this point.")]
    [SerializeField] private float _selectedGlow = 1.1f;
    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    private Renderer _renderer;
    private Material[] _materials;
    private MapDestination _destination;
    private AjMapNavigator _navigator;
    private GameObject _visitedIndicator;
    private Material _indicatorMaterial;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

    private void Awake()
    {
        _initialPosition = transform.localPosition;
        _initialRotation = transform.rotation;
        _destination = GetComponentInParent<MapDestination>();
        _renderer = GetComponent<Renderer>();
        if (_renderer == null) return;
        _materials = _renderer.materials;
        foreach (var m in _materials)
        {
            if (!m.HasProperty(EmissionColor)) continue;
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionColor, Color.black);
        }
    }

    private void Start()
    {
        _navigator = FindAnyObjectByType<AjMapNavigator>();
    }

    private void Update()
    {
        Vector3 offset = Vector3.up * (Mathf.Sin(Time.time * _floatFrequency) * _floatAmplitude);
        transform.localPosition = _initialPosition + (transform.parent != null ? transform.parent.InverseTransformVector(offset) : offset);
        transform.rotation = Quaternion.AngleAxis(Time.time * _rotationSpeed, Vector3.up) * _initialRotation;

        if (_visitedIndicator == null && _destination != null && MapTour.WasVisited(_destination.name)) CreateVisitedIndicator();

        if (_materials == null) return;
        bool selected = _navigator != null && _navigator.IsTravelling && _destination != null && _navigator.CurrentDestination == _destination;
        Color color;
        if (selected)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
            color = GuardianesTheme.Fuchsia * (_selectedGlow * pulse);
        }
        else
        {
            float intensity = (Mathf.Sin(Time.time * _pulseSpeed) + 1f) * 0.5f * _maximumGlow;
            color = GuardianesTheme.Lavender * intensity;
        }
        foreach (var m in _materials)
            if (m.HasProperty(EmissionColor)) m.SetColor(EmissionColor, color);
    }

    /// <summary>Small turquoise sphere above the point (without a collider, so it does not get in the way of clicks).</summary>
    private void CreateVisitedIndicator()
    {
        if (_renderer == null || _materials == null || _materials.Length == 0) return;
        var bounds = _renderer.bounds;
        _visitedIndicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _visitedIndicator.name = "Visitado";
        var collider = _visitedIndicator.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        float size = Mathf.Max(bounds.size.x, bounds.size.z) * 0.22f;
        _visitedIndicator.transform.SetParent(transform, true);
        _visitedIndicator.transform.position = new Vector3(bounds.center.x, bounds.max.y + size * 0.9f, bounds.center.z);
        _visitedIndicator.transform.localScale = Vector3.one * size / Mathf.Max(0.0001f, transform.lossyScale.x);

        // same kind of material as the point (so the shader is already in the build), but turquoise
        _indicatorMaterial = new Material(_materials[0]);
        if (_indicatorMaterial.HasProperty(BaseMap)) _indicatorMaterial.SetTexture(BaseMap, null);
        if (_indicatorMaterial.HasProperty(BaseColor)) _indicatorMaterial.SetColor(BaseColor, GuardianesTheme.Turquoise);
        if (_indicatorMaterial.HasProperty(EmissionColor))
        {
            _indicatorMaterial.EnableKeyword("_EMISSION");
            _indicatorMaterial.SetColor(EmissionColor, GuardianesTheme.Turquoise * 0.8f);
        }
        _visitedIndicator.GetComponent<Renderer>().sharedMaterial = _indicatorMaterial;
    }

    private void OnDestroy()
    {
        if (_materials != null) foreach (var material in _materials) if (material != null) Destroy(material);
        if (_indicatorMaterial != null) Destroy(_indicatorMaterial);
    }
}
