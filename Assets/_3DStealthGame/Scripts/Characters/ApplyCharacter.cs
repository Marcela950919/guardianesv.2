using UnityEngine;
using UnityEngine.Serialization;
using Unity.Cinemachine;

/// <summary>
/// When the scene loads, activates only the character chosen in the selection screen and gives it control.
/// It goes in every playable scene (mapa, Guardianes_reina, Juegoviejo).
/// </summary>
[DefaultExecutionOrder(-1000)]
public class ApplyCharacter : MonoBehaviour
{
    [Tooltip("One object per character, in order: 0 = Aj, 1 = Michelle.")]
    [FormerlySerializedAs("personajes")] [SerializeField] GameObject[] characters;

    [Tooltip("Puts the chosen character at the position and rotation of the first one (useful if each one is a complete player).")]
    [FormerlySerializedAs("usarPosicionDelPrimero")] [SerializeField] bool useFirstPosition;

    [Header("What to update with the chosen character (optional)")]
    [FormerlySerializedAs("camarasQueLoSiguen")] [SerializeField] CinemachineCamera[] followingCameras;
    [FormerlySerializedAs("seguidoresDeCamara")] [SerializeField] CameraFollow[] cameraFollowers;
    [Tooltip("On the map: AJ's navigator uses the chosen character's Animator.")]
    [FormerlySerializedAs("navegadorMapa")] [SerializeField] AjMapNavigator mapNavigator;

    void Awake()
    {
        if (characters == null || characters.Length == 0) return;
        int index = Mathf.Clamp(SelectedCharacter.Index, 0, characters.Length - 1);
        var chosen = characters[index];
        if (chosen == null) return;

        if (useFirstPosition && characters[0] != null && index != 0)
            chosen.transform.SetPositionAndRotation(characters[0].transform.position, characters[0].transform.rotation);

        for (int i = 0; i < characters.Length; i++)
            if (characters[i] != null) characters[i].SetActive(i == index);

        var t = chosen.transform;
        foreach (var cam in followingCameras)
            if (cam != null) { cam.Follow = t; cam.LookAt = t; }
        foreach (var follower in cameraFollowers)
            if (follower != null) follower.target = t;
        if (mapNavigator != null) mapNavigator.SetAnimator(chosen.GetComponentInChildren<Animator>(true));
    }
}
