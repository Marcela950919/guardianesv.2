using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Plays the intro video and, when it ends (or when "Saltar" is pressed), loads the next scene.
/// The video is prepared first and shown on a full-screen image. If it does not start
/// (sometimes Windows takes a while to open the video), it tries again; if it still fails, it goes on to the game
/// so the screen never gets stuck.
/// </summary>
public class VideoIntroController : MonoBehaviour
{
    [SerializeField] VideoPlayer videoPlayer;
    [FormerlySerializedAs("escenaSiguiente")] [SerializeField] string nextScene = "SeleccionPersonaje";
    [Tooltip("Seconds to wait for the video to start before trying again.")]
    [FormerlySerializedAs("esperaMaxima")] [SerializeField] float maxWait = 6f;

    bool m_Loading;
    RenderTexture m_Texture;

    void Awake()
    {
        if (videoPlayer == null) videoPlayer = FindAnyObjectByType<VideoPlayer>();
        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false; // this script starts it when it is ready
            videoPlayer.Stop();
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (videoPlayer == null || (videoPlayer.clip == null && string.IsNullOrEmpty(videoPlayer.url)))
        {
            Continue();
            return;
        }
        videoPlayer.isLooping = false;
        videoPlayer.skipOnDrop = false; // it does not skip frames: it is always seen from the beginning
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.loopPointReached += _ => Continue();
        videoPlayer.errorReceived += (_, message) => Debug.LogWarning("Intro video: " + message);
        ShowOnScreen();
        PointVideo.PrepareAudio(videoPlayer, videoPlayer.clip);
        // on the web the game starts with the page's "Jugar" button, so the intro can already play sound
        StartCoroutine(StartVideo());
    }

    /// <summary>The video is drawn on an image that covers the whole screen (under the "Saltar" button).</summary>
    void ShowOnScreen()
    {
        int width = videoPlayer.clip != null ? (int)videoPlayer.clip.width : 1280;
        int height = videoPlayer.clip != null ? (int)videoPlayer.clip.height : 720;
        m_Texture = new RenderTexture(Mathf.Max(16, width), Mathf.Max(16, height), 0);
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = m_Texture;

        var cgo = new GameObject("Pantalla del video", typeof(Canvas), typeof(CanvasScaler));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10; // under the scene buttons

        var background = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(cgo.transform, false);
        Fill((RectTransform)background.transform);
        var img = background.GetComponent<Image>(); img.color = Color.black; img.raycastTarget = false;

        var vgo = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
        vgo.transform.SetParent(cgo.transform, false);
        Fill((RectTransform)vgo.transform);
        var raw = vgo.GetComponent<RawImage>(); raw.texture = m_Texture; raw.raycastTarget = false;
    }

    static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    IEnumerator StartVideo()
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            videoPlayer.Prepare();
            float t = 0f;
            while (!videoPlayer.isPrepared && t < maxWait) { t += Time.unscaledDeltaTime; yield return null; }
            if (videoPlayer.isPrepared)
            {
                // waits until the screen runs smoothly (when the game opens there are a few seconds of loading);
                // if it starts during that loading, the video advances unseen and only the end is visible
                int smoothFrames = 0; float waited = 0f;
                while (smoothFrames < 15 && waited < 5f)
                {
                    waited += Time.unscaledDeltaTime;
                    smoothFrames = Time.unscaledDeltaTime < 0.05f ? smoothFrames + 1 : 0;
                    yield return null;
                }
                videoPlayer.time = 0;
                videoPlayer.Play();
                t = 0f;
                while (videoPlayer.frame <= 0 && t < maxWait) { t += Time.unscaledDeltaTime; yield return null; }
                if (videoPlayer.frame > 0) yield break; // it is already showing
            }
            Debug.LogWarning("Intro video: it did not start, trying again");
            videoPlayer.Stop();
            yield return null;
        }
        Continue(); // it could not start: go on to the game instead of leaving the screen stuck
    }

    /// <summary>Called by the "Saltar" button or the end of the video.</summary>
    public void Continue()
    {
        if (m_Loading) return;
        m_Loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextScene);
    }

    void OnDestroy()
    {
        if (m_Texture != null) m_Texture.Release();
    }
}
