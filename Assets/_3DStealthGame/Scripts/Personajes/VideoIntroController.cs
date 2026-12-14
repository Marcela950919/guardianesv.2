using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Reproduce el video de introducción y, al terminar (o al tocar "Saltar"), carga la escena siguiente.
/// El video se prepara primero y se muestra en una imagen de pantalla completa. Si no arranca
/// (a veces Windows tarda en abrir el video), lo intenta otra vez; si tampoco, sigue al juego
/// para que nunca se quede la pantalla quieta.
/// </summary>
public class VideoIntroController : MonoBehaviour
{
    [SerializeField] VideoPlayer videoPlayer;
    [SerializeField] string escenaSiguiente = "SeleccionPersonaje";
    [Tooltip("Segundos que espera a que el video arranque antes de intentarlo otra vez.")]
    [SerializeField] float esperaMaxima = 6f;

    bool m_Cargando;
    RenderTexture m_Textura;

    void Awake()
    {
        if (videoPlayer == null) videoPlayer = FindAnyObjectByType<VideoPlayer>();
        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false; // lo arranca este script cuando esté listo
            videoPlayer.Stop();
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (videoPlayer == null || (videoPlayer.clip == null && string.IsNullOrEmpty(videoPlayer.url)))
        {
            Continuar();
            return;
        }
        videoPlayer.isLooping = false;
        videoPlayer.skipOnDrop = false; // no se salta cuadros: siempre se ve desde el principio
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.loopPointReached += _ => Continuar();
        videoPlayer.errorReceived += (_, mensaje) => Debug.LogWarning("Video de intro: " + mensaje);
        MostrarEnPantalla();
        VideoPunto.PrepararAudio(videoPlayer, videoPlayer.clip);
        StartCoroutine(Arrancar());
    }

    /// <summary>El video se dibuja en una imagen que ocupa toda la pantalla (debajo del botón "Saltar").</summary>
    void MostrarEnPantalla()
    {
        int ancho = videoPlayer.clip != null ? (int)videoPlayer.clip.width : 1280;
        int alto = videoPlayer.clip != null ? (int)videoPlayer.clip.height : 720;
        m_Textura = new RenderTexture(Mathf.Max(16, ancho), Mathf.Max(16, alto), 0);
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = m_Textura;

        var cgo = new GameObject("Pantalla del video", typeof(Canvas), typeof(CanvasScaler));
        var canvas = cgo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10; // debajo de los botones de la escena

        var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(cgo.transform, false);
        Llenar((RectTransform)fondo.transform);
        var img = fondo.GetComponent<Image>(); img.color = Color.black; img.raycastTarget = false;

        var vgo = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
        vgo.transform.SetParent(cgo.transform, false);
        Llenar((RectTransform)vgo.transform);
        var raw = vgo.GetComponent<RawImage>(); raw.texture = m_Textura; raw.raycastTarget = false;
    }

    static void Llenar(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    IEnumerator Arrancar()
    {
        for (int intento = 0; intento < 2; intento++)
        {
            videoPlayer.Prepare();
            float t = 0f;
            while (!videoPlayer.isPrepared && t < esperaMaxima) { t += Time.unscaledDeltaTime; yield return null; }
            if (videoPlayer.isPrepared)
            {
                // espera a que la pantalla vaya fluida (al abrir el juego hay unos segundos de carga);
                // si se arranca durante esa carga, el video avanza sin verse y solo se ve el final
                int fluidos = 0; float espera = 0f;
                while (fluidos < 15 && espera < 5f)
                {
                    espera += Time.unscaledDeltaTime;
                    fluidos = Time.unscaledDeltaTime < 0.05f ? fluidos + 1 : 0;
                    yield return null;
                }
                videoPlayer.time = 0;
                videoPlayer.Play();
                t = 0f;
                while (videoPlayer.frame <= 0 && t < esperaMaxima) { t += Time.unscaledDeltaTime; yield return null; }
                if (videoPlayer.frame > 0) yield break; // ya se está viendo
            }
            Debug.LogWarning("Video de intro: no arrancó, se intenta otra vez");
            videoPlayer.Stop();
            yield return null;
        }
        Continuar(); // no se pudo: se sigue al juego en vez de dejar la pantalla quieta
    }

    /// <summary>Lo llama el botón "Saltar" o el final del video.</summary>
    public void Continuar()
    {
        if (m_Cargando) return;
        m_Cargando = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaSiguiente);
    }

    void OnDestroy()
    {
        if (m_Textura != null) m_Textura.Release();
    }
}
