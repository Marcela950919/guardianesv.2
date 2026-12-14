using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The Meshy models store their texture inside under another name, and Unity imports them white.
/// This gives each model in "Assets/Modelos Ano Viejo" a material with its texture (and its normal map if it has one).
/// It runs by itself when the project opens; it is also in the "Año Viejo > Fix model colors" menu.
/// </summary>
[InitializeOnLoad]
public static class OldYearModelColors
{
    const string Folder = "Assets/Modelos Ano Viejo";

    static OldYearModelColors()
    {
        EditorApplication.delayCall += () => Fix(false);
    }

    [MenuItem("Año Viejo/Fix model colors")]
    static void Menu() => Fix(true);

    static void Fix(bool notify)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (!AssetDatabase.IsValidFolder(Folder)) return;

        int fixedCount = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
            if (FixModel(AssetDatabase.GUIDToAssetPath(guid))) fixedCount++;

        if (fixedCount > 0) Debug.Log($"[Año Viejo] Colors applied to {fixedCount} models.");
        if (notify)
            EditorUtility.DisplayDialog("Año Viejo",
                fixedCount > 0 ? $"Listo: {fixedCount} modelos ya tienen sus colores." : "Todos los modelos ya tenían sus colores.", "OK");
    }

    static bool FixModel(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return false;

        string folder = Path.GetDirectoryName(path).Replace('\\', '/');
        string fileName = Path.GetFileNameWithoutExtension(path);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{fileName}.png");
        if (texture == null) return false;
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{fileName}_normal.png");

        // it already has its materials: only checks they keep the texture
        var map = importer.GetExternalObjectMap();
        var existing = map.Where(p => p.Key.type == typeof(Material)).Select(p => p.Value as Material).Where(m => m != null).ToList();
        if (existing.Count > 0)
        {
            foreach (var m in existing)
                if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null) { Configure(m, texture, normal); EditorUtility.SetDirty(m); }
            return false;
        }

        var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray();
        if (embedded.Length == 0) return false;

        string materialsFolder = folder + "/Materiales";
        if (!AssetDatabase.IsValidFolder(materialsFolder)) AssetDatabase.CreateFolder(folder, "Materiales");

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var inner in embedded)
        {
            string materialPath = $"{materialsFolder}/{Clean(Path.GetFileName(folder) + "_" + inner.name)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (mat == null)
            {
                mat = new Material(lit != null ? lit : inner.shader);
                AssetDatabase.CreateAsset(mat, materialPath);
            }
            Configure(mat, texture, normal);
            EditorUtility.SetDirty(mat);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), inner.name), mat);
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        return true;
    }

    static void Configure(Material m, Texture2D texture, Texture2D normal)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        if (normal != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
    }

    static string Clean(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(':', '_').Replace('.', '_');
    }
}
