using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

// Loads another scene from a button (for example, "Regresar donde la Reina" when the video ends).
public class ReturnToScene : MonoBehaviour
{
    [Tooltip("Name of the scene to load. It must be listed in File > Build Profiles.")]
    [FormerlySerializedAs("nombreEscena")] [SerializeField] private string sceneName = "mapa";

    public void GoBack()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
