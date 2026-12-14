using UnityEngine;

public class MapDestinationSelector : MonoBehaviour
{
    [SerializeField] private Camera _mapCamera;
    [SerializeField] private AjMapNavigator _navigator;
    [SerializeField] private MapDestination[] _destinations;
    [SerializeField] private float _rayDistance = 150000f;
    private UnityEngine.InputSystem.InputAction _click;
    private UnityEngine.InputSystem.InputAction _pointer;
    private bool _pendingClick;

    public void Configure(Camera mapCamera, AjMapNavigator navigator, MapDestination[] destinations)
    {
        _mapCamera = mapCamera;
        _navigator = navigator;
        _destinations = destinations;
    }

    private void Awake()
    {
        _click = new UnityEngine.InputSystem.InputAction("Select map destination", UnityEngine.InputSystem.InputActionType.Button, "<Mouse>/leftButton");
        _pointer = new UnityEngine.InputSystem.InputAction("Map pointer", UnityEngine.InputSystem.InputActionType.PassThrough, "<Pointer>/position", expectedControlType: "Vector2");
    }

    private void OnEnable()
    {
        _click.performed += QueueClick;
        _pointer.Enable();
        _click.Enable();
    }

    private void QueueClick(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        _pendingClick = true;
    }

    private void LateUpdate()
    {
        if (!_pendingClick) return;
        _pendingClick = false;
        // Defer UI filtering until the EventSystem has processed this frame.
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
        SelectAt(_pointer.ReadValue<Vector2>());
    }

    public bool SelectAt(Vector2 screenPosition)
    {
        if (_mapCamera == null || _navigator == null || _destinations == null) return false;
        Ray ray = _mapCamera.ScreenPointToRay(screenPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, _rayDistance, ~0, QueryTriggerInteraction.Collide);
        MapDestination closest = null;
        float distance = float.PositiveInfinity;
        foreach (var hit in hits)
        {
            var destination = hit.collider.GetComponentInParent<MapDestination>();
            if (destination == null || hit.distance >= distance || System.Array.IndexOf(_destinations, destination) < 0) continue;
            closest = destination;
            distance = hit.distance;
        }
        return closest != null && _navigator.SelectDestination(closest);
    }

    private void OnDisable()
    {
        _pendingClick = false;
        if (_click != null) { _click.performed -= QueueClick; _click.Disable(); }
        if (_pointer != null) _pointer.Disable();
    }

    private void OnDestroy()
    {
        _click?.Dispose();
        _pointer?.Dispose();
    }
}
