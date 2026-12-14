using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.Video;
using TMPro;

/// <summary>
/// Año Viejo game: the player picks up the pieces, carries them on their head and delivers them
/// at a single point. When all are delivered the complete Año Viejo appears, the "¡Ganaste!" message
/// and then the video of the años viejos (if assigned).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI")]
    public TMP_Text scoreText;
    [Tooltip("Message shown when the game starts.")]
    [FormerlySerializedAs("mensajeInicial")] [TextArea(2, 4)] public string startMessage = "Camina con W A S D hasta el Artesano, el Danzante y el Negrito para conseguir las piezas del Año Viejo";
    [FormerlySerializedAs("segundosMensajeInicial")] public float startMessageSeconds = 10f;

    [Header("Pieces carried by the player")]
    [FormerlySerializedAs("jugador")] public Transform player;
    [Tooltip("Where carried pieces are stacked. If empty, it is created above the player's head.")]
    [FormerlySerializedAs("puntoDeCarga")] public Transform carryPoint;
    [FormerlySerializedAs("alturaSobreJugador")] public float heightAbovePlayer = 1.35f;
    [FormerlySerializedAs("separacionPiezas")] public float pieceSpacing = 0.4f;
    [FormerlySerializedAs("escalaPiezaCargada")] public float carriedPieceScale = 0.4f;
    [Tooltip("How many pieces can be carried at once. With 1, pieces must be taken one by one to the delivery point.")]
    [FormerlySerializedAs("maxPiezasCargadas")] [Min(1)] public int maxCarriedPieces = 1;
    [Tooltip("Seconds the \"you already carry a piece\" warning is shown.")]
    [FormerlySerializedAs("duracionAviso")] public float warningDuration = 2.5f;

    [Header("Victory")]
    public GameObject victoryPanel;
    public GameObject fullAnoViejoModel;
    [Tooltip("Objects hidden when winning (delivery point sign, exit button, etc.).")]
    [FormerlySerializedAs("ocultarAlGanar")] public GameObject[] hideOnWin;
    [Tooltip("Seconds \"¡Ganaste!\" is shown before the video starts.")]
    [FormerlySerializedAs("segundosAntesDelVideo")] public float secondsBeforeVideo = 4f;
    [Tooltip("Video of the años viejos. If it has no clip, the victory message stays with the button to go back to the map.")]
    [FormerlySerializedAs("videoAnosViejos")] public VideoPlayer oldYearsVideo;
    [FormerlySerializedAs("pantallaVideo")] public GameObject videoScreen;
    [FormerlySerializedAs("escenaAlTerminar")] public string sceneOnFinish = "mapa";

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip collectionSFX;
    public AudioClip victorySFX;

    struct Origin { public Transform parent; public Vector3 pos; public Quaternion rot; public Vector3 scale; }
    readonly List<GameObject> m_Carried = new List<GameObject>();
    readonly Dictionary<GameObject, Origin> m_Origins = new Dictionary<GameObject, Origin>();
    readonly Dictionary<GameObject, float> m_NoPickupUntil = new Dictionary<GameObject, float>();
    string m_Message;
    float m_MessageUntil = -1f;
    int m_Total;
    int m_Delivered;
    bool m_Victory;
    bool m_Leaving;
    float m_WarningUntil = -1f;

    public int Total => m_Total;
    public int Delivered => m_Delivered;
    public int Carried => m_Carried.Count;
    public bool HasWon => m_Victory;

    void Awake()
    {
        if (instance == null) instance = this;
        m_Total = Mathf.Max(1, FindObjectsByType<CollectiblePiece>(FindObjectsInactive.Include).Length);
    }

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (carryPoint == null && player != null)
        {
            carryPoint = new GameObject("PiezasCargadas").transform;
            carryPoint.SetParent(player, false);
            carryPoint.localPosition = new Vector3(0f, heightAbovePlayer, 0f);
        }
        if (videoScreen != null) videoScreen.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (fullAnoViejoModel != null) fullAnoViejoModel.SetActive(false);
        if (!string.IsNullOrEmpty(startMessage)) ShowMessage(startMessage, startMessageSeconds);
        else UpdateUI();
    }

    /// <summary>Called by each piece when the player touches it: the piece goes on top of the player's head.</summary>
    public void PickUpPiece(GameObject piece)
    {
        if (m_Victory || piece == null || m_Carried.Contains(piece)) return;
        if (m_NoPickupUntil.TryGetValue(piece, out var until) && Time.time < until) return; // it has just fallen
        if (m_Message == startMessage) m_MessageUntil = -1f; // the start message has done its job
        if (m_Carried.Count >= maxCarriedPieces)
        {
            // hands already full: the piece stays where it is until the carried one is delivered
            if (Time.time >= m_WarningUntil) { m_WarningUntil = Time.time + warningDuration; UpdateUI(); Invoke(nameof(UpdateUI), warningDuration + 0.05f); }
            return;
        }

        if (!m_Origins.ContainsKey(piece)) // saved only the first time: its original place and height
            m_Origins[piece] = new Origin { parent = piece.transform.parent, pos = piece.transform.position, rot = piece.transform.rotation, scale = piece.transform.localScale };
        foreach (var c in piece.GetComponentsInChildren<Collider>()) c.enabled = false;
        var glow = piece.GetComponent<PieceHighlight>();
        if (glow != null) glow.enabled = false;

        if (carryPoint != null)
        {
            // SetParent(…, true) keeps how it looked on the floor (the mask with its hat up)
            piece.transform.SetParent(carryPoint, true);
            piece.transform.localPosition = new Vector3(0f, m_Carried.Count * pieceSpacing, 0f);
            piece.transform.localScale = Vector3.one * carriedPieceScale;
        }
        m_Carried.Add(piece);
        ClearWarning();

        if (audioSource != null && collectionSFX != null) audioSource.PlayOneShot(collectionSFX);
        UpdateUI();
    }

    /// <summary>Called by the delivery point when the player arrives with pieces.</summary>
    public void DeliverPieces(Transform target)
    {
        if (m_Victory || m_Carried.Count == 0) return;
        var pieces = new List<GameObject>(m_Carried);
        m_Carried.Clear();
        ClearWarning();
        UpdateUI();
        StartCoroutine(AnimateDelivery(pieces, target));
    }

    /// <summary>
    /// Called by obstacles: the player drops what they carry and each piece goes back to its place,
    /// so they have to go and get it again. Returns true if they were carrying something.
    /// </summary>
    public bool DropPieces(string message) => DropPieces(message, null);

    /// <summary>
    /// Drops the carried pieces. With whereItFalls, the piece falls to the ground at that point (to be picked up again);
    /// without it, it goes back to its original place.
    /// </summary>
    public bool DropPieces(string message, Vector3? whereItFalls)
    {
        if (m_Victory || m_Carried.Count == 0) return false;
        var ground = Terrain.activeTerrain;
        foreach (var piece in m_Carried)
        {
            if (piece == null) continue;
            if (m_Origins.TryGetValue(piece, out var o))
            {
                piece.transform.SetParent(o.parent, false);
                Vector3 pos = o.pos;
                if (whereItFalls.HasValue)
                {
                    // same height above the ground as in its original place
                    float originHeight = ground != null ? o.pos.y - (ground.SampleHeight(o.pos) + ground.transform.position.y) : o.pos.y;
                    Vector3 d = whereItFalls.Value;
                    float groundHere = ground != null ? ground.SampleHeight(d) + ground.transform.position.y : 0f;
                    pos = new Vector3(d.x, groundHere + originHeight, d.z);
                }
                piece.transform.SetPositionAndRotation(pos, o.rot);
                piece.transform.localScale = o.scale;
            }
            m_NoPickupUntil[piece] = Time.time + 1.5f;
            foreach (var c in piece.GetComponentsInChildren<Collider>()) c.enabled = true;
            var glow = piece.GetComponent<PieceHighlight>();
            if (glow != null) glow.enabled = true;
        }
        m_Carried.Clear();
        ClearWarning();
        ShowMessage(message, 3f);
        return true;
    }

    /// <summary>Removes the start message (for example, when reaching a character).</summary>
    public void ClearStartMessage()
    {
        if (m_Message == startMessage && m_MessageUntil > 0f) { m_MessageUntil = -1f; UpdateUI(); }
    }

    /// <summary>Shows a short message under the counter.</summary>
    public void ShowMessage(string message, float seconds)
    {
        if (string.IsNullOrEmpty(message)) return;
        m_Message = message;
        m_MessageUntil = Time.time + seconds;
        UpdateUI();
        CancelInvoke(nameof(RefreshMessage));
        Invoke(nameof(RefreshMessage), seconds + 0.05f);
    }

    void RefreshMessage() => UpdateUI();

    void ClearWarning()
    {
        m_WarningUntil = -1f;
        CancelInvoke(nameof(UpdateUI));
    }

    IEnumerator AnimateDelivery(List<GameObject> pieces, Transform target)
    {
        Vector3 end = target != null ? target.position + Vector3.up : Vector3.zero;
        foreach (var piece in pieces)
        {
            if (piece == null) continue;
            piece.transform.SetParent(null, true);
            Vector3 start = piece.transform.position;
            Vector3 scale = piece.transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                // flies in an arc towards the delivery point and shrinks
                piece.transform.position = Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f;
                piece.transform.localScale = Vector3.Lerp(scale, scale * 0.3f, t);
                yield return null;
            }
            piece.SetActive(false);
            m_Delivered++;
            if (audioSource != null && collectionSFX != null) audioSource.PlayOneShot(collectionSFX);
            UpdateUI();
        }
        if (m_Delivered >= m_Total) StartCoroutine(Victory());
    }

    void UpdateUI()
    {
        if (scoreText == null) return;
        string text = "Piezas entregadas: " + m_Delivered + " / " + m_Total;
        if (Time.time < m_MessageUntil)
            text += "\n" + m_Message;
        else if (Time.time < m_WarningUntil)
            text += "\nYa llevas una pieza: entrégala primero en el Año Viejo";
        else if (m_Carried.Count > 0)
            text += m_Carried.Count == 1 ? "\nLlevas 1 pieza: llévala al Año Viejo" : "\nLlevas " + m_Carried.Count + " piezas: llévalas al Año Viejo";
        scoreText.text = text;
    }

    IEnumerator Victory()
    {
        m_Victory = true;
        if (audioSource != null && victorySFX != null) audioSource.PlayOneShot(victorySFX);
        if (fullAnoViejoModel != null) fullAnoViejoModel.SetActive(true);
        if (hideOnWin != null) foreach (var o in hideOnWin) if (o != null) o.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);

        if (oldYearsVideo == null || (oldYearsVideo.clip == null && string.IsNullOrEmpty(oldYearsVideo.url)))
            yield break; // no video: the panel stays with the "Regresar al mapa" button

        yield return new WaitForSeconds(secondsBeforeVideo);
        PlayVideo();
    }

    /// <summary>Shows the años viejos video (it can also be called from a button).</summary>
    public void PlayVideo()
    {
        if (oldYearsVideo == null || (oldYearsVideo.clip == null && string.IsNullOrEmpty(oldYearsVideo.url))) return;
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (videoScreen != null) videoScreen.SetActive(true);
        oldYearsVideo.isLooping = false;
        oldYearsVideo.loopPointReached -= OnVideoFinished;
        oldYearsVideo.loopPointReached += OnVideoFinished;
        oldYearsVideo.Play();
    }

    void OnVideoFinished(VideoPlayer vp) => ReturnToMap();

    /// <summary>"Regresar al mapa" and "Saltar" buttons, and the end of the video.</summary>
    public void ReturnToMap()
    {
        if (m_Leaving) return;
        m_Leaving = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneOnFinish);
    }

    /// <summary>"Salir" button: goes back to the start of the game (where the Play button is).</summary>
    public void ExitGame()
    {
        if (m_Leaving) return;
        m_Leaving = true;
        ExitToStart.Go();
    }
}
