using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú "Año Viejo > Limpiar advertencias amarillas". Recorre las escenas de Assets/Scenes y:
/// - quita los componentes cuyo script ya no existe ("The referenced script on this Behaviour is missing"),
///   también dentro de los prefabs de donde vienen;
/// - arregla los BoxCollider con escala negativa ("BoxCollider does not support negative scale"):
///   pone la caja en un hijo con escala positiva, con la misma forma, y apaga la original.
/// - actualiza los archivos .meta de las texturas viejas de los paquetes ("contains a TextureImporter object at
///   version 2, below the supported minimum (10)");
/// Guarda las escenas y vuelve a la escena que tenías abierta.
/// </summary>
public static class LimpiarAdvertencias
{
    [MenuItem("Año Viejo/Limpiar advertencias amarillas")]
    static void Limpiar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string escenaInicial = SceneManager.GetActiveScene().path;

        var informe = new List<string>();
        var prefabs = new HashSet<string>();
        int scripts = 0, cajas = 0;

        // 0) texturas con .meta de versiones viejas de Unity: se vuelven a guardar en el formato actual
        var texturas = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (!texturas.Contains(ruta)) texturas.Add(ruta);
        }
        if (texturas.Count > 0)
        {
            EditorUtility.DisplayProgressBar("Año Viejo", "Actualizando texturas viejas...", 0.1f);
            AssetDatabase.ForceReserializeAssets(texturas, ForceReserializeAssetsOptions.ReserializeMetadata);
            EditorUtility.ClearProgressBar();
            informe.Add($"{texturas.Count} texturas actualizadas al formato de Unity 6");
        }

        string[] escenas = Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.AllDirectories);

        // 1) qué prefabs traen scripts que faltan
        foreach (var ruta in escenas)
        {
            var escena = EditorSceneManager.OpenScene(ruta.Replace('\\', '/'), OpenSceneMode.Single);
            foreach (var go in Todos(escena))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) == 0) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(go))
                {
                    var origen = PrefabUtility.GetCorrespondingObjectFromSource(go);
                    if (origen != null && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(origen) > 0)
                        prefabs.Add(AssetDatabase.GetAssetPath(origen));
                }
            }
        }

        // 2) limpiar esos prefabs
        foreach (var ruta in prefabs)
        {
            if (string.IsNullOrEmpty(ruta) || !ruta.EndsWith(".prefab")) continue;
            var raiz = PrefabUtility.LoadPrefabContents(ruta);
            int n = 0;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
                    n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            PrefabUtility.UnloadPrefabContents(raiz);
            if (n > 0) { scripts += n; informe.Add($"Prefab {Path.GetFileNameWithoutExtension(ruta)}: {n} scripts que faltaban"); }
        }

        // 3) limpiar cada escena
        foreach (var ruta in escenas)
        {
            var escena = EditorSceneManager.OpenScene(ruta.Replace('\\', '/'), OpenSceneMode.Single);
            int s = 0, c = 0;
            foreach (var go in Todos(escena))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                {
                    try { s += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go); }
                    catch (System.Exception) { /* viene de un prefab que no se pudo limpiar */ }
                }
                foreach (var caja in go.GetComponents<BoxCollider>())
                    if (ArreglarCaja(caja)) c++;
            }
            if (s + c > 0)
            {
                EditorSceneManager.MarkSceneDirty(escena);
                EditorSceneManager.SaveScene(escena);
                informe.Add($"{escena.name}: {s} scripts que faltaban, {c} cajas con escala negativa");
            }
            scripts += s; cajas += c;
        }

        if (!string.IsNullOrEmpty(escenaInicial)) EditorSceneManager.OpenScene(escenaInicial, OpenSceneMode.Single);

        if (informe.Count == 0) informe.Add("No encontré nada que arreglar.");
        else informe.Add("\nLas escenas quedaron guardadas.");
        Debug.Log("[Año Viejo] Limpieza de advertencias:\n" + string.Join("\n", informe));
        EditorUtility.DisplayDialog("Año Viejo: advertencias", string.Join("\n", informe), "Listo");
    }

    /// <summary>Pone la caja en un hijo con escala positiva (misma forma) y apaga la original.</summary>
    static bool ArreglarCaja(BoxCollider caja)
    {
        if (!caja.enabled) return false;
        var esc = caja.transform.lossyScale;
        bool negativa = esc.x < 0 || esc.y < 0 || esc.z < 0;
        bool tamNegativo = caja.size.x < 0 || caja.size.y < 0 || caja.size.z < 0;
        if (!negativa && !tamNegativo) return false;

        if (!negativa)
        {
            Undo.RecordObject(caja, "Arreglar caja");
            caja.size = Abs(caja.size);
            return true;
        }

        var signo = new Vector3(Mathf.Sign(esc.x), Mathf.Sign(esc.y), Mathf.Sign(esc.z));
        var hijo = new GameObject("Colision (escala positiva)");
        Undo.RegisterCreatedObjectUndo(hijo, "Arreglar caja");
        hijo.layer = caja.gameObject.layer;
        hijo.tag = caja.gameObject.tag;
        hijo.transform.SetParent(caja.transform, false);
        hijo.transform.localScale = signo; // invierte de nuevo los ejes negativos
        var nueva = hijo.AddComponent<BoxCollider>();
        nueva.center = Vector3.Scale(caja.center, signo);
        nueva.size = Abs(caja.size);
        nueva.isTrigger = caja.isTrigger;
        nueva.sharedMaterial = caja.sharedMaterial;

        Undo.RecordObject(caja, "Arreglar caja");
        caja.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(caja);
        return true;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    static List<GameObject> Todos(Scene escena)
    {
        var lista = new List<GameObject>();
        foreach (var raiz in escena.GetRootGameObjects())
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                lista.Add(t.gameObject);
        return lista;
    }
}
