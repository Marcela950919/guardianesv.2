using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Queen (crown) game: in this scene the character was very small next to the level, so its short
/// steps looked fast and strange. When the scene loads, the character is made bigger (like in the
/// Año Viejo game), the camera moves back to match, and it walks a little slower. The saved scene is not changed.
/// </summary>
public class QueenLevelPlayerSize : MonoBehaviour
{
    // ---- to adjust ----
    const string SceneName = "Guardianes_reina";
    const float SizeFactor = 1.4f;      // 1 = as it was; bigger = bigger character
    const float MaxWalkSpeed = 2.4f;    // meters per second (it was 3, too fast for this level)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;
        new GameObject("Tamaño del personaje (reina)").AddComponent<QueenLevelPlayerSize>();
    }

    System.Collections.IEnumerator Start()
    {
        yield return null; // the chosen character (Aj or Michelle) is already active
        foreach (var m in FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include))
            m.walkSpeed = Mathf.Min(m.walkSpeed, MaxWalkSpeed);
        // the follow camera moves back by the same amount, so the bigger character does not fill the screen
        foreach (var follow in FindObjectsByType<CinemachineFollow>(FindObjectsInactive.Include))
            follow.FollowOffset *= SizeFactor;
        yield return PlayerScaler.Enlarge(SizeFactor);
        Destroy(gameObject);
    }
}
