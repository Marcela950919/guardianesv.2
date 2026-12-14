using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Makes the map character wave at the start and every time it reaches a destination.
/// Uses the "Saludar" (wave) trigger of the map animator controller.
/// </summary>
public class MapCharacterGreeting : MonoBehaviour
{
    static readonly int WaveTrigger = Animator.StringToHash("Saludar");
    static readonly int WaveState = Animator.StringToHash("Saludo");

    [FormerlySerializedAs("navegador")] [SerializeField] AjMapNavigator navigator;
    [FormerlySerializedAs("saludarAlEmpezar")] [SerializeField] bool waveOnStart = true;
    [FormerlySerializedAs("saludarAlLlegar")] [SerializeField] bool waveOnArrival = true;
    [Tooltip("Seconds to wait before the first wave. With 0 it waves from the first frame, without going through the idle pose.")]
    [FormerlySerializedAs("esperaInicial")] [SerializeField] float initialDelay = 0f;

    void Awake()
    {
        if (navigator == null) navigator = FindAnyObjectByType<AjMapNavigator>();
    }

    void OnEnable()
    {
        if (navigator != null) navigator.DestinationReached += OnArrived;
    }

    void OnDisable()
    {
        if (navigator != null) navigator.DestinationReached -= OnArrived;
    }

    void Start()
    {
        if (!waveOnStart) return;
        if (initialDelay > 0f) { Invoke(nameof(Wave), initialDelay); return; }
        // Starts directly in the "Saludo" state (without blending from the idle pose);
        // when it ends, the controller goes back to the idle pose by itself.
        var animator = navigator != null ? navigator.CurrentAnimator : null;
        if (animator != null && animator.isActiveAndEnabled)
        {
            animator.Play(WaveState, 0, 0f);
            animator.Update(0f);
        }
    }

    void OnArrived(MapDestination destination)
    {
        if (waveOnArrival) Wave();
    }

    /// <summary>It can also be called from a button or another event.</summary>
    public void Wave()
    {
        if (navigator == null || navigator.IsTravelling) return;
        var animator = navigator.CurrentAnimator;
        if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(WaveTrigger);
    }
}
