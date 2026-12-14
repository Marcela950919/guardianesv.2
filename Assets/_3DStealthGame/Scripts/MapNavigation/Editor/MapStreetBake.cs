using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>Builds the street NavMesh of the map only from the allowed street strips (so the character never walks through buildings).</summary>
public static class MapStreetBake
{
    public static void Bake(Unity.AI.Navigation.NavMeshSurface surface, Transform corridors, Transform blockers, Transform streets)
    {
        var sources = new List<NavMeshBuildSource>();
        Collider[] streetColliders = streets.GetComponentsInChildren<Collider>(true);
        foreach (var corridor in corridors.GetComponentsInChildren<StreetCorridor>())
        {
            Vector3 delta = corridor.EndPoint - corridor.StartPoint;
            delta.y = 0f;
            float length = delta.magnitude;
            if (length < 1f) continue;
            Vector3 direction = delta / length;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            int steps = Mathf.CeilToInt(length / 300f);
            for (int i = 0; i < steps; i++)
            {
                Vector3 a = Vector3.Lerp(corridor.StartPoint, corridor.EndPoint, (float)i / steps);
                Vector3 b = Vector3.Lerp(corridor.StartPoint, corridor.EndPoint, (float)(i + 1) / steps);
                Vector3 middle = (a + b) * 0.5f;
                float height;
                if (!StreetHeight(middle, streetColliders, out height)) continue;
                float edgeHeight;
                if (!StreetHeight(middle + side * (corridor.Width * 0.5f), streetColliders, out edgeHeight)) continue;
                if (!StreetHeight(middle - side * (corridor.Width * 0.5f), streetColliders, out edgeHeight)) continue;
                middle.y = height - 10f;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(middle, Quaternion.LookRotation(direction), Vector3.one),
                    size = new Vector3(corridor.Width, 20f, length / steps + 4f),
                    area = 0
                });
            }
        }
        foreach (var collider in blockers.GetComponentsInChildren<Collider>())
        {
            var meshCollider = collider as MeshCollider;
            var box = collider as BoxCollider;
            if (meshCollider != null && meshCollider.sharedMesh != null)
            {
                Bounds worldBounds = meshCollider.bounds;
                Vector3 size = worldBounds.size;
                if (size.x * size.y * size.z > 1e9f)
                    AddMeshChunks(meshCollider, sources);
                else
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = meshCollider.sharedMesh,
                        transform = meshCollider.transform.localToWorldMatrix, area = 1 });
            }
            else if (box != null)
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
                    transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center), size = box.size, area = 1 });
        }
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(surface.agentTypeID);
        settings.agentRadius += 40f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 50f;
        settings.overrideTileSize = true;
        settings.tileSize = 128;
        settings.minRegionArea = 0f;
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(new Vector3(-13000, 2000, 10000), new Vector3(65000, 12000, 55000)), Vector3.zero, Quaternion.identity);
        foreach (var source in sources)
            if (source.sourceObject != null && source.sourceObject.name == "Temporary nav blocker chunk") Object.DestroyImmediate(source.sourceObject);
        if (data == null) throw new System.InvalidOperationException("The street NavMesh could not be built.");
        data.name = "StreetNavMesh";
        const string path = "Assets/_3DStealthGame/Navigation/Mapa/StreetNavMesh.asset";
        var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        surface.RemoveData();
        if (saved == null) { AssetDatabase.CreateAsset(data, path); saved = data; }
        else { EditorUtility.CopySerialized(data, saved); Object.DestroyImmediate(data); }
        surface.navMeshData = saved;
        surface.AddData();
        EditorUtility.SetDirty(saved);
        EditorUtility.SetDirty(surface);
        AssetDatabase.SaveAssets();
        Debug.Log("Street NavMesh: " + sources.Count + " sources; only the allowed central strips.");
    }

    private static void AddMeshChunks(MeshCollider collider, List<NavMeshBuildSource> sources)
    {
        var groups = new Dictionary<Vector3Int, List<Vector3>>();
        Vector3[] vertices = collider.sharedMesh.vertices;
        int[] indices = collider.sharedMesh.triangles;
        Matrix4x4 matrix = collider.transform.localToWorldMatrix;
        for (int i = 0; i < indices.Length; i += 3)
            SplitTriangle(matrix.MultiplyPoint3x4(vertices[indices[i]]), matrix.MultiplyPoint3x4(vertices[indices[i + 1]]), matrix.MultiplyPoint3x4(vertices[indices[i + 2]]), groups);
        foreach (var pair in groups)
        {
            var mesh = new Mesh { name = "Temporary nav blocker chunk", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            Vector3 origin = (Vector3)pair.Key * 400f;
            var local = pair.Value;
            int[] triangles = new int[local.Count];
            for (int i = 0; i < local.Count; i++) { local[i] -= origin; triangles[i] = i; }
            mesh.SetVertices(local);
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh,
                transform = Matrix4x4.Translate(origin), area = 1 });
        }
    }

    private static void SplitTriangle(Vector3 a, Vector3 b, Vector3 c, Dictionary<Vector3Int, List<Vector3>> groups)
    {
        float ab = (a - b).sqrMagnitude, bc = (b - c).sqrMagnitude, ca = (c - a).sqrMagnitude;
        if (Mathf.Max(ab, Mathf.Max(bc, ca)) > 250000f)
        {
            if (ab >= bc && ab >= ca) { Vector3 mid = (a + b) * 0.5f; SplitTriangle(a, mid, c, groups); SplitTriangle(mid, b, c, groups); }
            else if (bc >= ca) { Vector3 mid = (b + c) * 0.5f; SplitTriangle(a, b, mid, groups); SplitTriangle(a, mid, c, groups); }
            else { Vector3 mid = (c + a) * 0.5f; SplitTriangle(a, b, mid, groups); SplitTriangle(mid, b, c, groups); }
            return;
        }
        Vector3 middle = (a + b + c) / 3f;
        var key = new Vector3Int(Mathf.FloorToInt(middle.x / 400f), Mathf.FloorToInt(middle.y / 400f), Mathf.FloorToInt(middle.z / 400f));
        List<Vector3> group;
        if (!groups.TryGetValue(key, out group)) { group = new List<Vector3>(); groups.Add(key, group); }
        group.Add(a); group.Add(b); group.Add(c);
    }

    private static bool StreetHeight(Vector3 point, Collider[] colliders, out float height)
    {
        height = float.NegativeInfinity;
        foreach (var collider in colliders)
        {
            if (collider == null || !collider.enabled || collider.isTrigger) continue;
            Bounds bounds = collider.bounds;
            Ray ray = new Ray(new Vector3(point.x, bounds.max.y + 100f, point.z), Vector3.down);
            RaycastHit hit;
            if (collider.Raycast(ray, out hit, bounds.size.y + 200f))
                height = Mathf.Max(height, hit.point.y);
        }
        return !float.IsNegativeInfinity(height);
    }

    [MenuItem("Guardianes/Map/Rebake street strips")]
    private static void RebakeSelectedMap()
    {
        Transform navigation = null, streets = null;
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "MapNavigation") navigation = root.transform;
            if (root.name == "Calles") streets = root.transform;
        }
        if (navigation == null || streets == null) { Debug.LogError("Open the mapa scene (it needs MapNavigation and Calles)."); return; }
        var surface = navigation.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>();
        Bake(surface, navigation.Find("StreetCorridors"), navigation.Find("Blockers"), streets);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }
}
