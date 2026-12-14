using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// "Salir" (exit) buttons: go back to the very start of the game, where the Play button is.
/// - Web version: reloads the page, so the "▶ Jugar" screen of the page appears again.
/// - Editor / Windows: starts the tour over and opens the first scene (the intro video).
/// </summary>
public static class ExitToStart
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void GuardianesReloadPage(); // Assets/Plugins/WebGL/ReloadPage.jslib
#endif

    public static void Go(string startScene = "VideoIntro")
    {
        MapTour.Reset();
        Time.timeScale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
        GuardianesReloadPage();
#else
        SceneManager.LoadScene(startScene);
#endif
    }
}
