using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mini-game of the Año Viejo Bailarín (dancer): the player presses SPACE to stomp and fill the sawdust sack.
/// </summary>
public class DancerMiniGame : MonoBehaviour
{
    [Header("UI references")]
    public GameObject dialoguePanel;          // CuadroDialogo object
    public TMP_Text dialogueText;             // TextoDialogo object
    public Image characterPortraitImage;     // RetratoPersonaje object
    public Slider progressBar;                // BarraAserrin object

    [Header("Content and settings")]
    public Sprite npcPortrait;                // 2D photo of the dancer
    public GameObject rewardPiece;            // PiezaAnoViejo (1) object
    public int requiredPresses = 10;          // Number of times to press Space

    private int currentPresses = 0;
    private bool isGameActive = false;
    private bool isCompleted = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.instance != null) GameManager.instance.ClearStartMessage();
            if (dialoguePanel != null) dialoguePanel.SetActive(true);

            // Set the photo of the Año Viejo Bailarín
            if (characterPortraitImage != null && npcPortrait != null)
            {
                characterPortraitImage.sprite = npcPortrait;
            }

            if (!isCompleted)
            {
                // Start the minigame
                if (dialogueText != null) 
                {
                    dialogueText.text = "¡Soy el Año Viejo Bailarín! Zapatea conmigo al ritmo del carnaval: presiona ESPACIO " + requiredPresses + " veces para llenar el costal de aserrín.";
                }

                if (progressBar != null)
                {
                    progressBar.gameObject.SetActive(true);
                    progressBar.value = 0;
                }

                currentPresses = 0;
                isGameActive = true;
            }
            else
            {
                // If you have already completed it previously
                if (dialogueText != null) dialogueText.text = "¡Qué buen zapateo! Ya llenamos el costal de aserrín.";
                if (progressBar != null) progressBar.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        // Detect whether the player is inside the zone and presses SPACE
        if (isGameActive && !isCompleted && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            currentPresses++;

            // Update the bar's value (from 0 to 1)
            if (progressBar != null)
            {
                progressBar.value = (float)currentPresses / requiredPresses;
            }

            // Did you complete the pulses?
            if (currentPresses >= requiredPresses)
            {
                isCompleted = true;
                isGameActive = false;

                // Victory message
                if (dialogueText != null)
                {
                    dialogueText.text = "¡Eso es bailar! El costal quedó lleno de aserrín. Pasa por encima para recogerlo y llévalo al Año Viejo.";
                }

                // Hide the bar and show the reward
                if (progressBar != null) progressBar.gameObject.SetActive(false);
                if (rewardPiece != null) rewardPiece.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isGameActive = false;

            if (dialoguePanel != null) dialoguePanel.SetActive(false);
            if (progressBar != null) progressBar.gameObject.SetActive(false);
        }
    }
}