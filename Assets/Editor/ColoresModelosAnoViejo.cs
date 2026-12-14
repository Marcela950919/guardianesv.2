using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Los modelos de Meshy traen la textura guardada por dentro con otro nombre, y Unity los importa en blanco.
/// Esto le pone a cada modelo de "Assets/Modelos Ano Viejo" un material con su textura (y su mapa normal si tiene).
/// Se hace solo al abrir el proyecto; también está en el menú "Año Viejo > Arreglar colores de los modelos".
/// </summary>
[InitializeOnLoad]
public static class ColoresModelosAnoViejo
{
    const string Carpeta = "Assets/Modelos Ano Viejo";

    static ColoresModelosAnoViejo()
    {
        EditorApplication.delayCall += () => Arreglar(false);
    }

    [MenuItem("Año Viejo/Arreglar colores de los modelos")]
    static void Menu() => Arreglar(true);

    static void Arreglar(bool avisar)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (!AssetDatabase.IsValidFolder(Carpeta)) return;

        int arreglados = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Carpeta }))
            if (ArreglarModelo(AssetDatabase.GUIDToAssetPath(guid))) arreglados++;

        if (arreglados > 0) Debug.Log($"[Año Viejo] Colores puestos en {arreglados} modelos.");
        if (avisar)
            EditorUtility.DisplayDialog("Año Viejo",
                arreglados > 0 ? $"Listo: {arreglados} modelos ya tienen sus colores." : "Todos los modelos ya tenían sus colores.", "OK");
    }

    static bool ArreglarModelo(string ruta)
    {
        var importer = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (importer == null) return false;

        string carpeta = Path.GetDirectoryName(ruta).Replace('\\', '/');
        string nombre = Path.GetFileNameWithoutExtension(ruta);
        var textura = AssetDatabase.LoadAssetAtPath<Texture2D>($"{carpeta}/{nombre}.png");
        if (textura == null) return false;
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{carpeta}/{nombre}_normal.png");

        // ya tiene sus materiales: solo revisa que conserven la textura
        var mapa = importer.GetExternalObjectMap();
        var yaPuestos = mapa.Where(p => p.Key.type == typeof(Material)).Select(p => p.Value as Material).Where(m => m != null).ToList();
        if (yaPuestos.Count > 0)
        {
            foreach (var m in yaPuestos)
                if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null) { Configurar(m, textura, normal); EditorUtility.SetDirty(m); }
            return false;
        }

        var internos = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Material>().ToArray();
        if (internos.Length == 0) return false;

        string carpetaMat = carpeta + "/Materiales";
        if (!AssetDatabase.IsValidFolder(carpetaMat)) AssetDatabase.CreateFolder(carpeta, "Materiales");

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var interno in internos)
        {
            string rutaMat = $"{carpetaMat}/{Limpio(Path.GetFileName(carpeta) + "_" + interno.name)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (mat == null)
            {
                mat = new Material(lit != null ? lit : interno.shader);
                AssetDatabase.CreateAsset(mat, rutaMat);
            }
            Configurar(mat, textura, normal);
            EditorUtility.SetDirty(mat);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), interno.name), mat);
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        return true;
    }

    static void Configurar(Material m, Texture2D textura, Texture2D normal)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", textura);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", textura);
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

    static string Limpio(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(':', '_').Replace('.', '_');
    }
}
