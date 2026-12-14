using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// In the web version (WebGL) Unity cannot use imported videos (VideoClip): they must be read
/// as files from the StreamingAssets/Videos folder. The "Guardianes → Prepare web version" menu
/// copies the videos there and saves in Resources/VideosWeb.json which video each object of each scene uses.
/// On Windows and in the editor this does nothing.
/// </summary>
public static class WebVideo
{
    [Serializable] public class Entry { public string scene; public string path; public string file; }
    [Serializable] public class EntryList { public List<Entry> videos = new List<Entry>(); }

    public static bool IsActive => Application.platform == RuntimePlatform.WebGLPlayer;

    public static string Url(string file) => Application.streamingAssetsPath + "/Videos/" + Uri.EscapeDataString(file);

    /// <summary>For videos loaded from Resources ("Videos/1_colorado"): on the web it uses the file instead.</summary>
    public static bool UseResource(VideoPlayer vp, string resource)
    {
        if (!IsActive || vp == null || string.IsNullOrEmpty(resource)) return false;
        vp.source = VideoSource.Url;
        vp.url = Url(System.IO.Path.GetFileName(resource) + ".mp4");
        return true;
    }

    static EntryList s_List;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        if (!IsActive) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (s_List == null)
        {
            var txt = Resources.Load<TextAsset>("VideosWeb");
            s_List = txt != null ? JsonUtility.FromJson<EntryList>(txt.text) : new EntryList();
        }
        foreach (var e in s_List.videos)
        {
            if (e.scene != scene.name) continue;
            var t = Find(scene, e.path);
            var vp = t != null ? t.GetComponent<VideoPlayer>() : null;
            if (vp == null) continue;
            vp.source = VideoSource.Url;
            vp.url = Url(e.file);
        }
    }

    static Transform Find(Scene scene, string path)
    {
        var parts = path.Split('/');
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;
            if (parts.Length == 1) return root.transform;
            var t = root.transform.Find(string.Join("/", parts, 1, parts.Length - 1));
            if (t != null) return t;
        }
        return null;
    }
}
