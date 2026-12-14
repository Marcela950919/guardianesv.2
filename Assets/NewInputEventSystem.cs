using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Replaces the old EventSystem (StandaloneInputModule, from Unity's old input) with the new one
/// (InputSystemUIInputModule) in every scene when pressing Play, so buttons work
/// with the new input only. It does not change the saved scene.
/// </summary>
public static class NewInputEventSystem
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var old in Object.FindObjectsByType<StandaloneInputModule>(FindObjectsInactive.Include))
        {
            var go = old.gameObject;
            Object.DestroyImmediate(old);
            if (go.GetComponent<InputSystemUIInputModule>() == null) go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
