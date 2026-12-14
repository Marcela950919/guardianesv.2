using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using TMPro;

/// <summary>
/// Juego del Año Viejo: el jugador recoge las piezas, las lleva sobre la cabeza y las entrega
/// en un solo punto. Al entregar todas aparece el Año Viejo completo, el mensaje "¡Ganaste!"
/// y luego el video de los años viejos (si está asignado).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Interfaz")]
    public TMP_Text scoreText;
    [Tooltip("Mensaje que se muestra al empezar el juego.")]
    [TextArea(2, 4)] public string mensajeInicial = "Camina con W A S D hasta el Artesano, el Danzante y el Negrito para conseguir las piezas del Año Viejo";
    public float segundosMensajeInicial = 10f;

    [Header("Piezas que lleva el jugador")]
    public Transform jugador;
    [Tooltip("Dónde se apilan las piezas cargadas. Si está vacío se crea sobre la cabeza del jugador.")]
    public Transform puntoDeCarga;
    public float alturaSobreJugador = 1.35f;
    public float separacionPiezas = 0.4f;
    public float escalaPiezaCargada = 0.4f;
    [Tooltip("Cuántas piezas puede llevar a la vez. Con 1, debe llevar pieza por pieza al punto de entrega.")]
    [Min(1)] public int maxPiezasCargadas = 1;
    [Tooltip("Segundos que se muestra el aviso \"ya llevas una pieza\".")]
    public float duracionAviso = 2.5f;

    [Header("Victoria")]
    public GameObject victoryPanel;
    public GameObject fullAnoViejoModel;
    [Tooltip("Objetos que se esconden al ganar (letrero del punto de entrega, botón de salir, etc.).")]
    public GameObject[] ocultarAlGanar;
    [Tooltip("Segundos que se muestra \"¡Ganaste!\" antes de empezar el video.")]
    public float segundosAntesDelVideo = 4f;
    [Tooltip("Video de los años viejos. Si no tiene clip, se queda el mensaje de victoria con el botón para volver al mapa.")]
    public VideoPlayer videoAnosViejos;
    public GameObject pantallaVideo;
    public string escenaAlTerminar = "mapa";

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip collectionSFX;
    public AudioClip victorySFX;

    struct Origen { public Transform padre; public Vector3 pos; public Quaternion rot; public Vector3 escala; }
    readonly List<GameObject> m_Cargadas = new List<GameObject>();
    readonly Dictionary<GameObject, Origen> m_Origenes = new Dictionary<GameObject, Origen>();
    readonly Dictionary<GameObject, float> m_NoRecogerHasta = new Dictionary<GameObject, float>();
    string m_Mensaje;
    float m_MensajeHasta = -1f;
    int m_Total;
    int m_Entregadas;
    bool m_Victoria;
    bool m_Saliendo;
    float m_AvisoHasta = -1f;

    public int Total => m_Total;
    public int Entregadas => m_Entregadas;
    public int Cargadas => m_Cargadas.Count;
    public bool Ganado => m_Victoria;

    void Awake()
    {
        if (instance == null) instance = this;
        m_Total = Mathf.Max(1, FindObjectsByType<CollectiblePiece>(FindObjectsInactive.Include).Length);
    }

    void Start()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
        if (puntoDeCarga == null && jugador != null)
        {
            puntoDeCarga = new GameObject("PiezasCargadas").transform;
            puntoDeCarga.SetParent(jugador, false);
            puntoDeCarga.localPosition = new Vector3(0f, alturaSobreJugador, 0f);
        }
        if (pantallaVideo != null) pantallaVideo.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (fullAnoViejoModel != null) fullAnoViejoModel.SetActive(false);
        if (!string.IsNullOrEmpty(mensajeInicial)) MostrarMensaje(mensajeInicial, segundosMensajeInicial);
        else UpdateUI();
    }

    /// <summary>Lo llama cada pieza cuando el jugador la toca: la pieza pasa a ir sobre su cabeza.</summary>
    public void RecogerPieza(GameObject pieza)
    {
        if (m_Victoria || pieza == null || m_Cargadas.Contains(pieza)) return;
        if (m_NoRecogerHasta.TryGetValue(pieza, out var hasta) && Time.time < hasta) return; // se acaba de caer
        if (m_Mensaje == mensajeInicial) m_MensajeHasta = -1f; // el mensaje de inicio ya cumplió su función
        if (m_Cargadas.Count >= maxPiezasCargadas)
        {
            // Ya tiene las manos ocupadas: la pieza se queda en su sitio hasta que entregue la que lleva.
            if (Time.time >= m_AvisoHasta) { m_AvisoHasta = Time.time + duracionAviso; UpdateUI(); Invoke(nameof(UpdateUI), duracionAviso + 0.05f); }
            return;
        }

        if (!m_Origenes.ContainsKey(pieza)) // se guarda solo la primera vez: su lugar y altura originales
            m_Origenes[pieza] = new Origen { padre = pieza.transform.parent, pos = pieza.transform.position, rot = pieza.transform.rotation, escala = pieza.transform.localScale };
        foreach (var c in pieza.GetComponentsInChildren<Collider>()) c.enabled = false;
        var brillo = pieza.GetComponent<PieceHighlight>();
        if (brillo != null) brillo.enabled = false;

        if (puntoDeCarga != null)
        {
            pieza.transform.SetParent(puntoDeCarga, true);
            pieza.transform.localPosition = new Vector3(0f, m_Cargadas.Count * separacionPiezas, 0f);
            // conserva cómo estaba en el piso (por ejemplo la careta con el sombrero arriba), solo sin el giro de lado
            pieza.transform.rotation = Quaternion.Euler(0f, puntoDeCarga.eulerAngles.y, 0f) * Quaternion.Euler(0f, -m_Origenes[pieza].rot.eulerAngles.y, 0f) * m_Origenes[pieza].rot;
            pieza.transform.localScale = Vector3.one * escalaPiezaCargada;
        }
        m_Cargadas.Add(pieza);
        BorrarAviso();

        if (audioSource != null && collectionSFX != null) audioSource.PlayOneShot(collectionSFX);
        UpdateUI();
    }

    /// <summary>Lo llama el punto de entrega cuando el jugador llega con piezas.</summary>
    public void EntregarPiezas(Transform destino)
    {
        if (m_Victoria || m_Cargadas.Count == 0) return;
        var piezas = new List<GameObject>(m_Cargadas);
        m_Cargadas.Clear();
        BorrarAviso();
        UpdateUI();
        StartCoroutine(AnimarEntrega(piezas, destino));
    }

    /// <summary>
    /// Lo llaman los obstáculos: el jugador suelta lo que lleva y cada pieza vuelve a su lugar,
    /// así que tiene que ir a buscarla otra vez. Devuelve true si llevaba algo.
    /// </summary>
    public bool SoltarPiezas(string mensaje) => SoltarPiezas(mensaje, null);

    /// <summary>
    /// Suelta las piezas que lleva. Con dondeCae, la pieza cae al suelo en ese punto (para recogerla otra vez);
    /// sin él, vuelve a su lugar de origen.
    /// </summary>
    public bool SoltarPiezas(string mensaje, Vector3? dondeCae)
    {
        if (m_Victoria || m_Cargadas.Count == 0) return false;
        var suelo = Terrain.activeTerrain;
        foreach (var pieza in m_Cargadas)
        {
            if (pieza == null) continue;
            if (m_Origenes.TryGetValue(pieza, out var o))
            {
                pieza.transform.SetParent(o.padre, false);
                Vector3 pos = o.pos;
                if (dondeCae.HasValue)
                {
                    // misma altura sobre el suelo que tenía en su lugar original
                    float alturaOrigen = suelo != null ? o.pos.y - (suelo.SampleHeight(o.pos) + suelo.transform.position.y) : o.pos.y;
                    Vector3 d = dondeCae.Value;
                    float sueloAqui = suelo != null ? suelo.SampleHeight(d) + suelo.transform.position.y : 0f;
                    pos = new Vector3(d.x, sueloAqui + alturaOrigen, d.z);
                }
                pieza.transform.SetPositionAndRotation(pos, o.rot);
                pieza.transform.localScale = o.escala;
            }
            m_NoRecogerHasta[pieza] = Time.time + 1.5f;
            foreach (var c in pieza.GetComponentsInChildren<Collider>()) c.enabled = true;
            var brillo = pieza.GetComponent<PieceHighlight>();
            if (brillo != null) brillo.enabled = true;
        }
        m_Cargadas.Clear();
        BorrarAviso();
        MostrarMensaje(mensaje, 3f);
        return true;
    }

    /// <summary>Quita el mensaje de inicio (por ejemplo, al llegar con un personaje).</summary>
    public void QuitarMensajeInicial()
    {
        if (m_Mensaje == mensajeInicial && m_MensajeHasta > 0f) { m_MensajeHasta = -1f; UpdateUI(); }
    }

    /// <summary>Muestra un mensaje corto debajo del contador.</summary>
    public void MostrarMensaje(string mensaje, float segundos)
    {
        if (string.IsNullOrEmpty(mensaje)) return;
        m_Mensaje = mensaje;
        m_MensajeHasta = Time.time + segundos;
        UpdateUI();
        CancelInvoke(nameof(RefrescarMensaje));
        Invoke(nameof(RefrescarMensaje), segundos + 0.05f);
    }

    void RefrescarMensaje() => UpdateUI();

    void BorrarAviso()
    {
        m_AvisoHasta = -1f;
        CancelInvoke(nameof(UpdateUI));
    }

    IEnumerator AnimarEntrega(List<GameObject> piezas, Transform destino)
    {
        Vector3 fin = destino != null ? destino.position + Vector3.up : Vector3.zero;
        foreach (var pieza in piezas)
        {
            if (pieza == null) continue;
            pieza.transform.SetParent(null, true);
            Vector3 inicio = pieza.transform.position;
            Vector3 escala = pieza.transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                // vuela en arco hacia el punto de entrega y se encoge
                pieza.transform.position = Vector3.Lerp(inicio, fin, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f;
                pieza.transform.localScale = Vector3.Lerp(escala, escala * 0.3f, t);
                yield return null;
            }
            pieza.SetActive(false);
            m_Entregadas++;
            if (audioSource != null && collectionSFX != null) audioSource.PlayOneShot(collectionSFX);
            UpdateUI();
        }
        if (m_Entregadas >= m_Total) StartCoroutine(Victoria());
    }

    void UpdateUI()
    {
        if (scoreText == null) return;
        string texto = "Piezas entregadas: " + m_Entregadas + " / " + m_Total;
        if (Time.time < m_MensajeHasta)
            texto += "\n" + m_Mensaje;
        else if (Time.time < m_AvisoHasta)
            texto += "\nYa llevas una pieza: entrégala primero en el Año Viejo";
        else if (m_Cargadas.Count > 0)
            texto += m_Cargadas.Count == 1 ? "\nLlevas 1 pieza: llévala al Año Viejo" : "\nLlevas " + m_Cargadas.Count + " piezas: llévalas al Año Viejo";
        scoreText.text = texto;
    }

    IEnumerator Victoria()
    {
        m_Victoria = true;
        if (audioSource != null && victorySFX != null) audioSource.PlayOneShot(victorySFX);
        if (fullAnoViejoModel != null) fullAnoViejoModel.SetActive(true);
        if (ocultarAlGanar != null) foreach (var o in ocultarAlGanar) if (o != null) o.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);

        if (videoAnosViejos == null || (videoAnosViejos.clip == null && string.IsNullOrEmpty(videoAnosViejos.url)))
            yield break; // sin video: se queda el panel con el botón "Regresar al mapa"

        yield return new WaitForSeconds(segundosAntesDelVideo);
        VerVideo();
    }

    /// <summary>Muestra el video de los años viejos (también se puede llamar desde un botón).</summary>
    public void VerVideo()
    {
        if (videoAnosViejos == null || (videoAnosViejos.clip == null && string.IsNullOrEmpty(videoAnosViejos.url))) return;
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (pantallaVideo != null) pantallaVideo.SetActive(true);
        videoAnosViejos.isLooping = false;
        videoAnosViejos.loopPointReached -= AlTerminarVideo;
        videoAnosViejos.loopPointReached += AlTerminarVideo;
        videoAnosViejos.Play();
    }

    void AlTerminarVideo(VideoPlayer vp) => VolverAlMapa();

    /// <summary>Botones "Regresar al mapa" y "Saltar", y el final del video.</summary>
    public void VolverAlMapa()
    {
        if (m_Saliendo) return;
        m_Saliendo = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaAlTerminar);
    }
}
