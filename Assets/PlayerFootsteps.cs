using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

/// <summary>
/// Handles player movement sound feedback at set intervals to enhance accessibility.
/// </summary>
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Audio Configuration")]
    public AudioSource audioSource;
    public AudioClip footstepSFX;

    [Header("Footstep Timing")]
    public float stepInterval = 0.4f;

    [Tooltip("Footstep volume (0 = muted, 1 = full).")]
    [FormerlySerializedAs("volumen")] [Range(0f, 1f)] public float volume = 0.3f;

    private float timer = 0f;

    void Start()
    {
        // Ensure looping is disabled so steps don't play infinitely
        if (audioSource != null)
        {
            audioSource.loop = false;
        }
    }

    void Update()
    {
        // Check movement input from WASD or Arrow keys
        // Unity's new input controls (Input System)
        var k = Keyboard.current;
        float inputX = 0f, inputZ = 0f;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) inputX -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) inputX += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) inputZ -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) inputZ += 1f;
        }

        bool isMoving = (inputX != 0 || inputZ != 0);

        if (isMoving)
        {
            timer += Time.deltaTime;

            if (timer >= stepInterval)
            {
                PlayFootstepSound();
                timer = 0f;
            }
        }
        else
        {
            // Reset timer and stop audio immediately when player halts movement
            timer = stepInterval;
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }
    }

    /// <summary>
    /// Plays footstep audio clip.
    /// </summary>
    void PlayFootstepSound()
    {
        if (audioSource != null && footstepSFX != null)
        {
            audioSource.PlayOneShot(footstepSFX, volume);
        }
    }
}