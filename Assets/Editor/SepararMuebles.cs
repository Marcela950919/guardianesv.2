using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú "Año Viejo > Separar muebles que se tocan": en la escena abierta, los muebles del "Taller"
/// que se atraviesan entre sí se corren un poco hasta que no se toquen (vistos desde arriba).
/// Lo que está puesto encima de otra cosa (una caja sobre una mesa) no se mueve.
/// No guarda la escena: revisa cómo quedó, guarda con Ctrl+S o deshaz con Ctrl+Z.
/// </summary>
public static class SepararMuebles
{
    const float Margen = 0.2f; // espacio que queda entre dos muebles, en metros

    [MenuItem("Año Viejo/Separar muebles que se tocan")]
    static void Separar()
    {
        var escena = SceneManager.GetActiveScene();
        Transform taller = null;
        foreach (var raiz in escena.GetRootGameObjects()) if (raiz.name == "Taller") taller = raiz.transform;
        if (taller == null)
        {
            EditorUtility.DisplayDialog("Año Viejo", "Abre la escena Juegoviejo: no encontré el objeto \"Taller\".", "OK");
            return;
        }

        var muebles = new List<Transform>();
        foreach (Transform zona in taller)
        {
            if (zona.GetComponent<Renderer>() != null || zona.name.Contains("Edificio")) continue;
            foreach (Transform m in zona) if (Medir(m, out _)) muebles.Add(m);
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Separar muebles del taller");
        var movidos = new HashSet<Transform>();

        for (int vuelta = 0; vuelta < 40; vuelta++)
        {
            bool algo = false;
            for (int i = 0; i < muebles.Count; i++)
            for (int j = i + 1; j < muebles.Count; j++)
            {
                if (!Medir(muebles[i], out var a) || !Medir(muebles[j], out var b)) continue;
                // uno encima del otro: se deja así
                if (a.min.y >= b.max.y - 0.1f || b.min.y >= a.max.y - 0.1f) continue;
                float dx = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) + Margen;
                float dz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) + Margen;
                if (dx <= 0f || dz <= 0f) continue;

                // se corren por el lado en que menos se cruzan, la mitad cada uno
                Vector3 empuje = dx < dz
                    ? new Vector3(a.center.x < b.center.x ? -dx : dx, 0f, 0f)
                    : new Vector3(0f, 0f, a.center.z < b.center.z ? -dz : dz);
                Mover(muebles[i], empuje * 0.5f, movidos);
                Mover(muebles[j], -empuje * 0.5f, movidos);
                algo = true;
            }
            if (!algo) break;
        }

        if (movidos.Count > 0) EditorSceneManager.MarkSceneDirty(escena);
        string lista = movidos.Count == 0 ? "" : "\n\n" + string.Join(", ", Nombres(movidos));
        EditorUtility.DisplayDialog("Año Viejo",
            movidos.Count == 0 ? "Ningún mueble se tocaba con otro." :
            $"Corrí {movidos.Count} muebles para que no se toquen.{lista}\n\nRevisa cómo quedaron y guarda con Ctrl+S. Ctrl+Z lo deshace.", "OK");
    }

    static void Mover(Transform t, Vector3 delta, HashSet<Transform> movidos)
    {
        Undo.RecordObject(t, "Separar muebles del taller");
        t.position += delta;
        movidos.Add(t);
    }

    static bool Medir(Transform t, out Bounds b)
    {
        b = default;
        bool hay = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        if (hay) b.Expand(new Vector3(-0.05f, 0f, -0.05f) * 2f); // los bordes de las mallas suelen sobrar un poco
        return hay;
    }

    static IEnumerable<string> Nombres(HashSet<Transform> ts)
    {
        foreach (var t in ts) yield return t.name;
    }
}
