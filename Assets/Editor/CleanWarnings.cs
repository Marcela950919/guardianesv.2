using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Año Viejo > Clean yellow warnings". Goes through the scenes in Assets/Scenes and:
/// - removes components whose script no longer exists ("The referenced script on this Behaviour is missing"),
///   also inside the prefabs they come from;
/// - fixes BoxColliders with negative scale ("BoxCollider does not support negative scale"):
///   puts the box on a child with positive scale, with the same shape, and turns the original off;
/// - updates the .meta files of old package textures ("contains a TextureImporter object at
///   version 2, below the supported minimum (10)").
/// It saves the scenes and goes back to the scene that was open.
/// </summary>
public static class CleanWarnings
{
    [MenuItem("Año Viejo/Clean yellow warnings")]
    static void Clean()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string startScene = SceneManager.GetActiveScene().path;

        var report = new List<string>();
        var prefabs = new HashSet<string>();
        int scripts = 0, boxes = 0;

        // 0) textures with .meta files from old Unity versions: saved again in the current format
        var textures = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!textures.Contains(path)) textures.Add(path);
        }
        if (textures.Count > 0)
        {
            EditorUtility.DisplayProgressBar("Año Viejo", "Actualizando texturas viejas...", 0.1f);
            AssetDatabase.ForceReserializeAssets(textures, ForceReserializeAssetsOptions.ReserializeMetadata);
            EditorUtility.ClearProgressBar();
            report.Add($"{textures.Count} texturas actualizadas al formato de Unity 6");
        }

        string[] scenes = Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.AllDirectories);

        // 1) which prefabs carry missing scripts
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path.Replace('\\', '/'), OpenSceneMode.Single);
            foreach (var go in AllObjects(scene))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) == 0) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(go))
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                    if (source != null && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(source) > 0)
                        prefabs.Add(AssetDatabase.GetAssetPath(source));
                }
            }
        }

        // 2) clean those prefabs
        foreach (var path in prefabs)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab")) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
                    n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            if (n > 0) { scripts += n; report.Add($"Prefab {Path.GetFileNameWithoutExtension(path)}: {n} scripts que faltaban"); }
        }

        // 3) clean each scene
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path.Replace('\\', '/'), OpenSceneMode.Single);
            int s = 0, c = 0;
            foreach (var go in AllObjects(scene))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                {
                    try { s += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go); }
                    catch (System.Exception) { /* it comes from a prefab that could not be cleaned */ }
                }
                foreach (var box in go.GetComponents<BoxCollider>())
                    if (FixBox(box)) c++;
            }
            if (s + c > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                report.Add($"{scene.name}: {s} scripts que faltaban, {c} cajas con escala negativa");
            }
            scripts += s; boxes += c;
        }

        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        if (report.Count == 0) report.Add("No encontré nada que arreglar.");
        else report.Add("\nLas escenas quedaron guardadas.");
        Debug.Log("[Año Viejo] Warning cleanup:\n" + string.Join("\n", report));
        EditorUtility.DisplayDialog("Año Viejo: advertencias", string.Join("\n", report), "Listo");
    }

    /// <summary>Puts the box on a child with positive scale (same shape) and turns the original off.</summary>
    static bool FixBox(BoxCollider box)
    {
        if (!box.enabled) return false;
        var scale = box.transform.lossyScale;
        bool negativeScale = scale.x < 0 || scale.y < 0 || scale.z < 0;
        bool negativeSize = box.size.x < 0 || box.size.y < 0 || box.size.z < 0;
        if (!negativeScale && !negativeSize) return false;

        if (!negativeScale)
        {
            Undo.RecordObject(box, "Fix box");
            box.size = Abs(box.size);
            return true;
        }

        var sign = new Vector3(Mathf.Sign(scale.x), Mathf.Sign(scale.y), Mathf.Sign(scale.z));
        var child = new GameObject("Colision (escala positiva)");
        Undo.RegisterCreatedObjectUndo(child, "Fix box");
        child.layer = box.gameObject.layer;
        child.tag = box.gameObject.tag;
        child.transform.SetParent(box.transform, false);
        child.transform.localScale = sign; // flips the negative axes back
        var newBox = child.AddComponent<BoxCollider>();
        newBox.center = Vector3.Scale(box.center, sign);
        newBox.size = Abs(box.size);
        newBox.isTrigger = box.isTrigger;
        newBox.sharedMaterial = box.sharedMaterial;

        Undo.RecordObject(box, "Fix box");
        box.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        return true;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    static List<GameObject> AllObjects(Scene scene)
    {
        var list = new List<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                list.Add(t.gameObject);
        return list;
    }
}
