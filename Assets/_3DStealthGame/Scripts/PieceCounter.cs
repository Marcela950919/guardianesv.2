using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class PieceCounter : MonoBehaviour
{
    public static PieceCounter Instance;

    [Header("Interfaz")]
    public TMP_Text piecesText;
    public int totalPieces = 10;

    [Header("Sonidos")]
    [Tooltip("Suena al recoger una pieza. Si está vacío, usa el de recoger piezas del Año Viejo.")]
    public AudioClip sonidoRecoger;
    [Tooltip("Suena al completar todas las piezas. Si está vacío, usa el sonido de victoria.")]
    public AudioClip sonidoCompleto;
    [Range(0f, 1f)] public float volumen = 0.9f;
    AudioSource m_Audio;

    [Header("Evento al completar")]
    public UnityEvent onAllPiecesCollected;

    /// <summary>Se llama cada vez que se recoge una pieza, con el total recogido.</summary>
    public event System.Action<int> PiezaRecogida;
    public int Recogidas => collectedPieces;

    private int collectedPieces = 0;
    private bool completedTriggered = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            // Solo quita este componente duplicado; no borra el objeto (podría ser el Canvas o el texto).
            Debug.LogWarning("Hay más de un PieceCounter en la escena. Se ignora el de " + name, this);
            Destroy(this);
        }
    }

    private void Start()
    {
        if (sonidoRecoger == null) sonidoRecoger = Resources.Load<AudioClip>("Sonidos/recoleccion");
        if (sonidoCompleto == null) sonidoCompleto = Resources.Load<AudioClip>("Sonidos/victoria");
        m_Audio = gameObject.AddComponent<AudioSource>();
        m_Audio.playOnAwake = false;
        m_Audio.spatialBlend = 0f; // se oye igual en toda la pantalla
        UpdateUI();
    }

    public void AddPiece(int amount = 1)
    {
        collectedPieces += amount;
        if (m_Audio != null && sonidoRecoger != null) m_Audio.PlayOneShot(sonidoRecoger, volumen);
        PiezaRecogida?.Invoke(collectedPieces);
        UpdateUI();

        if (!completedTriggered && collectedPieces >= totalPieces)
        {
            completedTriggered = true;
            if (m_Audio != null && sonidoCompleto != null) m_Audio.PlayOneShot(sonidoCompleto, volumen);
            onAllPiecesCollected?.Invoke();
        }
    }

    private void UpdateUI()
    {
        if (piecesText != null)
        {
            piecesText.text = "Piezas: " + collectedPieces + " / " + totalPieces;
        }
    }
}