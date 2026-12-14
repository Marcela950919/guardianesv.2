using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Retratos como Sprite y mapas normales bien marcados, para los archivos de Assets/Modelos Ano Viejo.</summary>
public class ImportacionModelosAnoViejo : AssetPostprocessor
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
/// Menú "Año Viejo > Conectar modelos 3D": cambia las figuras geométricas de la escena Juegoviejo
/// por los modelos de "Assets/Modelos Ano Viejo" (personajes, piezas, troncos dorados, aserrín regado,
/// bloques de icopor, silla y Año Viejo completo), pone los retratos nuevos y guarda la escena.
/// Se puede usar varias veces: cada vez reemplaza los modelos que puso antes. Ctrl+Z lo deshace.
/// </summary>
public static class ConectarModelosAnoViejo
{
    const string Carpeta = "Assets/Modelos Ano Viejo";
    const string RutaEscena = "Assets/Scenes/Juegoviejo.unity";
    const string NombreModelo = "Modelo 3D";

    // Tamaños en metros
    const float AltoPersonaje = 1.8f;
    const float TamPieza = 0.8f;
    const float AltoSilla = 0.95f;
    const float AltoAnoViejo = 1.45f;
    const float TamCostal = 0.75f;
    const float AltoMaxAserrin = 0.3f;

    static readonly List<string> s_Informe = new List<string>();

    // ---------- Menú ----------

