using UnityEngine;
using UnityEditor;

/// <summary>Automatic test of the map route: walks to the stadium and then to the Concha Acústica in Play mode.</summary>
[InitializeOnLoad]
internal static class MapRouteDiagnostic
{
    private static Component _navigator;
    private static Component _stadium, _concha;
    private static Vector3 _start;
    private static double _started;
    private static int _phase;
    private static bool _stadiumReached;

    static MapRouteDiagnostic()
    {
        string state = SessionState.GetString("RouteDiag.State", "Idle");
        if (state == "WaitingForCompile") EditorApplication.delayCall += () => { SessionState.SetString("RouteDiag.State", "EnteringPlayMode"); EditorApplication.playModeStateChanged += Changed; EditorApplication.isPlaying = true; };
        else if (state == "EnteringPlayMode") EditorApplication.playModeStateChanged += Changed;
    }
    private static void Changed(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= Changed;
        SessionState.SetString("RouteDiag.State", "InPlayMode");
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/mapa.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        _started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
    }
    private static void Tick()
    {
        try
        {
            double elapsed = EditorApplication.timeSinceStartup - _started;
            if (elapsed < 1) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (_phase == 2 && scene.name == "Guardianes_reina") { Finish(true, "Stadium reached; Concha reached and opened Guardianes_reina."); return; }
            if (_phase == 0)
            {
                if (scene.path != "Assets/Scenes/mapa.unity") return;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name == "Capsule") { _navigator = root.GetComponent("AjMapNavigator"); _start = root.transform.position; }
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (component != null && component.GetType().Name == "MapDestination")
                        { if (component.name == "EstadioLibertad") _stadium = component; if (component.name == "ConchaAcustica") _concha = component; }
                }
                bool accepted = (bool)_navigator.GetType().GetMethod("SelectDestination").Invoke(_navigator, new object[] { _stadium });
                Debug.Log("[Test] Stadium accepted=" + accepted + " start=" + _start);
                if (!accepted) { Finish(false, "Stadium rejected"); return; }
                _phase = 1; return;
            }
            bool travelling = (bool)_navigator.GetType().GetProperty("IsTravelling").GetValue(_navigator);
            string message = (string)_navigator.GetType().GetProperty("LastMessage").GetValue(_navigator);
            if (!travelling)
            {
                Debug.Log("[Test] Stop phase=" + _phase + " pos=" + _navigator.transform.position + " status=" + message);
                if (message == null || !message.StartsWith("Arrived")) { Finish(false, message); return; }
                if (_phase == 1)
                {
                    _stadiumReached = true;
                    bool accepted = (bool)_navigator.GetType().GetMethod("SelectDestination").Invoke(_navigator, new object[] { _concha });
                    if (!accepted) { Finish(false, "Concha rejected"); return; }
                    _phase = 2;
                }
            }
            if (elapsed > 75) Finish(false, "Timeout phase=" + _phase + " stadium=" + _stadiumReached + " pos=" + _navigator.transform.position + " status=" + message);
        }
        catch (System.Exception e) { Finish(false, e.ToString()); }
    }
    [System.Serializable] private class Result { public bool success; public string details; }
    private static void Finish(bool success, string details)
    {
        EditorApplication.update -= Tick;
        string json = JsonUtility.ToJson(new Result { success = success, details = details });
        SessionState.SetString("RouteDiag.Result", json);
        SessionState.SetString("RouteDiag.State", "Done");
        Debug.Log("ROUTE_DIAG_RESULT " + json);
        EditorApplication.isPlaying = false;
    }
}
