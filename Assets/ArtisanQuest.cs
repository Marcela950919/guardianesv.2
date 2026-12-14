using UnityEngine;
using TMPro;

/// <summary>
/// Manages the timed wood collection minigame for the Artisan NPC.
/// Awards a New Year effigy piece via GameManager upon completion.
/// </summary>
public class ArtisanQuest : MonoBehaviour
{
    public static ArtisanQuest instance;

    [Header("Quest Settings")]
    public float timeLimit = 30f;
    public int targetLogs = 3;
    public GameObject[] woodLogs;
    [Tooltip("Año Viejo piece that appears when the mission is completed.")]
    public GameObject rewardPiece;

    [Header("UI & Accessibility (WCAG)")]
    public GameObject questPanel;
    public TMP_Text timerText;
    public TMP_Text logCounterText;
    public TMP_Text subtitleText;


    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip logCollectSFX;
    public AudioClip questCompleteSFX;
    public AudioClip questFailSFX;

    private float currentTime;
    private int collectedLogs = 0;
    private bool isQuestActive = false;
    private bool isQuestCompleted = false;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    private void Start()
    {
        if (questPanel != null) questPanel.SetActive(false);
        SetLogsActive(false);
    }

    private void Update()
    {
        if (!isQuestActive) return;

        currentTime -= Time.deltaTime;
        if (timerText != null)
        {
            timerText.text = "Tiempo: " + Mathf.CeilToInt(currentTime) + " s";
        }

        if (currentTime <= 0f)
        {
            FailQuest();
        }
    }

    /// <summary>
    /// Starts or restarts the timed wood collection mission.
    /// </summary>
    public void StartQuest()
    {
        if (isQuestCompleted || isQuestActive) return;

        collectedLogs = 0;
        currentTime = timeLimit;
        isQuestActive = true;

        if (questPanel != null) questPanel.SetActive(true);
        UpdateLogUI();
        SetLogsActive(true);
        HideSubtitle(); // the Artisan already explains it and the panel shows the time and the logs
    }

    /// <summary>
    /// Called by WoodLogCollectible when the player touches a log.
    /// </summary>
    public void CollectLog()
    {
        if (!isQuestActive) return;

        collectedLogs++;
        UpdateLogUI();

        if (audioSource != null && logCollectSFX != null)
        {
            audioSource.PlayOneShot(logCollectSFX);
        }

        ShowSubtitle("¡Tronco recogido!", 2f);

        if (collectedLogs >= targetLogs)
        {
            CompleteQuest();
        }
    }

    private void CompleteQuest()
    {
        isQuestActive = false;
        isQuestCompleted = true;

        if (questPanel != null) questPanel.SetActive(false);
        if (audioSource != null && questCompleteSFX != null)
        {
            audioSource.PlayOneShot(questCompleteSFX);
        }

        // Message when receiving the artisan's piece
        ShowSubtitle("¡Lo lograste! Recoge la ropa vieja y llévala al Año Viejo", 8f);

        // The Año Viejo piece appears so the player can pick it up and take it to the delivery point
        if (rewardPiece != null) rewardPiece.SetActive(true);
    }

    private void FailQuest()
    {
        isQuestActive = false;
        SetLogsActive(false);

        if (questPanel != null) questPanel.SetActive(false);
        if (audioSource != null && questFailSFX != null)
        {
            audioSource.PlayOneShot(questFailSFX);
        }

        ShowSubtitle("Se acabó el tiempo. Vuelve con el Artesano para intentarlo otra vez", 8f);
    }

    private void UpdateLogUI()
    {
        if (logCounterText != null)
        {
            logCounterText.text = "Troncos dorados: " + collectedLogs + " / " + targetLogs;
        }
    }

    private void SetLogsActive(bool state)
    {
        if (woodLogs == null) return;
        foreach (GameObject log in woodLogs)
        {
            if (log != null) log.SetActive(state);
        }
    }

    private void ShowSubtitle(string message, float seconds)
    {
        if (subtitleText != null)
        {
            subtitleText.text = message;
            subtitleText.gameObject.SetActive(true);
            CancelInvoke(nameof(HideSubtitle));
            Invoke(nameof(HideSubtitle), seconds);
        }
    }

    private void HideSubtitle()
    {
        if (subtitleText != null) subtitleText.gameObject.SetActive(false);
    }
}