    [MenuItem("Año Viejo/Conectar modelos 3D")]
    static void Conectar()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta))
        {
            EditorUtility.DisplayDialog("Año Viejo", "No encontré la carpeta " + Carpeta + ".", "OK");
            return;
        }

        var escena = SceneManager.GetActiveScene();
        if (escena.path != RutaEscena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            escena = EditorSceneManager.OpenScene(RutaEscena);
        }

        s_Informe.Clear();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Conectar modelos del Año Viejo");
        int grupo = Undo.GetCurrentGroup();

        var gm = Buscar<GameManager>(escena);
        var punto = Buscar<PuntoEntrega>(escena);
        var artesanoQuest = Buscar<ArtisanQuest>(escena);
        var danzante = Buscar<DanzanteMiniGame>(escena);
        var jugador = gm != null && gm.jugador != null ? gm.jugador : null;
        Vector3 centroPlaza = punto != null ? punto.transform.position : Vector3.zero;

        // --- Personajes ---
        NPCInteraction npcArtesano = null, npcViajero = null;
        foreach (var npc in Todos<NPCInteraction>(escena))
        {
            if (npc.startsArtisanQuest) npcArtesano = npc;
            else npcViajero = npc;
        }
        if (npcArtesano != null)
        {
            Personaje(npcArtesano.transform, "Artesano", centroPlaza);
            Retrato(npcArtesano, "npcPortrait", "artesano");
        }
        if (npcViajero != null)
        {
            Personaje(npcViajero.transform, "AnoViejoViajero", centroPlaza);
            Retrato(npcViajero, "npcPortrait", "viejo viajero");
            Texto(npcViajero, "npcMessage",
                "¡Hola! Soy el Año Viejo Viajero y ya me voy de viaje con mi maleta. Antes te regalo esta careta con sombrero: " +
                "tu Año Viejo necesita una cara. Pasa por encima para recogerla y llévala al Año Viejo.");
        }
        if (danzante != null)
        {
            Personaje(danzante.transform, "AnoViejoBailarin", centroPlaza);
            Retrato(danzante, "npcPortrait", "viejodanzante");
        }

        // --- Las 3 piezas ---
        if (artesanoQuest != null && artesanoQuest.rewardPiece != null) Pieza(artesanoQuest.rewardPiece, "RopaVieja");
        if (danzante != null && danzante.rewardPiece != null) Pieza(danzante.rewardPiece, "CostalLleno");
        if (npcViajero != null && npcViajero.rewardPiece != null) Pieza(npcViajero.rewardPiece, "Careta");

        // --- Troncos dorados ---
        if (artesanoQuest != null && artesanoQuest.woodLogs != null)
        {
            int n = 0;
            foreach (var log in artesanoQuest.woodLogs)
                if (log != null && Tronco(log)) n++;
            if (n > 0) s_Informe.Add($"Troncos dorados: {n}");
        }

        // --- Obstáculos ---
        int icopor = 0;
        foreach (var obs in Todos<ObstaculoMovil>(escena))
            if (Icopor(obs)) icopor++;
        if (icopor > 0) s_Informe.Add($"Bloques de icopor rodando: {icopor}");

        int aserrin = 0;
        foreach (var obs in Todos<ObstaculoTropiezo>(escena))
            if (Aserrin(obs, aserrin)) aserrin++;
        if (aserrin > 0) s_Informe.Add($"Montones de aserrín regado: {aserrin}");

        // --- Costal por estados junto al Bailarín ---
        if (danzante != null) Costal(danzante);

        // --- Silla y Año Viejo completo ---
        if (punto != null && gm != null) SillaYAnoViejo(escena, gm, punto, jugador);

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        s_Informe.Add("");
        s_Informe.Add("La escena quedó guardada. Si algo no te gusta, Ctrl+Z lo deshace.");
        Debug.Log("[Año Viejo] Modelos conectados:\n" + string.Join("\n", s_Informe));
        EditorUtility.DisplayDialog("Año Viejo: modelos conectados", string.Join("\n", s_Informe), "Listo");
    }

    // ---------- Cada tipo de objeto ----------

    static void Personaje(Transform npc, string modelo, Vector3 mirarA)
    {
        var fbx = Modelo(modelo);
        if (fbx == null) return;
        var b = Ocultar(npc.gameObject, false);
        var m = Medir(fbx);
        float k = AltoPersonaje / m.size.y;
        var rot = MirarHacia(npc.position, mirarA);
        Colocar(npc, fbx, k, rot, Base(b, k * m.size.y), m);
        s_Informe.Add($"{npc.name}: {modelo}");
    }

    static void Pieza(GameObject pieza, string modelo)
    {
        var fbx = Modelo(modelo);
        if (fbx == null) return;
        var b = Ocultar(pieza, false);
        var m = Medir(fbx);
        float k = TamPieza / Max(m.size);
        Colocar(pieza.transform, fbx, k, Quaternion.identity, b.center, m);
        s_Informe.Add($"{pieza.name}: {modelo}");
    }

    static bool Tronco(GameObject log)
    {
        var fbx = Modelo("TroncoDorado");
        if (fbx == null) return false;
        var b = Ocultar(log, true);
        var m = Medir(fbx);
        float k = Mathf.Max(0.6f, Max(b.size)) / Max(m.size);
        Colocar(log.transform, fbx, k, Quaternion.identity, b.center, m);
        return true;
    }

    static bool Icopor(ObstaculoMovil obs)
    {
        var fbx = Modelo("Icopor");
        if (fbx == null) return false;
        Ocultar(obs.gameObject, true);
        var m = Medir(fbx);
        // el modelo está acostado a lo largo de X: ese eje debe ser el eje sobre el que rueda
        float diametro = Mathf.Max(0.3f, obs.alturaSobreSuelo * 2f);
        float k = diametro / ((m.size.y + m.size.z) * 0.5f);
        Vector3 eje = obs.ejeDeGiro.sqrMagnitude > 0.0001f ? obs.transform.TransformDirection(obs.ejeDeGiro.normalized) : obs.transform.forward;
        var rot = Quaternion.FromToRotation(Vector3.right, eje);
        Colocar(obs.transform, fbx, k, rot, obs.transform.position, m);
        Texto(obs, "mensaje", "¡Te golpeó un bloque de icopor! Se te cayó la pieza: recógela otra vez");
        return true;
    }

    static bool Aserrin(ObstaculoTropiezo obs, int indice)
    {
        var fbx = Modelo("Aserrin");
        if (fbx == null) return false;
        // esconde el disco plano de aserrín (no los demás objetos que hay alrededor)
        foreach (var r in obs.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (r.transform.parent == obs.transform && mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Cylinder")
                Esconder(r);
        }
        var m = Medir(fbx);
        float ancho = 2.6f;
        var esfera = obs.GetComponent<SphereCollider>();
        if (esfera != null) ancho = esfera.radius * 2f * 0.85f * Max(obs.transform.lossyScale);
        float k = ancho / Mathf.Max(m.size.x, m.size.z);
        float aplastar = Mathf.Min(1f, AltoMaxAserrin / (k * m.size.y));
        var extra = new Vector3(1f, aplastar, 1f);
        Vector3 centro = obs.transform.position;
        float suelo = Suelo(centro);
        centro.y = suelo + k * aplastar * m.size.y * 0.5f;
        Colocar(obs.transform, fbx, k, Quaternion.Euler(0f, indice * 73f, 0f), centro, m, extra);
        return true;
    }

    static void Costal(DanzanteMiniGame danzante)
    {
        var vacio = Modelo("CostalVacio");
        var medio = Modelo("CostalMedio");
        var lleno = Modelo("CostalLleno");
        if (vacio == null || medio == null || lleno == null) return;

        foreach (var t in Object.FindObjectsByType<CostalPorEstados>(FindObjectsInactive.Include))
            Undo.DestroyObjectImmediate(t.gameObject);

        // va donde aparece la pieza del costal, así el costal lleno "se convierte" en la pieza para llevar
        Vector3 donde = danzante.rewardPiece != null ? danzante.rewardPiece.transform.position : danzante.transform.position + Vector3.left * 1.5f;
        donde.y = Suelo(donde);
        var raiz = new GameObject("Costal por estados");
        Undo.RegisterCreatedObjectUndo(raiz, "Costal por estados");
        raiz.transform.SetPositionAndRotation(donde, MirarHacia(donde, danzante.transform.position));

        var estados = new List<GameObject>();
        foreach (var (nombre, fbx) in new[] { ("Vacío", vacio), ("Medio lleno", medio), ("Lleno", lleno) })
        {
            var estado = new GameObject(nombre);
            Undo.RegisterCreatedObjectUndo(estado, nombre);
            estado.transform.SetParent(raiz.transform, false);
            var m = Medir(fbx);
            float k = TamCostal / Max(m.size);
            Colocar(estado.transform, fbx, k, raiz.transform.rotation, donde + Vector3.up * (k * m.size.y * 0.5f), m);
            estados.Add(estado);
        }

        var cpe = Undo.AddComponent<CostalPorEstados>(raiz);
        cpe.barra = danzante.progressBar;
        cpe.estados = estados.ToArray();
        cpe.piezaRecompensa = danzante.rewardPiece;
        s_Informe.Add("Costal en 3 estados junto al Año Viejo Bailarín");
    }

    static void SillaYAnoViejo(Scene escena, GameManager gm, PuntoEntrega punto, Transform jugador)
    {
        Vector3 pos = punto.transform.position;
        float suelo = Suelo(pos);
        Vector3 mirarA = jugador != null ? jugador.position : pos + Vector3.back;
        var rot = MirarHacia(pos, mirarA);

        // Silla vacía, desde el inicio
        GameObject silla = null;
        var fbxSilla = Modelo("Silla");
        if (fbxSilla != null)
        {
            var m = Medir(fbxSilla);
            float k = AltoSilla / m.size.y;
            var inst = Colocar(punto.transform, fbxSilla, k, rot, new Vector3(pos.x, suelo + k * m.size.y * 0.5f, pos.z), m, null, "Silla (modelo 3D)");
            silla = inst;
            AgregarAOcultar(gm, silla);
            s_Informe.Add("Punto de entrega: silla vacía");
        }

        // Año Viejo completo sentado (aparece al ganar)
        if (gm.fullAnoViejoModel != null)
        {
            var fbx = Modelo("AnoViejoSentado");
            if (fbx != null)
            {
                var completo = gm.fullAnoViejoModel;
                Ocultar(completo, false);
                var m = Medir(fbx);
                float k = AltoAnoViejo / m.size.y;
                Vector3 c = completo.transform.position;
                Colocar(completo.transform, fbx, k, rot, new Vector3(c.x, suelo + k * m.size.y * 0.5f, c.z), m);
                s_Informe.Add($"{completo.name}: Año Viejo sentado en su silla");
            }
        }

        // El Año Viejo se arma apilando las piezas sobre la silla
        foreach (var viejo in Object.FindObjectsByType<AnoViejoArmable>(FindObjectsInactive.Include))
            Undo.DestroyObjectImmediate(viejo.gameObject);
        var go = new GameObject("AnoViejoArmable");
        Undo.RegisterCreatedObjectUndo(go, "AnoViejoArmable");
        var apilar = new GameObject("Asiento (aquí se apilan las piezas)");
        Undo.RegisterCreatedObjectUndo(apilar, "Asiento");
        apilar.transform.SetParent(go.transform, false);
        apilar.transform.SetPositionAndRotation(new Vector3(pos.x, suelo + AltoSilla * 0.5f + 0.3f, pos.z), rot);
        var armable = Undo.AddComponent<AnoViejoArmable>(go);
        armable.modo = AnoViejoArmable.Modo.ApilarEnSilla;
        armable.puntoApilar = apilar.transform;
        s_Informe.Add("Las piezas entregadas se apilan en la silla");
    }

    // ---------- Ayudas ----------

    struct Medida { public Vector3 center, size; }

    /// <summary>Busca el modelo dentro de Assets/Modelos Ano Viejo/(nombre).</summary>
    static GameObject Modelo(string nombre)
    {
        string ruta = Carpeta + "/" + nombre;
        if (!AssetDatabase.IsValidFolder(ruta)) { s_Informe.Add($"Falta la carpeta {ruta}"); return null; }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ruta }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null) return go;
        }
        s_Informe.Add($"No hay modelo en {ruta}");
        return null;
    }

    /// <summary>Tamaño y centro del modelo sin girar ni escalar.</summary>
    static Medida Medir(GameObject fbx)
    {
        var tmp = (GameObject)Object.Instantiate(fbx);
        tmp.hideFlags = HideFlags.HideAndDontSave;
        tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        tmp.transform.localScale = Vector3.one;
        var b = BoundsMalla(tmp, null);
        Object.DestroyImmediate(tmp);
        if (b.size == Vector3.zero) b.size = Vector3.one;
        return new Medida { center = b.center, size = b.size };
    }

    /// <summary>Pone el modelo como hijo de padre, con tamaño k, giro rot y su centro en centroMundo.</summary>
    static GameObject Colocar(Transform padre, GameObject fbx, float k, Quaternion rot, Vector3 centroMundo, Medida m,
        Vector3? extra = null, string nombre = NombreModelo)
    {
        var viejo = padre.Find(nombre);
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, padre.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(inst, nombre);
        inst.name = nombre;
        inst.transform.SetParent(padre, false);
        inst.transform.SetAsFirstSibling();

        Vector3 escala = Vector3.one * k;
        if (extra.HasValue) escala = Vector3.Scale(escala, extra.Value);
        float escalaPadre = Max(padre.lossyScale);
        inst.transform.rotation = rot;
        inst.transform.localScale = escala / Mathf.Max(0.0001f, escalaPadre);
        inst.transform.position = centroMundo - rot * Vector3.Scale(m.center, escala);
        return inst;
    }

    /// <summary>Esconde las figuras de un objeto y devuelve el espacio que ocupaban.</summary>
    static Bounds Ocultar(GameObject go, bool tambienHijos)
    {
        var modeloViejo = go.transform.Find(NombreModelo);
        var b = BoundsMalla(go, modeloViejo);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (modeloViejo != null && r.transform.IsChildOf(modeloViejo)) continue;
            if (!tambienHijos && r.gameObject != go) continue;
            Esconder(r);
        }
        if (b.size == Vector3.zero) b = new Bounds(go.transform.position, Vector3.one);
        return b;
    }

    static void Esconder(Renderer r)
    {
        if (!r.enabled) return;
        Undo.RecordObject(r, "Esconder figura");
        r.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }

    /// <summary>Espacio que ocupan las mallas (funciona aunque el objeto esté desactivado).</summary>
    static Bounds BoundsMalla(GameObject go, Transform excluir)
    {
        bool hay = false;
        Bounds b = default;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (excluir != null && mf.transform.IsChildOf(excluir)) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null) continue;
            var lb = mf.sharedMesh.bounds;
            var mat = mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = mat.MultiplyPoint3x4(p);
                if (!hay) { b = new Bounds(w, Vector3.zero); hay = true; }
                else b.Encapsulate(w);
            }
        }
        return b;
    }

    static Vector3 Base(Bounds b, float alto) => new Vector3(b.center.x, b.min.y + alto * 0.5f, b.center.z);

    static Quaternion MirarHacia(Vector3 desde, Vector3 hacia)
    {
        var d = hacia - desde; d.y = 0f;
        return d.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    static float Suelo(Vector3 p)
    {
        var t = Terrain.activeTerrain;
        if (t != null) return t.SampleHeight(p) + t.transform.position.y;
        if (Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var hit, 50f, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y;
        return p.y;
    }

    static float Max(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

    static void Retrato(Object componente, string campo, string nombreArchivo)
    {
        string ruta = Carpeta + "/Retratos/" + nombreArchivo + ".png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (sprite == null)
        {
            var ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) { s_Informe.Add($"Falta el retrato {ruta}"); return; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            if (sprite == null) { s_Informe.Add($"No pude usar {ruta} como retrato"); return; }
        }
        var so = new SerializedObject(componente);
        var p = so.FindProperty(campo);
        if (p == null) return;
        p.objectReferenceValue = sprite;
        so.ApplyModifiedProperties();
    }

    static void Texto(Object componente, string campo, string valor)
    {
        var so = new SerializedObject(componente);
        var p = so.FindProperty(campo);
        if (p == null) return;
        p.stringValue = valor;
        so.ApplyModifiedProperties();
    }

    static void AgregarAOcultar(GameManager gm, GameObject go)
    {
        var so = new SerializedObject(gm);
        var lista = so.FindProperty("ocultarAlGanar");
        for (int i = lista.arraySize - 1; i >= 0; i--)
        {
            var e = lista.GetArrayElementAtIndex(i);
            if (e.objectReferenceValue == null || e.objectReferenceValue == go) lista.DeleteArrayElementAtIndex(i);
        }
        lista.arraySize++;
        lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = go;
        so.ApplyModifiedProperties();
    }

    static T Buscar<T>(Scene escena) where T : Component
    {
        var todos = Todos<T>(escena);
        return todos.Count > 0 ? todos[0] : null;
    }

    static List<T> Todos<T>(Scene escena) where T : Component
    {
        var lista = new List<T>();
        foreach (var raiz in escena.GetRootGameObjects())
            lista.AddRange(raiz.GetComponentsInChildren<T>(true));
        return lista;
    }
}
