using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Portraits as Sprites and normal maps correctly marked, for the files in Assets/Modelos Ano Viejo.</summary>
public class OldYearModelImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Modelos Ano Viejo")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("/Retratos/"))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.maxTextureSize = 1024;
        }
        else if (assetPath.EndsWith("_normal.png"))
        {
            ti.textureType = TextureImporterType.NormalMap;
        }
        else if (assetPath.EndsWith("_metallic.png") || assetPath.EndsWith("_roughness.png"))
        {
            ti.sRGBTexture = false;
        }
    }
}

/// <summary>
/// Menu "Año Viejo > Connect 3D models": replaces the geometric shapes of the Juegoviejo scene
/// with the models in "Assets/Modelos Ano Viejo" (characters, pieces, golden logs, spilled sawdust,
/// styrofoam blocks, chair and complete Año Viejo), sets the new portraits and saves the scene.
/// It can be used several times: each time it replaces the models it placed before. Ctrl+Z undoes it.
/// </summary>
public static class ConnectOldYearModels
{
    const string Folder = "Assets/Modelos Ano Viejo";
    const string ScenePath = "Assets/Scenes/Juegoviejo.unity";
    const string ModelName = "Modelo 3D";

    // Sizes in meters
    const float CharacterHeight = 1.8f;
    const float PieceSize = 0.8f;
    const float ChairHeight = 0.95f;
    const float OldYearHeight = 1.45f;
    const float SackSize = 0.75f;
    const float MaxSawdustHeight = 0.3f;

    static readonly List<string> s_Report = new List<string>();

    // ---------- Menu ----------

