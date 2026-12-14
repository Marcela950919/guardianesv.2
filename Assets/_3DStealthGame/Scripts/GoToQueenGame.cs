using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>Opens the Queen (crown) game when the player reaches the Concha Acústica on the map.</summary>
public class GoToQueenGame : MonoBehaviour
{
    [FormerlySerializedAs("nombreEscena")] [SerializeField] private string sceneName = "Guardianes_reina";
    [SerializeField] private AjMapNavigator _mapNavigator;
    [SerializeField] private MapDestination _mapDestination;
    [Tooltip("Seconds to wait on arrival before opening the game (to see the character's greeting).")]
    [FormerlySerializedAs("esperaAntesDeCargar")] [SerializeField] private float delayBeforeLoading = 2.5f;

    private bool _loading;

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
        if (destination != _mapDestination || _loading) return;
        _loading = true;
        Time.timeScale = 1f;
        // first the point's video: when it ends or is skipped, the game opens;
        // with the Esc key the player stays on the map without opening the game
        if (PointVideo.Play(destination, LoadAfterVideo, () => _loading = false)) return;
        WaitAndLoad();
    }

    // when the video ends the game starts right away, without showing the map again
    private void LoadAfterVideo()
    {
        PointVideo.KeepScreen();
        LoadScene();
    }

    private void WaitAndLoad()
    {
        if (delayBeforeLoading > 0f) Invoke(nameof(LoadScene), delayBeforeLoading);
        else LoadScene();
    }

    private void LoadScene()
    {
        // when coming back from the game, the character appears at this point and not at the start of the map
        if (_mapNavigator != null) MapTour.ReturnToLastPoint = true;
        SceneManager.LoadScene(sceneName);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_mapNavigator != null) return;
        if (other.CompareTag("Player"))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
