using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
/// <summary>Moves the character along the map streets (NavMesh) to the chosen destination without crossing buildings.</summary>
public class AjMapNavigator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Collider[] _ignoredColliders;
    [Header("Safety (world units)")]
    [SerializeField] private float _destinationTolerance = 160f;
    [SerializeField] private float _safetyMargin = 20f;
    [SerializeField] private float _movingThreshold = 2f;

    private NavMeshAgent _agent;
    private CapsuleCollider _capsule;
    private readonly HashSet<Collider> _ignored = new HashSet<Collider>();
    private readonly RaycastHit[] _castHits = new RaycastHit[256];
    private readonly Collider[] _overlaps = new Collider[256];
    private NavMeshPath _requestedPath;
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private Vector3 _lastValidPosition;
    private Vector3 _resolvedArrival;
    private bool _hasDestination;

    public string LastMessage { get; private set; }
    public string LastBlockReason { get; private set; }
    public event System.Action<MapDestination> DestinationReached;
    public bool IsTravelling => _hasDestination;
    public Animator CurrentAnimator => _animator;
    public MapDestination CurrentDestination { get; private set; }
    public event System.Action<string> StatusChanged;

    public void SetAnimator(Animator animator) => _animator = animator;

    public void Configure(Animator animator, Collider[] ignoredColliders)
    {
        _animator = animator;
        _ignoredColliders = ignoredColliders;
    }

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _capsule = GetComponent<CapsuleCollider>();
        _requestedPath = new NavMeshPath();
        _agent.updatePosition = false;
        _agent.updateRotation = false;
        _lastValidPosition = transform.position;
        if (_ignoredColliders != null)
            foreach (var collider in _ignoredColliders) if (collider != null) _ignored.Add(collider);
    }

    private void Start()
    {
        SetWalking(false);
        ReturnToLastPoint();
        if (!_agent.isOnNavMesh) Report("AJ is not on a walkable street. Check the start point.");
    }

    /// <summary>When coming back from a mini-game, puts AJ at the point where it was before entering.</summary>
    private void ReturnToLastPoint()
    {
        if (!MapTour.ReturnToLastPoint || !MapTour.HasPosition) return;
        MapTour.ReturnToLastPoint = false;
        if (!_agent.enabled || !_agent.Warp(MapTour.LastPosition)) return;
        transform.SetPositionAndRotation(_agent.nextPosition, MapTour.LastRotation);
        _lastValidPosition = transform.position;
        _hasDestination = false;
    }

    public bool SelectDestination(MapDestination destination)
    {
        if (destination == null || !destination.Available)
        {
            Report("Destination has no access connected to the allowed streets.");
            return false;
        }
        if (!_agent.enabled || !_agent.isOnNavMesh) { Report("AJ is not on the street NavMesh."); return false; }
        var filter = new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
        float approachDistance = Mathf.Max(_destinationTolerance, _agent.radius * 2f + _safetyMargin);
        float bestLength = float.PositiveInfinity;
        Vector3 bestPosition = Vector3.zero;
        for (int i = 0; i < destination.ArrivalPointCount; i++)
        {
            Transform point = destination.GetArrivalPoint(i);
            if (point == null) continue;
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(point.position, out hit, approachDistance, filter)
                || !_agent.CalculatePath(hit.position, _requestedPath) || _requestedPath.status != NavMeshPathStatus.PathComplete) continue;
            Vector3[] corners = _requestedPath.corners;
            float length = 0f;
            for (int j = 1; j < corners.Length; j++) length += Vector3.Distance(corners[j - 1], corners[j]);
            if (length >= bestLength) continue;
            bestLength = length;
            bestPosition = hit.position;
        }
        if (float.IsPositiveInfinity(bestLength) || !_agent.CalculatePath(bestPosition, _requestedPath))
        {
            Report("There is no complete path to this destination.");
            return false;
        }
        if (!_agent.SetPath(_requestedPath)) { Report("The path could not be assigned."); return false; }
        _resolvedArrival = bestPosition;
        _agent.isStopped = false;
        CurrentDestination = destination;
        _hasDestination = true;
        Report("On the way to " + destination.DisplayName);
        return true;
    }

    private void LateUpdate()
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) { SetWalking(false); return; }
        if (!_hasDestination)
        {
            _agent.nextPosition = _lastValidPosition;
            SetWalking(false);
            return;
        }
        Vector3 proposed = _agent.nextPosition;
        Vector3 step = proposed - _lastValidPosition;
        if (step.sqrMagnitude > 0.01f)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
            if (!IsStepOnStreet(_lastValidPosition, proposed, filter))
            {
                _agent.nextPosition = _lastValidPosition;
                Stop("NavMesh limit at " + _lastValidPosition + " towards " + proposed);
                return;
            }
            if (!IsStepClear(_lastValidPosition, proposed))
            {
                _agent.nextPosition = _lastValidPosition;
                Stop("Path blocked by " + LastBlockReason + " at " + _lastValidPosition);
                return;
            }
            transform.position = proposed;
            _lastValidPosition = proposed;
            Vector3 direction = step;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), _agent.angularSpeed * Time.deltaTime);
        }
        bool moving = _hasDestination && step.magnitude > _movingThreshold * Time.deltaTime;
        SetWalking(moving);
        if (!_hasDestination || _agent.pathPending) return;
        if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            Stop("The path is no longer connected. AJ stopped.");
            return;
        }
        if (_agent.remainingDistance <= _agent.stoppingDistance + _safetyMargin
            && Vector3.Distance(transform.position, _resolvedArrival) <= _agent.stoppingDistance + _safetyMargin
            && _agent.velocity.magnitude <= Mathf.Max(_movingThreshold, _agent.speed * 0.05f))
        {
            Stop("Arrived at " + (CurrentDestination != null ? CurrentDestination.DisplayName : "destination"));
            MapTour.SavePosition(transform.position, transform.rotation);
            DestinationReached?.Invoke(CurrentDestination);
        }
    }

    private bool IsStepOnStreet(Vector3 from, Vector3 to, NavMeshQueryFilter filter)
    {
        float spacing = Mathf.Max(_safetyMargin * 2f, _agent.radius * 0.25f);
        int samples = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / spacing));
        float heightTolerance = NavMesh.GetSettingsByID(_agent.agentTypeID).agentClimb + _safetyMargin;
        for (int i = 0; i <= samples; i++)
        {
            Vector3 point = Vector3.Lerp(from, to, (float)i / samples);
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(point, out hit, heightTolerance, filter)) return false;
            Vector2 offset = new Vector2(point.x - hit.position.x, point.z - hit.position.z);
            if (offset.magnitude > _safetyMargin) return false;
        }
        return true;
    }

    public bool IsStepClear(Vector3 from, Vector3 to)
    {
        Vector3 center = from + _capsule.center;
        float radius = _capsule.radius + _safetyMargin;
        float half = Mathf.Max(0f, _capsule.height * 0.5f - _capsule.radius);
        Vector3 lower = center - Vector3.up * half;
        Vector3 upper = center + Vector3.up * half;
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance > 0.001f)
        {
            int count = Physics.CapsuleCastNonAlloc(lower, upper, radius, delta / distance, _castHits, distance, ~0, QueryTriggerInteraction.Ignore);
            if (count == _castHits.Length) return false;
            for (int i = 0; i < count; i++)
                if (IsBlocker(_castHits[i].collider))
                {
                    LastBlockReason = _castHits[i].collider.name;
                    return false;
                }
        }
        int overlaps = Physics.OverlapCapsuleNonAlloc(lower + delta, upper + delta, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
        if (overlaps == _overlaps.Length) return false;
        for (int i = 0; i < overlaps; i++)
            if (IsBlocker(_overlaps[i]))
            {
                LastBlockReason = _overlaps[i].name;
                return false;
            }
        return true;
    }

    private bool IsBlocker(Collider collider)
    {
        return collider != null && !collider.transform.IsChildOf(transform) && !_ignored.Contains(collider);
    }

    public void Stop(string message)
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.nextPosition = _lastValidPosition;
        }
        _hasDestination = false;
        SetWalking(false);
        Report(message);
    }

    private void SetWalking(bool value)
    {
        if (_animator != null) _animator.SetBool(IsWalking, value);
    }

    private void Report(string message)
    {
        LastMessage = message;
        StatusChanged?.Invoke(message);
        Debug.Log(message, this);
    }

    private void OnDisable()
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;
        _hasDestination = false;
        SetWalking(false);
    }
}
