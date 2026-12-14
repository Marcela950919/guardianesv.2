using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Menu "Guardianes → Prepare web version": gets the project ready to export to WebGL.
/// - Copies every video to Assets/StreamingAssets/Videos (on the web they are read as files).
/// - Writes in Resources/VideosWeb.json which video each object of each scene uses.
/// - Sets the compression so it works on itch.io and GitHub Pages.
/// It does not change the scenes.
/// Menu "Guardianes → Export web version": prepares, builds and copies the result to the guardianes-web repository.
/// </summary>
public static class WebBuildPreparation
{
    const string VideosFolder = "Assets/StreamingAssets/Videos";

    [MenuItem("Guardianes/Prepare web version")]
    static void PrepareMenu() => Prepare(true);

    static bool Prepare(bool notify)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        Directory.CreateDirectory(VideosFolder);

        var list = new WebVideo.EntryList();
        var usedNames = new HashSet<string>();
        var byPath = new Dictionary<string, string>(); // original file -> name in StreamingAssets
        int copied = 0;

        string Copy(string assetPath, string wantedName)
        {
            if (byPath.TryGetValue(assetPath, out var existing)) return existing;
            string name = wantedName; int n = 2;
            while (usedNames.Contains(name.ToLowerInvariant()))
                name = Path.GetFileNameWithoutExtension(wantedName) + "_" + (n++) + Path.GetExtension(wantedName);
            usedNames.Add(name.ToLowerInvariant());
            File.Copy(assetPath, Path.Combine(VideosFolder, name), true);
            byPath[assetPath] = name;
            copied++;
            return name;
        }

        // 1) videos in Resources/Videos (the map points and the Concha): same name
        foreach (var guid in AssetDatabase.FindAssets("t:VideoClip", new[] { "Assets/Resources/Videos" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            Copy(path, Path.GetFileName(path));
        }

        // 2) videos placed in the scenes (intro, character selection, crown...)
        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
        foreach (var scenePath in scenes)
        {
            var scene = SceneManager.GetSceneByPath(scenePath);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var vp in root.GetComponentsInChildren<VideoPlayer>(true))
                {
                    if (vp.clip == null) continue;
                    var clipPath = AssetDatabase.GetAssetPath(vp.clip);
                    if (string.IsNullOrEmpty(clipPath)) continue;
                    var file = Copy(clipPath, Path.GetFileName(clipPath));
                    list.videos.Add(new WebVideo.Entry { scene = scene.name, path = PathOf(vp.transform), file = file });
                }
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }

        Directory.CreateDirectory("Assets/Resources");
        File.WriteAllText("Assets/Resources/VideosWeb.json", JsonUtility.ToJson(list, true));

        // compression that works on any page (itch.io, GitHub Pages)
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;

        AssetDatabase.Refresh();
        if (notify) EditorUtility.DisplayDialog("Versión web",
            $"Listo: {copied} videos copiados a StreamingAssets/Videos y {list.videos.Count} videos de escenas anotados.\n\n" +
            "Ahora usa Guardianes → Export web version (o File → Build Profiles → Web → Build).", "Entendido");
        return true;
    }

    static string PathOf(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    public const string OutputFolder = "C:/Users/Marcela/Documents/Guardianes_Web";

    [MenuItem("Guardianes/Export web version")]
    static void Export()
    {
        if (!Prepare(false)) return;
        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var r = report.summary;
        Debug.Log($"[Web version] Result: {r.result}  errors: {r.totalErrors}  size: {r.totalSize / 1e6:F0} MB  folder: {OutputFolder}");
        if (r.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Versión web",
                $"La exportación no terminó ({r.result}). Hubo {r.totalErrors} errores; mira la consola.", "Entendido");
            return;
        }
        string error = CopyToGitHub();
        EditorUtility.DisplayDialog("Versión web", error == null
            ? "¡Listo! La versión web quedó actualizada en la carpeta del repositorio guardianes-web.\n\n" +
              "Para publicarla:\n1. Abre GitHub Desktop (repositorio guardianes-web).\n" +
              "2. Escribe un resumen, por ejemplo \"Actualizo el juego\", y pulsa \"Commit to gh-pages\".\n" +
              "3. Pulsa \"Push origin\".\n\nEn 1 o 2 minutos se ve en:\n" + PublicPage
            : $"El juego se exportó en {OutputFolder}, pero no se pudo copiar al repositorio:\n{error}", "Entendido");
    }

