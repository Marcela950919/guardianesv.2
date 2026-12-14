using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Botón invisible sobre el letrero "Regresar donde la Reina" del video de la corona.
// Al tocarlo reproduce el segundo video (el final de la Concha Acústica) y, cuando termina, carga la escena indicada.
// Mientras suena se ven los botones "Saltar video" y "Regresar al mapa".
// Si no hay segundo video asignado, usa Resources/Videos/concha2; si tampoco está, carga la escena directamente.
public class SegundoVideoReina : MonoBehaviour
{
    [Tooltip("VideoPlayer que ya muestra el video de la corona (Canvas/download).")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Tooltip("Segundo video. Si está vacío, se usa Resources/Videos/concha2.")]
    [SerializeField] private VideoClip segundoVideo;

    [Tooltip("Escena que se carga al terminar el segundo video.")]
    [SerializeField] private string escenaAlTerminar = "mapa";

    [Tooltip("Objetos que se ocultan cuando empieza el segundo video (por ejemplo, este botón).")]
    [SerializeField] private GameObject[] ocultarAlReproducir;

    private bool iniciado;
    private bool cargando;

    public void Reproducir()
    {
        if (iniciado) return;
        iniciado = true;

        if (segundoVideo == null) segundoVideo = Resources.Load<VideoClip>(VideoPunto.VideoFinalConcha);
        if (videoPlayer == null || segundoVideo == null)
        {
            CargarEscena();
            return;
        }

        foreach (var go in ocultarAlReproducir)
            if (go != null) go.SetActive(false);

        videoPlayer.Stop();
        VideoPunto.PrepararAudio(videoPlayer, segundoVideo);
        videoPlayer.clip = segundoVideo;
        videoPlayer.isLooping = false;
        videoPlayer.loopPointReached += AlTerminarVideo;
        videoPlayer.Play();

        // los dos botones llevan al mapa: es lo que sigue después de este video
        VideoPunto.Botones(null, CargarEscena, CargarEscena);
    }

    private void AlTerminarVideo(VideoPlayer vp)
    {
        vp.loopPointReached -= AlTerminarVideo;
        CargarEscena();
    }

    private void CargarEscena()
    {
        if (cargando) return;
        cargando = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaAlTerminar);
    }
}
