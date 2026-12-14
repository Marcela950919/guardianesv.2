using UnityEngine;

/// <summary>
/// Hace que el personaje del mapa salude al empezar y cada vez que llega a un destino.
/// Usa el trigger "Saludar" del controlador del mapa.
/// </summary>
public class SaludoPersonajeMapa : MonoBehaviour
{
    static readonly int Saludar = Animator.StringToHash("Saludar");
    static readonly int EstadoSaludo = Animator.StringToHash("Saludo");

    [SerializeField] AjMapNavigator navegador;
    [SerializeField] bool saludarAlEmpezar = true;
    [SerializeField] bool saludarAlLlegar = true;
    [Tooltip("Segundos de espera antes del saludo inicial. En 0 saluda desde el primer cuadro, sin pasar por la pose quieta.")]
    [SerializeField] float esperaInicial = 0f;

    void Awake()
    {
        if (navegador == null) navegador = FindAnyObjectByType<AjMapNavigator>();
    }

    void OnEnable()
    {
        if (navegador != null) navegador.DestinationReached += AlLlegar;
    }

    void OnDisable()
    {
        if (navegador != null) navegador.DestinationReached -= AlLlegar;
    }

    void Start()
    {
        if (!saludarAlEmpezar) return;
        if (esperaInicial > 0f) { Invoke(nameof(Saludo), esperaInicial); return; }
        // Arranca directamente en el estado "Saludo" (sin mezcla desde la pose quieta);
        // al terminar, el controlador pasa solo a la pose quieta.
        var animador = navegador != null ? navegador.CurrentAnimator : null;
        if (animador != null && animador.isActiveAndEnabled)
        {
            animador.Play(EstadoSaludo, 0, 0f);
            animador.Update(0f);
        }
    }

    void AlLlegar(MapDestination destino)
    {
        if (saludarAlLlegar) Saludo();
    }

    /// <summary>También se puede llamar desde un botón u otro evento.</summary>
    public void Saludo()
    {
        if (navegador == null || navegador.IsTravelling) return;
        var animador = navegador.CurrentAnimator;
        if (animador != null && animador.isActiveAndEnabled) animador.SetTrigger(Saludar);
    }
}
