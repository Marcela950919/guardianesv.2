using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menú "Guardianes → Revisar tamaño y archivos sin usar".
/// Escribe el archivo ReporteProyecto.txt (en la carpeta del proyecto, junto a Assets) con:
/// - lo que entra en el juego exportado y cuánto pesa,
/// - las carpetas y archivos que ninguna escena usa (se podrían borrar),
/// - los scripts que usan los controles viejos de Unity (Input Manager).
/// No borra ni cambia nada.
/// </summary>
public static class ReporteProyecto
{
    [MenuItem("Guardianes/Revisar tamaño y archivos sin usar")]
    static void Revisar()
    {
        var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        bool escenasDelBuild = escenas.Count > 0;
        if (!escenasDelBuild)
            escenas = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToList();

        var todos = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)).ToList();
        var recursos = todos.Where(p => p.Contains("/Resources/")).ToList();
        var raices = new List<string>(escenas);
        raices.AddRange(recursos);
        foreach (var extra in new[] { "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset", "ProjectSettings/EditorBuildSettings.asset" })
            raices.Add(extra);
        // ajustes de render (URP) y de TextMesh Pro que se usan aunque ninguna escena los nombre
        raices.AddRange(todos.Where(p => p.StartsWith("Assets/Settings/") || p.StartsWith("Assets/TextMesh Pro/Resources/")));

        var usados = new HashSet<string>(AssetDatabase.GetDependencies(raices.ToArray(), true));

        long Tam(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
        bool EsCodigo(string p) => p.EndsWith(".cs") || p.EndsWith(".asmdef") || p.EndsWith(".asmref") || p.Contains("/Editor/") || p.EndsWith(".dll");

        var sb = new StringBuilder();
        sb.AppendLine("REPORTE DEL PROYECTO GUARDIANES  (" + System.DateTime.Now + ")");
        sb.AppendLine();
        sb.AppendLine(escenasDelBuild ? "Escenas del juego (Build Settings):" : "OJO: Build Settings no tiene escenas; se revisaron todas las de Assets/Scenes:");
        foreach (var e in escenas) sb.AppendLine("  " + e);
        sb.AppendLine();

        // ---- lo que entra al juego ----
        var enJuego = usados.Where(p => p.StartsWith("Assets/") && !EsCodigo(p)).ToList();
        long pesoJuego = enJuego.Sum(Tam);
        sb.AppendLine($"Archivos que usa el juego: {enJuego.Count}  ({pesoJuego / 1e6:F1} MB en el proyecto, antes de comprimir)");
        sb.AppendLine("Los 25 más pesados que sí se usan:");
        foreach (var p in enJuego.OrderByDescending(Tam).Take(25)) sb.AppendLine($"  {Tam(p) / 1e6,7:F1} MB  {p}");
        sb.AppendLine();

        // ---- lo que no se usa ----
        var sinUsar = todos.Where(p => !usados.Contains(p) && !EsCodigo(p)).ToList();
        sb.AppendLine($"ARCHIVOS QUE NINGUNA ESCENA USA: {sinUsar.Count}  ({sinUsar.Sum(Tam) / 1e6:F1} MB)");
        sb.AppendLine();
        sb.AppendLine("Por carpeta (USADOS / SIN USAR). Si una carpeta tiene 0 usados, se puede borrar entera:");
        var carpetas = todos.Where(p => !EsCodigo(p)).GroupBy(Carpeta).OrderByDescending(g => g.Sum(Tam));
        foreach (var g in carpetas)
        {
            int u = g.Count(usados.Contains), n = g.Count() - u;
            long pu = g.Where(usados.Contains).Sum(Tam), pn = g.Where(p => !usados.Contains(p)).Sum(Tam);
            sb.AppendLine($"  {g.Key,-55} usados {u,4} ({pu / 1e6,6:F1} MB)   sin usar {n,4} ({pn / 1e6,6:F1} MB){(u == 0 ? "   <-- NO SE USA" : "")}");
        }
        sb.AppendLine();
        sb.AppendLine("Lista completa de archivos sin usar:");
        foreach (var p in sinUsar.OrderBy(p => p)) sb.AppendLine($"  {Tam(p) / 1e6,7:F2} MB  {p}");
        sb.AppendLine();

        // ---- scripts y carpetas de scripts que ninguna escena tiene puestos ----
        sb.AppendLine("Scripts (.cs) fuera de carpetas Editor que ninguna escena tiene puestos (pueden usarse desde código, revisar antes de borrar):");
        foreach (var p in todos.Where(p => p.EndsWith(".cs") && !p.Contains("/Editor/") && !usados.Contains(p)).OrderBy(p => p))
            sb.AppendLine("  " + p);
        sb.AppendLine();

        // ---- controles viejos ----
        sb.AppendLine("Scripts que usan los controles VIEJOS (Input Manager):");
        foreach (var p in todos.Where(p => p.EndsWith(".cs")))
        {
            string texto;
            try { texto = File.ReadAllText(p); } catch { continue; }
            var lineas = texto.Split('\n');
            var marcas = new List<string>();
            for (int i = 0; i < lineas.Length; i++)
            {
                var l = lineas[i];
                if (l.Contains("Input.Get") || l.Contains("Input.mouse") || l.Contains("Input.anyKey") || l.Contains("Input.touch") || l.Contains("StandaloneInputModule"))
                    if (!l.TrimStart().StartsWith("//")) marcas.Add($"línea {i + 1}: {l.Trim()}");
            }
            if (marcas.Count > 0)
            {
                sb.AppendLine($"  {p}  {(usados.Contains(p) ? "(SE USA)" : "(ninguna escena lo usa)")}");
                foreach (var m in marcas.Take(6)) sb.AppendLine("      " + m);
            }
        }
        sb.AppendLine();
        sb.AppendLine("Escenas que tienen el EventSystem viejo (StandaloneInputModule):");
        foreach (var e in escenas)
            if (File.ReadAllText(e).Contains("m_HorizontalAxis: Horizontal")) sb.AppendLine("  " + e);

        File.WriteAllText("ReporteProyecto.txt", sb.ToString(), Encoding.UTF8);
        Debug.Log("[Guardianes] Reporte listo: ReporteProyecto.txt (carpeta del proyecto)");
        EditorUtility.DisplayDialog("Revisión del proyecto", "Listo. El reporte quedó en el archivo ReporteProyecto.txt, en la carpeta del proyecto (junto a Assets). No se borró nada.", "Entendido");
    }

    // primeras dos carpetas: "Assets/ithappy/Cartoon_City_Free"
    static string Carpeta(string p)
    {
        var partes = p.Split('/');
        if (partes.Length <= 2) return "Assets (sueltos)";
        if (partes.Length == 3) return partes[0] + "/" + partes[1];
        return partes[0] + "/" + partes[1] + "/" + partes[2];
    }
}
