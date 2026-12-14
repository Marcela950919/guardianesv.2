using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

/// <summary>Moves the player with W A S D or the arrow keys, relative to the camera, and keeps the walk animation in step with the speed.</summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    public InputAction MoveAction;

    public float walkSpeed = 2.0f;
    [Tooltip("Speed (m/s) at which the walk animation looks natural. If greater than 0, the animation speeds up when walkSpeed is higher, so the feet do not slide. 0 = leave the animation alone.")]
    [FormerlySerializedAs("velocidadNaturalAnimacion")] public float naturalAnimationSpeed = 0f;
    [Tooltip("Measures by itself how far each character (Aj, Michelle...) moves with one step of its animation and adjusts the animation speed so the feet do not slide.")]
    [FormerlySerializedAs("autoMatchSteps")] public bool autoMatchSteps = true;

    [Header("Smoothness")]
    [Tooltip("Approximate seconds it takes to turn towards where it walks. Higher = smoother turn.")]
    [Range(0.02f, 0.5f)] public float turnSmoothTime = 0.12f;
    [Tooltip("How fast it speeds up and slows down (m/s per second). Lower = smoother starts and stops.")]
    public float acceleration = 20f;

    [Header("Camera")]
    [Tooltip("Camera that defines what 'forward' is. If empty, the active camera is used.")]
    [SerializeField] Transform m_Camera;

    [Header("Safety")]
    [Tooltip("If the character falls below this height, it goes back to its start point.")]
    public float fallLimitY = -20f;

    Rigidbody m_Rigidbody;
    [SerializeField] Animator m_Animator;
    Vector3 m_SpawnPosition;
    Quaternion m_SpawnRotation;

    float m_TurnVelocity;

    // step measuring: the foot on the floor moves backwards at the animation's "natural" speed
    bool m_Walking;
    Animator m_FeetAnimator;
    Transform m_LeftFoot, m_RightFoot;
    Vector3 m_PrevLeft, m_PrevRight, m_PrevRoot;
    bool m_HasPrev;
    readonly List<float> m_Samples = new List<float>();
    float m_MeasuredSpeed;
    bool m_Logged;

    void Awake()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        if (m_Animator == null) m_Animator = GetComponentInChildren<Animator>();
        if (m_Animator != null) m_Animator.applyRootMotion = false;

        m_Rigidbody.isKinematic = false;
        m_Rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        m_Rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        m_Rigidbody.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        m_SpawnPosition = m_Rigidbody.position;
        m_SpawnRotation = m_Rigidbody.rotation;
    }

    void OnEnable()
    {
        AddArrowKeys();
        MoveAction.Enable();
    }

    /// <summary>Besides W A S D, the character also moves with the keyboard arrows.</summary>
    void AddArrowKeys()
    {
        if (MoveAction == null) MoveAction = new InputAction("Move", InputActionType.Value);
        if (MoveAction.enabled) MoveAction.Disable();
        foreach (var b in MoveAction.bindings) if (b.path == "<Keyboard>/upArrow") return;
        MoveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
    }
    void OnDisable() => MoveAction.Disable();

    Transform CameraTransform()
    {
        if (m_Camera != null && m_Camera.gameObject.activeInHierarchy) return m_Camera;
        if (Camera.main != null) return Camera.main.transform;
        return Camera.allCamerasCount > 0 ? Camera.allCameras[0].transform : null;
    }

    void FixedUpdate()
    {
        if (m_Rigidbody.position.y < fallLimitY)
        {
            Respawn();
            return;
        }

        Vector2 input = Vector2.ClampMagnitude(MoveAction.ReadValue<Vector2>(), 1f);

        // Direction relative to the camera: W = away from the camera, S = towards the camera, A/D = to the sides.
        Vector3 forward = Vector3.forward, right = Vector3.right;
        Transform cam = CameraTransform();
        if (cam != null)
        {
            forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        }
        Vector3 move = forward * input.y + right * input.x;
        bool isMoving = move.sqrMagnitude > 0.01f;

        m_Walking = isMoving;
        // if the character changed (Aj / Michelle), the Animator of the visible one is used
        if (m_Animator == null || !m_Animator.gameObject.activeInHierarchy)
        {
            var newAnimator = GetComponentInChildren<Animator>();
            if (newAnimator != null) { m_Animator = newAnimator; m_Animator.applyRootMotion = false; }
        }
        if (m_Animator != null)
        {
            m_Animator.SetBool("IsWalking", isMoving);
            float natural = m_MeasuredSpeed > 0f ? m_MeasuredSpeed : naturalAnimationSpeed;
            if (natural > 0f)
                m_Animator.speed = isMoving ? Mathf.Clamp(walkSpeed / natural, 0.5f, 3f) : 1f;
        }

        if (isMoving)
        {
            // Turns smoothly to face where it walks (including turning around with S).
            float currentYaw = m_Rigidbody.rotation.eulerAngles.y;
            float targetYaw = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
            float yaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref m_TurnVelocity, turnSmoothTime, Mathf.Infinity, Time.fixedDeltaTime);
            m_Rigidbody.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
        }
        else
        {
            m_TurnVelocity = 0f;
        }

        // Speeds up and slows down gradually instead of changing speed suddenly.
        Vector3 current = new Vector3(m_Rigidbody.linearVelocity.x, 0f, m_Rigidbody.linearVelocity.z);
        Vector3 horizontal = Vector3.MoveTowards(current, move * walkSpeed, acceleration * Time.fixedDeltaTime);
        m_Rigidbody.linearVelocity = new Vector3(horizontal.x, m_Rigidbody.linearVelocity.y, horizontal.z);
        m_Rigidbody.angularVelocity = Vector3.zero;
    }

    /// <summary>
    /// While walking, it checks how much the planted foot moves backwards: that is the speed
    /// at which the animation "really walks". With it the animation is adjusted so the character
    /// does not look like it is sliding (works for any character and any size).
    /// </summary>
    void LateUpdate()
    {
        if (!autoMatchSteps || m_Animator == null) { m_HasPrev = false; return; }
        if (m_FeetAnimator != m_Animator) FindFeet();
        if (m_LeftFoot == null || m_RightFoot == null) return;

        Vector3 left = m_LeftFoot.position, right = m_RightFoot.position, root = transform.position;
        float dt = Time.deltaTime;
        if (m_Walking && m_HasPrev && dt > 0f && m_Animator.speed > 0.05f)
        {
            bool leftDown = left.y < right.y;
            Vector3 mov = (leftDown ? left - m_PrevLeft : right - m_PrevRight) - (root - m_PrevRoot); // without counting what the body moved
            Vector3 forwardDir = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float v = -Vector3.Dot(mov, forwardDir) / dt / m_Animator.speed;
            if (v > 0.05f && v < 20f)
            {
                m_Samples.Add(v);
                if (m_Samples.Count > 90) m_Samples.RemoveAt(0);
                if (m_Samples.Count >= 30)
                {
                    var sorted = new List<float>(m_Samples); sorted.Sort();
                    float median = sorted[sorted.Count / 2];
                    m_MeasuredSpeed = m_MeasuredSpeed > 0f ? Mathf.Lerp(m_MeasuredSpeed, median, 0.1f) : median;
                    if (!m_Logged && m_Samples.Count >= 90)
                    {
                        m_Logged = true;
                        Debug.Log($"[Steps] {m_Animator.name}: the animation walks at {m_MeasuredSpeed:F2} m/s; it plays at x{walkSpeed / m_MeasuredSpeed:F2} to move at {walkSpeed} m/s");
                    }
                }
            }
        }
        m_PrevLeft = left; m_PrevRight = right; m_PrevRoot = root;
        m_HasPrev = m_Walking;
    }

    void FindFeet()
    {
        m_FeetAnimator = m_Animator; m_LeftFoot = m_RightFoot = null; m_Samples.Clear(); m_MeasuredSpeed = 0f; m_HasPrev = false; m_Logged = false;
        if (m_Animator.isHuman)
        {
            m_LeftFoot = m_Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            m_RightFoot = m_Animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
        if (m_LeftFoot == null || m_RightFoot == null)
            foreach (var t in m_Animator.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (!n.Contains("foot") || n.Contains("end") || n.Contains("toe")) continue;
                if (m_LeftFoot == null && (n.Contains("left") || n.EndsWith("_l") || n.EndsWith(".l") || n.Contains(" l "))) m_LeftFoot = t;
                else if (m_RightFoot == null && (n.Contains("right") || n.EndsWith("_r") || n.EndsWith(".r") || n.Contains(" r "))) m_RightFoot = t;
            }
    }

    void Respawn()
    {
        m_Rigidbody.linearVelocity = Vector3.zero;
        m_Rigidbody.angularVelocity = Vector3.zero;
        m_Rigidbody.position = m_SpawnPosition;
        m_Rigidbody.rotation = m_SpawnRotation;
        transform.SetPositionAndRotation(m_SpawnPosition, m_SpawnRotation);
    }
}
