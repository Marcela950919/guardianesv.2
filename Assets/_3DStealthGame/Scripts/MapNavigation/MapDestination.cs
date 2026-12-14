using UnityEngine;

public class MapDestination : MonoBehaviour
{
    [SerializeField] private Transform _arrivalPoint;
    [SerializeField] private bool _available;
    [SerializeField] private string _displayName;
    [SerializeField] private Transform[] _alternateArrivalPoints;

    [Header("Información del sector")]
    [Tooltip("Nombre que ve el jugador (con tildes y espacios).")]
    [SerializeField] private string _titulo;
    [Tooltip("Lo que aprende el jugador al llegar. Aparece al llegar y en el resumen final del recorrido.")]
    [TextArea(3, 8)] [SerializeField] private string _informacion;

    // los textos de cada punto están en InfoRecorrido.cs; si un punto no está ahí, se usa lo del Inspector
    public string Titulo => InfoRecorrido.Buscar(out var i, _displayName, _titulo, name) ? i.titulo
        : (string.IsNullOrEmpty(_titulo) ? _displayName : _titulo);
    public string Informacion => InfoRecorrido.Buscar(out var i, _displayName, _titulo, name) ? i.texto : _informacion;
    public string Resumen => InfoRecorrido.Buscar(out var i, _displayName, _titulo, name) ? i.resumen : Informacion;

    public Transform ArrivalPoint => _arrivalPoint;
    public int ArrivalPointCount => 1 + (_alternateArrivalPoints != null ? _alternateArrivalPoints.Length : 0);
    public Transform GetArrivalPoint(int index) => index == 0 ? _arrivalPoint : _alternateArrivalPoints[index - 1];
    public void SetAlternateArrivalPoints(Transform[] points) => _alternateArrivalPoints = points;
    public bool Available => _available && _arrivalPoint != null;
    public string DisplayName => _displayName;

    public void Configure(string displayName, Transform arrivalPoint, bool available)
    {
        _displayName = displayName;
        _arrivalPoint = arrivalPoint;
        _available = available;
    }

    private void OnDrawGizmosSelected()
    {
        if (_arrivalPoint == null) return;
        Gizmos.color = Available ? Color.green : Color.red;
        Gizmos.DrawWireSphere(_arrivalPoint.position, 250f);
        Gizmos.DrawLine(transform.position, _arrivalPoint.position);
    }
}
