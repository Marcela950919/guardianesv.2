using UnityEngine;
using UnityEngine.Serialization;

public class MapDestination : MonoBehaviour
{
    [SerializeField] private Transform _arrivalPoint;
    [SerializeField] private bool _available;
    [SerializeField] private string _displayName;
    [SerializeField] private Transform[] _alternateArrivalPoints;

    [Header("Sector information")]
    [Tooltip("Name the player sees (with accents and spaces).")]
    [FormerlySerializedAs("_titulo")] [SerializeField] private string _title;
    [Tooltip("What the player learns on arrival. Shown on arrival and in the final tour summary.")]
    [FormerlySerializedAs("_informacion")] [TextArea(3, 8)] [SerializeField] private string _information;

    // the texts of each point live in TourInfo.cs; if a point is not there, the Inspector values are used
    public string Title => TourInfo.Find(out var i, _displayName, _title, name) ? i.title
        : (string.IsNullOrEmpty(_title) ? _displayName : _title);
    public string Information => TourInfo.Find(out var i, _displayName, _title, name) ? i.text : _information;
    public string Summary => TourInfo.Find(out var i, _displayName, _title, name) ? i.summary : Information;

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
