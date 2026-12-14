using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using TMPro;

public class PieceCounter : MonoBehaviour
{
    public static PieceCounter Instance;

    [Header("UI")]
    public TMP_Text piecesText;
    public int totalPieces = 10;

    [Header("Sounds")]
    [Tooltip("Plays when a piece is picked up. If empty, the Año Viejo piece pickup sound is used.")]
    [FormerlySerializedAs("sonidoRecoger")] public AudioClip pickupSound;
    [Tooltip("Plays when all pieces are complete. If empty, the victory sound is used.")]
    [FormerlySerializedAs("sonidoCompleto")] public AudioClip completeSound;
    [FormerlySerializedAs("volumen")] [Range(0f, 1f)] public float volume = 0.9f;
    AudioSource m_Audio;

    [Header("Event when complete")]
    public UnityEvent onAllPiecesCollected;

    /// <summary>Called every time a piece is picked up, with the total collected.</summary>
    public event System.Action<int> PieceCollected;
    public int Collected => collectedPieces;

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
            // Only removes this duplicated component; it does not delete the object (it could be the Canvas or the text).
            Debug.LogWarning("There is more than one PieceCounter in the scene. Ignoring the one on " + name, this);
            Destroy(this);
        }
    }

    private void Start()
    {
        if (pickupSound == null) pickupSound = Resources.Load<AudioClip>("Sonidos/recoleccion");
        if (completeSound == null) completeSound = Resources.Load<AudioClip>("Sonidos/victoria");
        m_Audio = gameObject.AddComponent<AudioSource>();
        m_Audio.playOnAwake = false;
        m_Audio.spatialBlend = 0f; // heard the same across the whole screen
        UpdateUI();
    }

    public void AddPiece(int amount = 1)
    {
        collectedPieces += amount;
        if (m_Audio != null && pickupSound != null) m_Audio.PlayOneShot(pickupSound, volume);
        PieceCollected?.Invoke(collectedPieces);
        UpdateUI();

        if (!completedTriggered && collectedPieces >= totalPieces)
        {
            completedTriggered = true;
            if (m_Audio != null && completeSound != null) m_Audio.PlayOneShot(completeSound, volume);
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
