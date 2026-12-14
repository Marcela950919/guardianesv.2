using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles proximity dialogue, portrait display, and optional timed quest activation
/// when the player enters an NPC trigger zone.
/// </summary>
public class NPCInteraction : MonoBehaviour
{
    [Header("Canvas UI References")]
    public GameObject dialoguePanel;          // DialogBox Object
    public TMP_Text dialogueText;             // TextoDialogo Object
    public Image characterPortraitImage;     // Portrait/Character Object

    [Header("NPC Content")]
    [TextArea(3, 5)]
    public string npcMessage;                 // Specific message for this character
    public Sprite npcPortrait;                // Character 2D portrait sprite
    public GameObject rewardPiece;            // New Year's Eve effigy piece object

    [Header("Timed Quest Option (Artisan)")]
    public bool startsArtisanQuest = false;   // Enable only on NPC_Artesano

    // The reward piece (for example the mask of the Año Viejo Viajero) must be
    // hidden at the start and appear only when the player reaches this character,
    // even if it was left active in the scene while editing it.
    private void Start()
    {
        if (rewardPiece != null && rewardPiece != gameObject && !transform.IsChildOf(rewardPiece.transform))
            rewardPiece.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.instance != null) GameManager.instance.ClearStartMessage();

            // Show the dialogue panel
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            // Update dialogue text for this NPC
            if (dialogueText != null)
            {
                dialogueText.text = npcMessage;
            }

            // Update portrait sprite for this NPC
            if (characterPortraitImage != null && npcPortrait != null)
            {
                characterPortraitImage.sprite = npcPortrait;
            }

            // Show the collectible piece if assigned directly to this NPC
            if (rewardPiece != null)
            {
                rewardPiece.SetActive(true);
            }

            // Start the timed wood collection quest if this NPC is the Artisan
            if (startsArtisanQuest && ArtisanQuest.instance != null)
            {
                ArtisanQuest.instance.StartQuest();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Hide the dialogue panel when the player leaves the trigger zone
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }
        }
    }
}