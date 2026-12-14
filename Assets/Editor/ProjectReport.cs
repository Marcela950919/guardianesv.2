using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu "Guardianes → Check size and unused files".
/// Writes the file ReporteProyecto.txt (in the project folder, next to Assets) with:
/// - what goes into the exported game and how much it weighs,
/// - the folders and files no scene uses (they could be deleted),
/// - the scripts that use Unity's old input (Input Manager).
/// It does not delete or change anything. The report itself is written in Spanish for the author.
/// </summary>
public static class ProjectReport
{
    [MenuItem("Guardianes/Check size and unused files")]
    static void Check()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        bool buildScenes = scenes.Count > 0;
        if (!buildScenes)
            scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToList();

        var all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)).ToList();
        var resources = all.Where(p => p.Contains("/Resources/")).ToList();
        var roots = new List<string>(scenes);
        roots.AddRange(resources);
        foreach (var extra in new[] { "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset", "ProjectSettings/EditorBuildSettings.asset" })
            roots.Add(extra);
        // render (URP) and TextMesh Pro settings that are used even if no scene names them
        roots.AddRange(all.Where(p => p.StartsWith("Assets/Settings/") || p.StartsWith("Assets/TextMesh Pro/Resources/")));

        var used = new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));

        long Size(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
        bool IsCode(string p) => p.EndsWith(".cs") || p.EndsWith(".asmdef") || p.EndsWith(".asmref") || p.Contains("/Editor/") || p.EndsWith(".dll");

        var sb = new StringBuilder();
        sb.AppendLine("REPORTE DEL PROYECTO GUARDIANES  (" + System.DateTime.Now + ")");
        sb.AppendLine();
        sb.AppendLine(buildScenes ? "Escenas del juego (Build Settings):" : "OJO: Build Settings no tiene escenas; se revisaron todas las de Assets/Scenes:");
        foreach (var e in scenes) sb.AppendLine("  " + e);
        sb.AppendLine();

        // ---- what goes into the game ----
        var inGame = used.Where(p => p.StartsWith("Assets/") && !IsCode(p)).ToList();
        long gameSize = inGame.Sum(Size);
        sb.AppendLine($"Archivos que usa el juego: {inGame.Count}  ({gameSize / 1e6:F1} MB en el proyecto, antes de comprimir)");
        sb.AppendLine("Los 25 más pesados que sí se usan:");
        foreach (var p in inGame.OrderByDescending(Size).Take(25)) sb.AppendLine($"  {Size(p) / 1e6,7:F1} MB  {p}");
        sb.AppendLine();

        // ---- what is not used ----
        var unused = all.Where(p => !used.Contains(p) && !IsCode(p)).ToList();
        sb.AppendLine($"ARCHIVOS QUE NINGUNA ESCENA USA: {unused.Count}  ({unused.Sum(Size) / 1e6:F1} MB)");
        sb.AppendLine();
        sb.AppendLine("Por carpeta (USADOS / SIN USAR). Si una carpeta tiene 0 usados, se puede borrar entera:");
        var folders = all.Where(p => !IsCode(p)).GroupBy(FolderOf).OrderByDescending(g => g.Sum(Size));
        foreach (var g in folders)
        {
            int u = g.Count(used.Contains), n = g.Count() - u;
            long su = g.Where(used.Contains).Sum(Size), sn = g.Where(p => !used.Contains(p)).Sum(Size);
            sb.AppendLine($"  {g.Key,-55} usados {u,4} ({su / 1e6,6:F1} MB)   sin usar {n,4} ({sn / 1e6,6:F1} MB){(u == 0 ? "   <-- NO SE USA" : "")}");
        }
        sb.AppendLine();
        sb.AppendLine("Lista completa de archivos sin usar:");
        foreach (var p in unused.OrderBy(p => p)) sb.AppendLine($"  {Size(p) / 1e6,7:F2} MB  {p}");
        sb.AppendLine();

        // ---- scripts that no scene has attached ----
        sb.AppendLine("Scripts (.cs) fuera de carpetas Editor que ninguna escena tiene puestos (pueden usarse desde código, revisar antes de borrar):");
        foreach (var p in all.Where(p => p.EndsWith(".cs") && !p.Contains("/Editor/") && !used.Contains(p)).OrderBy(p => p))
            sb.AppendLine("  " + p);
        sb.AppendLine();

        // ---- old input ----
        sb.AppendLine("Scripts que usan los controles VIEJOS (Input Manager):");
        foreach (var p in all.Where(p => p.EndsWith(".cs")))
        {
            string text;
            try { text = File.ReadAllText(p); } catch { continue; }
            var lines = text.Split('\n');
            var marks = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                var l = lines[i];
                if (l.Contains("Input.Get") || l.Contains("Input.mouse") || l.Contains("Input.anyKey") || l.Contains("Input.touch") || l.Contains("StandaloneInputModule"))
                    if (!l.TrimStart().StartsWith("//")) marks.Add($"línea {i + 1}: {l.Trim()}");
            }
            if (marks.Count > 0)
            {
                sb.AppendLine($"  {p}  {(used.Contains(p) ? "(SE USA)" : "(ninguna escena lo usa)")}");
                foreach (var m in marks.Take(6)) sb.AppendLine("      " + m);
            }
        }
        sb.AppendLine();
        sb.AppendLine("Escenas que tienen el EventSystem viejo (StandaloneInputModule):");
        foreach (var e in scenes)
            if (File.ReadAllText(e).Contains("m_HorizontalAxis: Horizontal")) sb.AppendLine("  " + e);

        File.WriteAllText("ReporteProyecto.txt", sb.ToString(), Encoding.UTF8);
        Debug.Log("[Guardianes] Report ready: ReporteProyecto.txt (project folder)");
        EditorUtility.DisplayDialog("Revisión del proyecto", "Listo. El reporte quedó en el archivo ReporteProyecto.txt, en la carpeta del proyecto (junto a Assets). No se borró nada.", "Entendido");
    }

    // first two folders: "Assets/ithappy/Cartoon_City_Free"
    static string FolderOf(string p)
    {
        var parts = p.Split('/');
        if (parts.Length <= 2) return "Assets (sueltos)";
        if (parts.Length == 3) return parts[0] + "/" + parts[1];
        return parts[0] + "/" + parts[1] + "/" + parts[2];
    }
}