    [MenuItem("Año Viejo/Connect 3D models")]
    static void Connect()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            EditorUtility.DisplayDialog("Año Viejo", "No encontré la carpeta " + Folder + ".", "OK");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath);
        }

        s_Report.Clear();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Connect Año Viejo models");
        int group = Undo.GetCurrentGroup();

        var gm = FindFirst<GameManager>(scene);
        var point = FindFirst<DeliveryPoint>(scene);
        var artisanQuest = FindFirst<ArtisanQuest>(scene);
        var dancer = FindFirst<DancerMiniGame>(scene);
        var player = gm != null && gm.player != null ? gm.player : null;
        Vector3 squareCenter = point != null ? point.transform.position : Vector3.zero;

        // --- Characters ---
        NPCInteraction artisanNpc = null, travelerNpc = null;
        foreach (var npc in FindAll<NPCInteraction>(scene))
        {
            if (npc.startsArtisanQuest) artisanNpc = npc;
            else travelerNpc = npc;
        }
        if (artisanNpc != null)
        {
            Character(artisanNpc.transform, "Artesano", squareCenter);
            Portrait(artisanNpc, "npcPortrait", "artesano");
        }
        if (travelerNpc != null)
        {
            Character(travelerNpc.transform, "AnoViejoViajero", squareCenter);
            Portrait(travelerNpc, "npcPortrait", "viejo viajero");
            SetText(travelerNpc, "npcMessage",
                "¡Hola! Soy el Año Viejo Viajero y ya me voy de viaje con mi maleta. Antes te regalo esta careta con sombrero: " +
                "tu Año Viejo necesita una cara. Pasa por encima para recogerla y llévala al Año Viejo.");
        }
        if (dancer != null)
        {
            Character(dancer.transform, "AnoViejoBailarin", squareCenter);
            Portrait(dancer, "npcPortrait", "viejodanzante");
        }

        // --- The 3 pieces ---
        if (artisanQuest != null && artisanQuest.rewardPiece != null) Piece(artisanQuest.rewardPiece, "RopaVieja");
        if (dancer != null && dancer.rewardPiece != null) Piece(dancer.rewardPiece, "CostalLleno");
        if (travelerNpc != null && travelerNpc.rewardPiece != null) Piece(travelerNpc.rewardPiece, "Careta");

        // --- Golden logs ---
        if (artisanQuest != null && artisanQuest.woodLogs != null)
        {
            int n = 0;
            foreach (var log in artisanQuest.woodLogs)
                if (log != null && Log(log)) n++;
            if (n > 0) s_Report.Add($"Troncos dorados: {n}");
        }

        // --- Obstacles ---
        int styrofoam = 0;
        foreach (var obs in FindAll<MovingObstacle>(scene))
            if (Styrofoam(obs)) styrofoam++;
        if (styrofoam > 0) s_Report.Add($"Bloques de icopor rodando: {styrofoam}");

        int sawdust = 0;
        foreach (var obs in FindAll<TripObstacle>(scene))
            if (Sawdust(obs, sawdust)) sawdust++;
        if (sawdust > 0) s_Report.Add($"Montones de aserrín regado: {sawdust}");

        // --- Sack in stages next to the Bailarín ---
        if (dancer != null) Sack(dancer);

        // --- Chair and complete Año Viejo ---
        if (point != null && gm != null) ChairAndOldYear(scene, gm, point, player);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        s_Report.Add("");
        s_Report.Add("La escena quedó guardada. Si algo no te gusta, Ctrl+Z lo deshace.");
        Debug.Log("[Año Viejo] Models connected:\n" + string.Join("\n", s_Report));
        EditorUtility.DisplayDialog("Año Viejo: modelos conectados", string.Join("\n", s_Report), "Listo");
    }

    // ---------- Each kind of object ----------

    static void Character(Transform npc, string model, Vector3 lookAt)
    {
        var fbx = LoadModel(model);
        if (fbx == null) return;
        var b = Hide(npc.gameObject, false);
        var m = Measure(fbx);
        float k = CharacterHeight / m.size.y;
        var rot = LookTowards(npc.position, lookAt);
        Place(npc, fbx, k, rot, Bottom(b, k * m.size.y), m);
        s_Report.Add($"{npc.name}: {model}");
    }

    static void Piece(GameObject piece, string model)
    {
        var fbx = LoadModel(model);
        if (fbx == null) return;
        var b = Hide(piece, false);
        var m = Measure(fbx);
        float k = PieceSize / Max(m.size);
        Place(piece.transform, fbx, k, Quaternion.identity, b.center, m);
        s_Report.Add($"{piece.name}: {model}");
    }

    static bool Log(GameObject log)
    {
        var fbx = LoadModel("TroncoDorado");
        if (fbx == null) return false;
        var b = Hide(log, true);
        var m = Measure(fbx);
        float k = Mathf.Max(0.6f, Max(b.size)) / Max(m.size);
        Place(log.transform, fbx, k, Quaternion.identity, b.center, m);
        return true;
    }

    static bool Styrofoam(MovingObstacle obs)
    {
        var fbx = LoadModel("Icopor");
        if (fbx == null) return false;
        Hide(obs.gameObject, true);
        var m = Measure(fbx);
        // the model lies along X: that axis must be the axis it rolls around
        float diameter = Mathf.Max(0.3f, obs.heightAboveGround * 2f);
        float k = diameter / ((m.size.y + m.size.z) * 0.5f);
        Vector3 axis = obs.spinAxis.sqrMagnitude > 0.0001f ? obs.transform.TransformDirection(obs.spinAxis.normalized) : obs.transform.forward;
        var rot = Quaternion.FromToRotation(Vector3.right, axis);
        Place(obs.transform, fbx, k, rot, obs.transform.position, m);
        SetText(obs, "message", "¡Te golpeó un bloque de icopor! Se te cayó la pieza: recógela otra vez");
        return true;
    }

    static bool Sawdust(TripObstacle obs, int index)
    {
        var fbx = LoadModel("Aserrin");
        if (fbx == null) return false;
        // hides the flat sawdust disc (not the other objects around it)
        foreach (var r in obs.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (r.transform.parent == obs.transform && mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Cylinder")
                HideRenderer(r);
        }
        var m = Measure(fbx);
        float width = 2.6f;
        var sphere = obs.GetComponent<SphereCollider>();
        if (sphere != null) width = sphere.radius * 2f * 0.85f * Max(obs.transform.lossyScale);
        float k = width / Mathf.Max(m.size.x, m.size.z);
        float squash = Mathf.Min(1f, MaxSawdustHeight / (k * m.size.y));
        var extra = new Vector3(1f, squash, 1f);
        Vector3 center = obs.transform.position;
        float ground = GroundHeight(center);
        center.y = ground + k * squash * m.size.y * 0.5f;
        Place(obs.transform, fbx, k, Quaternion.Euler(0f, index * 73f, 0f), center, m, extra);
        return true;
    }

    static void Sack(DancerMiniGame dancer)
    {
        var empty = LoadModel("CostalVacio");
        var half = LoadModel("CostalMedio");
        var full = LoadModel("CostalLleno");
        if (empty == null || half == null || full == null) return;

        foreach (var t in Object.FindObjectsByType<SackStages>(FindObjectsInactive.Include))
            Undo.DestroyObjectImmediate(t.gameObject);

        // it goes where the sack piece appears, so the full sack "turns into" the piece to carry
        Vector3 where = dancer.rewardPiece != null ? dancer.rewardPiece.transform.position : dancer.transform.position + Vector3.left * 1.5f;
        where.y = GroundHeight(where);
        var root = new GameObject("Costal por estados");
        Undo.RegisterCreatedObjectUndo(root, "Costal por estados");
        root.transform.SetPositionAndRotation(where, LookTowards(where, dancer.transform.position));

        var stages = new List<GameObject>();
        foreach (var (stageName, fbx) in new[] { ("Vacío", empty), ("Medio lleno", half), ("Lleno", full) })
        {
            var stage = new GameObject(stageName);
            Undo.RegisterCreatedObjectUndo(stage, stageName);
            stage.transform.SetParent(root.transform, false);
            var m = Measure(fbx);
            float k = SackSize / Max(m.size);
            Place(stage.transform, fbx, k, root.transform.rotation, where + Vector3.up * (k * m.size.y * 0.5f), m);
            stages.Add(stage);
        }

        var sackStages = Undo.AddComponent<SackStages>(root);
        sackStages.bar = dancer.progressBar;
        sackStages.stages = stages.ToArray();
        sackStages.rewardPiece = dancer.rewardPiece;
        s_Report.Add("Costal en 3 estados junto al Año Viejo Bailarín");
    }

    static void ChairAndOldYear(Scene scene, GameManager gm, DeliveryPoint point, Transform player)
    {
        Vector3 pos = point.transform.position;
        float ground = GroundHeight(pos);
        Vector3 lookAt = player != null ? player.position : pos + Vector3.back;
        var rot = LookTowards(pos, lookAt);

        // Empty chair, from the start
        GameObject chair = null;
        var chairFbx = LoadModel("Silla");
        if (chairFbx != null)
        {
            var m = Measure(chairFbx);
            float k = ChairHeight / m.size.y;
            var inst = Place(point.transform, chairFbx, k, rot, new Vector3(pos.x, ground + k * m.size.y * 0.5f, pos.z), m, null, "Silla (modelo 3D)");
            chair = inst;
            AddToHideOnWin(gm, chair);
            s_Report.Add("Punto de entrega: silla vacía");
        }

        // Complete seated Año Viejo (appears when winning)
        if (gm.fullAnoViejoModel != null)
        {
            var fbx = LoadModel("AnoViejoSentado");
            if (fbx != null)
            {
                var complete = gm.fullAnoViejoModel;
                Hide(complete, false);
                var m = Measure(fbx);
                float k = OldYearHeight / m.size.y;
                Vector3 c = complete.transform.position;
                Place(complete.transform, fbx, k, rot, new Vector3(c.x, ground + k * m.size.y * 0.5f, c.z), m);
                s_Report.Add($"{complete.name}: Año Viejo sentado en su silla");
            }
        }

        // The Año Viejo is assembled by stacking the pieces on the chair
        foreach (var old in Object.FindObjectsByType<OldYearEffigy>(FindObjectsInactive.Include))
            Undo.DestroyObjectImmediate(old.gameObject);
        var go = new GameObject("AnoViejoArmable");
        Undo.RegisterCreatedObjectUndo(go, "AnoViejoArmable");
        var stack = new GameObject("Asiento (aquí se apilan las piezas)");
        Undo.RegisterCreatedObjectUndo(stack, "Asiento");
        stack.transform.SetParent(go.transform, false);
        stack.transform.SetPositionAndRotation(new Vector3(pos.x, ground + ChairHeight * 0.5f + 0.3f, pos.z), rot);
        var effigy = Undo.AddComponent<OldYearEffigy>(go);
        effigy.mode = OldYearEffigy.Mode.StackOnChair;
        effigy.stackPoint = stack.transform;
        s_Report.Add("Las piezas entregadas se apilan en la silla");
    }

    // ---------- Helpers ----------

    struct Measurement { public Vector3 center, size; }

    /// <summary>Finds the model inside Assets/Modelos Ano Viejo/(name).</summary>
    static GameObject LoadModel(string name)
    {
        string path = Folder + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) { s_Report.Add($"Falta la carpeta {path}"); return null; }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { path }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null) return go;
        }
        s_Report.Add($"No hay modelo en {path}");
        return null;
    }

    /// <summary>Size and center of the model without rotation or scale.</summary>
    static Measurement Measure(GameObject fbx)
    {
        var tmp = (GameObject)Object.Instantiate(fbx);
        tmp.hideFlags = HideFlags.HideAndDontSave;
        tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        tmp.transform.localScale = Vector3.one;
        var b = MeshBounds(tmp, null);
        Object.DestroyImmediate(tmp);
        if (b.size == Vector3.zero) b.size = Vector3.one;
        return new Measurement { center = b.center, size = b.size };
    }

    /// <summary>Puts the model as a child of parent, with size k, rotation rot and its center at worldCenter.</summary>
    static GameObject Place(Transform parent, GameObject fbx, float k, Quaternion rot, Vector3 worldCenter, Measurement m,
        Vector3? extra = null, string objectName = ModelName)
    {
        var old = parent.Find(objectName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(inst, objectName);
        inst.name = objectName;
        inst.transform.SetParent(parent, false);
        inst.transform.SetAsFirstSibling();

        Vector3 scale = Vector3.one * k;
        if (extra.HasValue) scale = Vector3.Scale(scale, extra.Value);
        float parentScale = Max(parent.lossyScale);
        inst.transform.rotation = rot;
        inst.transform.localScale = scale / Mathf.Max(0.0001f, parentScale);
        inst.transform.position = worldCenter - rot * Vector3.Scale(m.center, scale);
        return inst;
    }

    /// <summary>Hides the shapes of an object and returns the space they took.</summary>
    static Bounds Hide(GameObject go, bool includeChildren)
    {
        var oldModel = go.transform.Find(ModelName);
        var b = MeshBounds(go, oldModel);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (oldModel != null && r.transform.IsChildOf(oldModel)) continue;
            if (!includeChildren && r.gameObject != go) continue;
            HideRenderer(r);
        }
        if (b.size == Vector3.zero) b = new Bounds(go.transform.position, Vector3.one);
        return b;
    }

    static void HideRenderer(Renderer r)
    {
        if (!r.enabled) return;
        Undo.RecordObject(r, "Hide shape");
        r.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }

    /// <summary>Space taken by the meshes (works even if the object is inactive).</summary>
    static Bounds MeshBounds(GameObject go, Transform exclude)
    {
        bool any = false;
        Bounds b = default;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (exclude != null && mf.transform.IsChildOf(exclude)) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null) continue;
            var lb = mf.sharedMesh.bounds;
            var mat = mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = mat.MultiplyPoint3x4(p);
                if (!any) { b = new Bounds(w, Vector3.zero); any = true; }
                else b.Encapsulate(w);
            }
        }
        return b;
    }

    static Vector3 Bottom(Bounds b, float height) => new Vector3(b.center.x, b.min.y + height * 0.5f, b.center.z);

    static Quaternion LookTowards(Vector3 from, Vector3 to)
    {
        var d = to - from; d.y = 0f;
        return d.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    static float GroundHeight(Vector3 p)
    {
        var t = Terrain.activeTerrain;
        if (t != null) return t.SampleHeight(p) + t.transform.position.y;
        if (Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var hit, 50f, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y;
        return p.y;
    }

    static float Max(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

    static void Portrait(Object component, string field, string fileName)
    {
        string path = Folder + "/Retratos/" + fileName + ".png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { s_Report.Add($"Falta el retrato {path}"); return; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) { s_Report.Add($"No pude usar {path} como retrato"); return; }
        }
        var so = new SerializedObject(component);
        var p = so.FindProperty(field);
        if (p == null) return;
        p.objectReferenceValue = sprite;
        so.ApplyModifiedProperties();
    }

    static void SetText(Object component, string field, string value)
    {
        var so = new SerializedObject(component);
        var p = so.FindProperty(field);
        if (p == null) return;
        p.stringValue = value;
        so.ApplyModifiedProperties();
    }

    static void AddToHideOnWin(GameManager gm, GameObject go)
    {
        var so = new SerializedObject(gm);
        var list = so.FindProperty("hideOnWin");
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            var e = list.GetArrayElementAtIndex(i);
            if (e.objectReferenceValue == null || e.objectReferenceValue == go) list.DeleteArrayElementAtIndex(i);
        }
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = go;
        so.ApplyModifiedProperties();
    }

    static T FindFirst<T>(Scene scene) where T : Component
    {
        var all = FindAll<T>(scene);
        return all.Count > 0 ? all[0] : null;
    }

    static List<T> FindAll<T>(Scene scene) where T : Component
    {
        var list = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            list.AddRange(root.GetComponentsInChildren<T>(true));
        return list;
    }
}
