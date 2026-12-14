using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    public InputAction MoveAction;

    public float walkSpeed = 2.0f;
    [Tooltip("Velocidad (m/s) a la que la animación de caminar se ve natural. Si es mayor que 0, la animación se acelera cuando walkSpeed es mayor, para que los pies no patinen. 0 = no tocar la animación.")]
    public float velocidadNaturalAnimacion = 0f;

    [Header("Suavidad")]
    [Tooltip("Segundos que tarda, aproximadamente, en girar hacia donde camina. Más alto = giro más suave.")]
    [Range(0.02f, 0.5f)] public float turnSmoothTime = 0.12f;
    [Tooltip("Qué tan rápido acelera y frena (m/s por segundo). Más bajo = arranques y frenadas más suaves.")]
    public float acceleration = 20f;

    [Header("Cámara")]
    [Tooltip("Cámara que define qué es 'adelante'. Si está vacía se usa la cámara activa.")]
    [SerializeField] Transform m_Camera;

    [Header("Seguridad")]
    [Tooltip("Si el personaje cae por debajo de esta altura, vuelve a su punto inicial.")]
    public float fallLimitY = -20f;

    Rigidbody m_Rigidbody;
    [SerializeField] Animator m_Animator;
    Vector3 m_SpawnPosition;
    Quaternion m_SpawnRotation;

    float m_TurnVelocity;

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
        AgregarFlechas();
        MoveAction.Enable();
    }

    /// <summary>Además de W A S D, el personaje también se mueve con las flechas del teclado.</summary>
    void AgregarFlechas()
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

        // Dirección relativa a la cámara: W = alejarse de la cámara, S = hacia la cámara, A/D = a los lados.
        Vector3 forward = Vector3.forward, right = Vector3.right;
        Transform cam = CameraTransform();
        if (cam != null)
        {
            forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        }
        Vector3 move = forward * input.y + right * input.x;
        bool isMoving = move.sqrMagnitude > 0.01f;

        if (m_Animator != null)
        {
            m_Animator.SetBool("IsWalking", isMoving);
            if (velocidadNaturalAnimacion > 0f)
                m_Animator.speed = isMoving ? Mathf.Clamp(walkSpeed / velocidadNaturalAnimacion, 1f, 2.2f) : 1f;
        }

        if (isMoving)
        {
            // Gira con suavidad para mirar hacia donde camina (incluye darse la vuelta con S).
            float currentYaw = m_Rigidbody.rotation.eulerAngles.y;
            float targetYaw = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
            float yaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref m_TurnVelocity, turnSmoothTime, Mathf.Infinity, Time.fixedDeltaTime);
            m_Rigidbody.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
        }
        else
        {
            m_TurnVelocity = 0f;
        }

        // Acelera y frena de forma gradual en lugar de cambiar de velocidad de golpe.
        Vector3 current = new Vector3(m_Rigidbody.linearVelocity.x, 0f, m_Rigidbody.linearVelocity.z);
        Vector3 horizontal = Vector3.MoveTowards(current, move * walkSpeed, acceleration * Time.fixedDeltaTime);
        m_Rigidbody.linearVelocity = new Vector3(horizontal.x, m_Rigidbody.linearVelocity.y, horizontal.z);
        m_Rigidbody.angularVelocity = Vector3.zero;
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
