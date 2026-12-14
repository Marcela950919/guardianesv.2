using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Año Viejo > Separate touching furniture": in the open scene, the "Taller" (workshop) furniture
/// pieces that go through each other are moved a little until they no longer touch (seen from above).
/// Whatever sits on top of something else (a box on a table) is not moved.
/// It does not save the scene: check the result, save with Ctrl+S or undo with Ctrl+Z.
/// </summary>
public static class SeparateFurniture
{
    const float Margin = 0.2f; // space left between two pieces of furniture, in meters

    [MenuItem("Año Viejo/Separate touching furniture")]
    static void Separate()
    {
        var scene = SceneManager.GetActiveScene();
        Transform workshop = null;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == "Taller") workshop = root.transform;
        if (workshop == null)
        {
            EditorUtility.DisplayDialog("Año Viejo", "Abre la escena Juegoviejo: no encontré el objeto \"Taller\".", "OK");
            return;
        }

        var furniture = new List<Transform>();
        foreach (Transform zone in workshop)
        {
            if (zone.GetComponent<Renderer>() != null || zone.name.Contains("Edificio")) continue;
            foreach (Transform f in zone) if (Measure(f, out _)) furniture.Add(f);
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Separate workshop furniture");
        var moved = new HashSet<Transform>();

        for (int pass = 0; pass < 40; pass++)
        {
            bool anything = false;
            for (int i = 0; i < furniture.Count; i++)
            for (int j = i + 1; j < furniture.Count; j++)
            {
                if (!Measure(furniture[i], out var a) || !Measure(furniture[j], out var b)) continue;
                // one on top of the other: leave it
                if (a.min.y >= b.max.y - 0.1f || b.min.y >= a.max.y - 0.1f) continue;
                float dx = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) + Margin;
                float dz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) + Margin;
                if (dx <= 0f || dz <= 0f) continue;

                // they move along the side where they overlap least, half each
                Vector3 push = dx < dz
                    ? new Vector3(a.center.x < b.center.x ? -dx : dx, 0f, 0f)
                    : new Vector3(0f, 0f, a.center.z < b.center.z ? -dz : dz);
                Move(furniture[i], push * 0.5f, moved);
                Move(furniture[j], -push * 0.5f, moved);
                anything = true;
            }
            if (!anything) break;
        }

        if (moved.Count > 0) EditorSceneManager.MarkSceneDirty(scene);
        string list = moved.Count == 0 ? "" : "\n\n" + string.Join(", ", Names(moved));
        EditorUtility.DisplayDialog("Año Viejo",
            moved.Count == 0 ? "Ningún mueble se tocaba con otro." :
            $"Corrí {moved.Count} muebles para que no se toquen.{list}\n\nRevisa cómo quedaron y guarda con Ctrl+S. Ctrl+Z lo deshace.", "OK");
    }

    static void Move(Transform t, Vector3 delta, HashSet<Transform> moved)
    {
        Undo.RecordObject(t, "Separate workshop furniture");
        t.position += delta;
        moved.Add(t);
    }

    static bool Measure(Transform t, out Bounds b)
    {
        b = default;
        bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (any) b.Expand(new Vector3(-0.05f, 0f, -0.05f) * 2f); // mesh edges usually have a little extra
        return any;
    }

    static IEnumerable<string> Names(HashSet<Transform> ts)
    {
        foreach (var t in ts) yield return t.name;
    }
}
