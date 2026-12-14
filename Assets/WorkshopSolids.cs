using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The workshop furniture (tables, chairs, boxes, stumps) comes from packages without colliders and the player
/// walked through it. When a scene with a "Taller" (workshop) object loads, every visible piece of that furniture
/// gets a box collider of its own size (one per piece, so there are no invisible walls).
/// Only the furniture of the work areas gets it (not the building) and not small things
/// like tools. The Año Viejo chair gets it too. It does not change the saved scene.
/// </summary>
public static class WorkshopSolids
{
    const float MinSize = 0.35f; // pieces smaller than this (knives, tools) are not in the way

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Taller")
            {
                foreach (Transform zone in root.transform)
                {
                    // the building and other loose workshop objects are left as they are
                    if (zone.GetComponent<Renderer>() != null || IsPrefabRoot(zone)) continue;
                    foreach (Transform furniture in zone) MakeSolid(furniture.gameObject);
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Silla (modelo 3D)") MakeSolid(t.gameObject);
        }
    }

    // an object that comes whole from a prefab (like the workshop building) has its own setup
    static bool IsPrefabRoot(Transform t) => t.childCount > 0 && t.name.Contains("Edificio");

    static void MakeSolid(GameObject furniture)
    {
        // game objects that must be walked through (pieces, spilled sawdust, obstacles)
        if (furniture.GetComponentInChildren<CollectiblePiece>(true) != null) return;
        if (furniture.GetComponentInChildren<TripObstacle>(true) != null) return;
        if (furniture.GetComponentInChildren<MovingObstacle>(true) != null) return;

        // it already has a solid collider: if it is on an empty object (a group), it is fitted to what is visible,
        // because if the group was moved or enlarged the collider becomes an invisible wall
        bool hasSolid = false;
        foreach (var c in furniture.GetComponentsInChildren<Collider>(true))
        {
            if (c.isTrigger) continue;
            hasSolid = true;
            if (c.GetComponent<Renderer>() == null) FitToVisible(c);
        }
        if (hasSolid) return;

        foreach (var mf in furniture.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
            var size = r.bounds.size;
            if (Mathf.Max(size.x, size.y, size.z) < MinSize) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            mf.gameObject.AddComponent<BoxCollider>(); // it fits its mesh size automatically
        }
    }

    /// <summary>
    /// A group collider (for example several sacks) is replaced by a box on each visible piece:
    /// if the pieces are apart, one big collider left invisible walls between them.
    /// </summary>
    static void FitToVisible(Collider c)
    {
        foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || mf.transform == c.transform) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            var size = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
            if (Mathf.Max(size.x, size.y, size.z) < MinSize) continue;
            mf.gameObject.AddComponent<BoxCollider>(); // it fits its mesh (also if the piece is hidden)
        }
        c.enabled = false; // the big group collider is no longer in the way
    }
}
