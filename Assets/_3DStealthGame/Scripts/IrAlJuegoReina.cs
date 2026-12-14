using UnityEngine;
using UnityEngine.SceneManagement;

public class IrAlJuegoReina : MonoBehaviour
{
    [SerializeField] private string nombreEscena = "Guardianes_reina";
    [SerializeField] private AjMapNavigator _mapNavigator;
    [SerializeField] private MapDestination _mapDestination;
    [Tooltip("Segundos que espera al llegar antes de abrir el juego (para ver el saludo del personaje).")]
    [SerializeField] private float esperaAntesDeCargar = 2.5f;

    private bool _cargando;

    public void ConfigureMapArrival(AjMapNavigator navigator, MapDestination destination)
    {
        _mapNavigator = navigator;
        _mapDestination = destination;
    }

    private void OnEnable()
    {
        if (_mapNavigator != null && _mapDestination != null)
            _mapNavigator.DestinationReached += OnMapDestinationReached;
    }

    private void OnDisable()
    {
        if (_mapNavigator != null) _mapNavigator.DestinationReached -= OnMapDestinationReached;
    }

    private void OnMapDestinationReached(MapDestination destination)
    {
        if (destination != _mapDestination || _cargando) return;
        _cargando = true;
        Time.timeScale = 1f;
        // primero el video del punto: al terminarlo o saltarlo se abre el juego;
        // con "Regresar al mapa" se queda en el mapa sin abrir el juego
        if (VideoPunto.Reproducir(destination, CargarDespuesDelVideo, () => _cargando = false)) return;
        EsperarYCargar();
    }

    // al terminar el video el juego arranca de una vez, sin volver a mostrar el mapa
    private void CargarDespuesDelVideo()
    {
        VideoPunto.MantenerPantalla();
        CargarEscena();
    }

    private void EsperarYCargar()
    {
        if (esperaAntesDeCargar > 0f) Invoke(nameof(CargarEscena), esperaAntesDeCargar);
        else CargarEscena();
    }

    private void CargarEscena()
    {
        // al volver del juego, AJ aparece en este punto y no al inicio del mapa
        if (_mapNavigator != null) RecorridoMapa.VolverAlUltimoPunto = true;
        SceneManager.LoadScene(nombreEscena);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_mapNavigator != null) return;
        if (other.CompareTag("Player"))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(nombreEscena);
        }
    }
}