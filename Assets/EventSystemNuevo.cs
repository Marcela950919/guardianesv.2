using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Cambia el EventSystem viejo (StandaloneInputModule, de los controles viejos de Unity) por el nuevo
/// (InputSystemUIInputModule) en cada escena al darle Play, para que los botones funcionen
/// solo con los controles nuevos. No cambia la escena guardada.
/// </summary>
public static class EventSystemNuevo
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        foreach (var viejo in Object.FindObjectsByType<StandaloneInputModule>(FindObjectsInactive.Include))
        {
            var go = viejo.gameObject;
            Object.DestroyImmediate(viejo);
            if (go.GetComponent<InputSystemUIInputModule>() == null) go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
