using UnityEngine;
using UnityEngine.SceneManagement;

// Carga otra escena desde un botón (por ejemplo, "Regresar donde la Reina" al terminar el video).
public class VolverAEscena : MonoBehaviour
{
    [Tooltip("Nombre de la escena a cargar. Debe estar en File > Build Profiles.")]
    [SerializeField] private string nombreEscena = "mapa";

    public void Volver()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscena);
    }
}