    // ---------- copy ready for GitHub Pages ----------
    public const string GitHubFolder = "C:/Users/Marcela/Documents/GitHub/guardianes-web";
    public const string PublicPage = "https://marcela950919.github.io/guardianes-web/";
    const string Template = "Assets/Editor/GuardianesWebPage.html";
    const int PartSize = 20000000; // GitHub does not accept files bigger than 100 MB

    /// <summary>
    /// Copies the export to the guardianes-web repository folder: splits the big data file
    /// into 20 MB parts and adds the page with the "Jugar" button that joins them again.
    /// Returns null if everything went well, or the error message.
    /// </summary>
    static string CopyToGitHub()
    {
        try
        {
            if (!Directory.Exists(GitHubFolder)) return "No existe la carpeta " + GitHubFolder;
            if (!File.Exists(Template)) return "Falta la plantilla " + Template;
            string buildSource = Path.Combine(OutputFolder, "Build");
            string buildName = Path.GetFileName(OutputFolder); // Guardianes_Web

            // removes the old files (without touching .git or .nojekyll)
            foreach (var sub in new[] { "Build", "StreamingAssets", "TemplateData" })
            {
                var d = Path.Combine(GitHubFolder, sub);
                if (Directory.Exists(d)) Directory.Delete(d, true);
            }
            Directory.CreateDirectory(Path.Combine(GitHubFolder, "Build"));

            // small Build files as they are; the data file, in parts
            int parts = 0;
            foreach (var file in Directory.GetFiles(buildSource))
            {
                string n = Path.GetFileName(file);
                if (n.StartsWith(buildName + ".data"))
                {
                    using var input = File.OpenRead(file);
                    var buffer = new byte[PartSize];
                    int read;
                    while ((read = ReadFully(input, buffer)) > 0)
                    {
                        using (var output = File.Create(Path.Combine(GitHubFolder, "Build", $"{buildName}.data.part{parts:00}")))
                            output.Write(buffer, 0, read);
                        parts++;
                    }
                }
                else File.Copy(file, Path.Combine(GitHubFolder, "Build", n), true);
            }
            if (parts == 0) return "No se encontró el archivo de datos en " + buildSource;

            CopyFolder(Path.Combine(OutputFolder, "StreamingAssets"), Path.Combine(GitHubFolder, "StreamingAssets"));
            CopyFolder(Path.Combine(OutputFolder, "TemplateData"), Path.Combine(GitHubFolder, "TemplateData"));
            File.WriteAllText(Path.Combine(GitHubFolder, "index.html"),
                File.ReadAllText(Template).Replace("{PARTES}", parts.ToString()));
            var nojekyll = Path.Combine(GitHubFolder, ".nojekyll");
            if (!File.Exists(nojekyll)) File.WriteAllText(nojekyll, "");
            Debug.Log($"[Web version] Copied to {GitHubFolder} ({parts} data parts)");
            return null;
        }
        catch (System.Exception e) { Debug.LogException(e); return e.Message; }
    }

    static int ReadFully(Stream s, byte[] buffer)
    {
        int total = 0, n;
        while (total < buffer.Length && (n = s.Read(buffer, total, buffer.Length - total)) > 0) total += n;
        return total;
    }

    static void CopyFolder(string source, string target)
    {
        if (!Directory.Exists(source)) return;
        Directory.CreateDirectory(target);
        foreach (var f in Directory.GetFiles(source)) File.Copy(f, Path.Combine(target, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(source)) CopyFolder(d, Path.Combine(target, Path.GetFileName(d)));
    }
}
