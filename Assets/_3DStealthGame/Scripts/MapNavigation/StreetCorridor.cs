using UnityEngine;

public class StreetCorridor : MonoBehaviour
{
    [SerializeField] private Vector3 _start;
    [SerializeField] private Vector3 _end;
    [SerializeField] private float _width = 1500f;

    public Vector3 StartPoint => _start;
    public Vector3 EndPoint => _end;
    public float Width => _width;

    public void Configure(Vector3 start, Vector3 end, float width)
    {
        _start = start;
        _end = end;
        _width = width;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direction = (_end - _start).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, direction) * (_width * 0.5f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(_start, _end);
        Gizmos.DrawLine(_start + side, _end + side);
        Gizmos.DrawLine(_start - side, _end - side);
        Gizmos.DrawLine(_start - side, _start + side);
        Gizmos.DrawLine(_end - side, _end + side);
    }
}
