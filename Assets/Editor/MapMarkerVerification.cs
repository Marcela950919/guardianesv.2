using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>Automatic test of a map marker: clicks the Inem marker in Play mode and checks that the character walks there and the marker keeps its look.</summary>
[InitializeOnLoad]
internal static class MapMarkerVerification
{
    private static GameObject _player;
    private static Component _navigator, _destination;
    private static Transform _visual;
    private static Renderer _renderer;
    private static Vector3 _start, _markerPosition;
    private static Quaternion _rotation;
    private static Color _baseColor;
    private static double _started;
    private static bool _setup, _moving, _walking;
    private static readonly List<string> Logs = new List<string>();
    static MapMarkerVerification()
    {
        var state = SessionState.GetString("MapMarkerTest.State", "Idle");
        if (state == "WaitingForCompile") EditorApplication.delayCall += () => { SessionState.SetString("MapMarkerTest.State", "EnteringPlayMode"); EditorApplication.playModeStateChanged += Changed; EditorApplication.isPlaying = true; };
        else if (state == "EnteringPlayMode") EditorApplication.playModeStateChanged += Changed;
    }
    private static void Changed(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= Changed;
        SessionState.SetString("MapMarkerTest.State", "InPlayMode");
        _started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        Application.logMessageReceived += Capture;
    }
    private static void Capture(string message, string trace, LogType type) { if (Logs.Count < 30 && (message.Contains("[Test]") || type == LogType.Error || type == LogType.Exception)) Logs.Add(message); }
    private static void Tick()
    {
        try
        {
            double elapsed = EditorApplication.timeSinceStartup - _started;
            if (elapsed < 1) return;
            if (!_setup)
            {
                Camera camera = null;
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (root.name == "Capsule") _player = root;
                    if (root.name == "Main Camera") camera = root.GetComponent<Camera>();
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (component != null && component.GetType().Name == "MapDestination" && component.name == "Inem") _destination = component;
                }
                _navigator = _player.GetComponent("AjMapNavigator");
                _visual = _destination.transform.Find("VisualGiratorio");
                _renderer = _visual.GetComponent<Renderer>();
                _start = _player.transform.position; _markerPosition = _destination.transform.position;
                _rotation = _visual.rotation; _baseColor = _renderer.sharedMaterial.GetColor("_BaseColor");
                Vector3 screen = camera.WorldToScreenPoint(_destination.GetComponent<Collider>().bounds.center);
                var mouse = UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.Mouse>();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = new Vector2(screen.x, screen.y), buttons = 1 });
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = new Vector2(screen.x, screen.y), buttons = 0 });
                Debug.Log("[Test] Click on Inem screen=" + screen + " start=" + _start);
                _setup = true; return;
            }
            float moved = Vector3.Distance(_start, _player.transform.position);
            _moving |= moved > 100;
            _walking |= _player.GetComponentInChildren<Animator>().GetBool("IsWalking");
            bool travelling = (bool)_navigator.GetType().GetProperty("IsTravelling").GetValue(_navigator);
            string message = (string)_navigator.GetType().GetProperty("LastMessage").GetValue(_navigator);
            if (_moving && !travelling && !string.IsNullOrEmpty(message))
            {
                bool rotated = Quaternion.Angle(_rotation, _visual.rotation) > 5;
                bool fixedMarker = Vector3.Distance(_markerPosition, _destination.transform.position) < .1f;
                bool originalColor = _renderer.sharedMaterial.GetColor("_BaseColor") == _baseColor;
                float glow = _renderer.sharedMaterial.GetColor("_EmissionColor").maxColorComponent;
                bool arrived = message.StartsWith("Arrived") && !_player.GetComponentInChildren<Animator>().GetBool("IsWalking");
                Debug.Log("[Test] moved=" + moved + " walked=" + _walking + " rotated=" + rotated + " fixedMarker=" + fixedMarker + " originalColor=" + originalColor + " glow=" + glow + " status=" + message);
                Finish(arrived && rotated && fixedMarker && originalColor && glow <= .181f && _walking, message); return;
            }
            if (elapsed > 30) Finish(false, "Timeout moved=" + moved + " status=" + message + " rotated=" + Quaternion.Angle(_rotation, _visual.rotation));
        }
        catch (System.Exception e) { Finish(false, e.ToString()); }
    }
    [System.Serializable] private class Result { public bool success; public string details; public string[] logs; }
    private static void Finish(bool success, string details)
    {
        EditorApplication.update -= Tick; Application.logMessageReceived -= Capture;
        SessionState.SetString("MapMarkerTest.Result", JsonUtility.ToJson(new Result { success = success, details = details, logs = Logs.ToArray() }));
        SessionState.SetString("MapMarkerTest.State", "Done"); EditorApplication.isPlaying = false;
    }
}
