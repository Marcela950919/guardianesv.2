using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.Video;

// Invisible button over the "Regresar donde la Reina" sign of the crown video.
// When pressed it plays the second video (the ending of the Concha Acústica) and, when it ends, loads the given scene.
// While it plays, the "Saltar video" and "Salir" buttons are shown.
// If no second video is assigned it uses Resources/Videos/concha2; if that is missing too, it loads the scene directly.
public class QueenSecondVideo : MonoBehaviour
{
    [Tooltip("VideoPlayer that already shows the crown video (Canvas/download).")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Tooltip("Second video. If empty, Resources/Videos/concha2 is used.")]
    [FormerlySerializedAs("segundoVideo")] [SerializeField] private VideoClip secondVideo;

    [Tooltip("Scene loaded when the second video ends.")]
    [FormerlySerializedAs("escenaAlTerminar")] [SerializeField] private string sceneOnFinish = "mapa";

    [Tooltip("Objects hidden when the second video starts (for example, this button).")]
    [FormerlySerializedAs("ocultarAlReproducir")] [SerializeField] private GameObject[] hideOnPlay;

    private bool started;
    private bool loading;

    public void Play()
    {
        if (started) return;
        started = true;

        if (secondVideo == null) secondVideo = Resources.Load<VideoClip>(PointVideo.FinalShellVideo);
        if (videoPlayer == null || (secondVideo == null && !WebVideo.IsActive))
        {
            LoadScene();
            return;
        }

        foreach (var go in hideOnPlay)
            if (go != null) go.SetActive(false);

        videoPlayer.Stop();
        PointVideo.PrepareAudio(videoPlayer, secondVideo);
        if (!WebVideo.UseResource(videoPlayer, PointVideo.FinalShellVideo)) videoPlayer.clip = secondVideo;
        videoPlayer.isLooping = false;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.Play();

        // "Saltar video" goes on to the map (what comes after this video); "Salir" goes back to the start of the game
        PointVideo.Buttons(null, LoadScene);
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        vp.loopPointReached -= OnVideoFinished;
        LoadScene();
    }

    private void LoadScene()
    {
        if (loading) return;
        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneOnFinish);
    }
}
