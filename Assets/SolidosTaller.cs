using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Los muebles del taller (mesas, sillas, cajas, tocones) vienen de paquetes sin colisión y el jugador
/// los atravesaba. Al cargar una escena con un objeto "Taller", a cada pieza visible de esos muebles
/// se le pone una caja de colisión de su mismo tamaño (una por pieza, para que no queden paredes invisibles).
/// Solo se hace con los muebles de las zonas de trabajo (no con el edificio) y no con cosas pequeñas
/// como herramientas. También se hace con la silla del Año Viejo. No cambia la escena guardada.
/// </summary>
public static class SolidosTaller
{
    const float TamMinimo = 0.35f; // las piezas más pequeñas que esto (cuchillos, herramientas) no estorban

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        foreach (var raiz in escena.GetRootGameObjects())
        {
            if (raiz.name == "Taller")
            {
                foreach (Transform zona in raiz.transform)
                {
                    // el edificio y otros objetos sueltos del taller se dejan como están
                    if (zona.GetComponent<Renderer>() != null || PrefabRaiz(zona)) continue;
                    foreach (Transform mueble in zona) HacerSolido(mueble.gameObject);
                }
            }
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == "Silla (modelo 3D)") HacerSolido(t.gameObject);
        }
    }

    // un objeto que viene entero de un prefab (como el edificio del taller) tiene su propio armado
    static bool PrefabRaiz(Transform t) => t.childCount > 0 && t.name.Contains("Edificio");

    static void HacerSolido(GameObject mueble)
    {
        // algo del juego que debe atravesarse (piezas, aserrín regado, obstáculos)
        if (mueble.GetComponentInChildren<CollectiblePiece>(true) != null) return;
        if (mueble.GetComponentInChildren<ObstaculoTropiezo>(true) != null) return;
        if (mueble.GetComponentInChildren<ObstaculoMovil>(true) != null) return;

        // ya tiene colisión sólida: si está en un objeto vacío (un grupo), se ajusta al tamaño de lo que se ve,
        // porque si el grupo se movió o se agrandó la colisión queda como una pared invisible
        bool tieneSolido = false;
        foreach (var c in mueble.GetComponentsInChildren<Collider>(true))
        {
            if (c.isTrigger) continue;
            tieneSolido = true;
            if (c.GetComponent<Renderer>() == null) AjustarALoQueSeVe(c);
        }
        if (tieneSolido) return;

        foreach (var mf in mueble.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || !r.enabled || !mf.gameObject.activeInHierarchy) continue;
            var tam = r.bounds.size;
            if (Mathf.Max(tam.x, tam.y, tam.z) < TamMinimo) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            mf.gameObject.AddComponent<BoxCollider>(); // se ajusta solo al tamaño de su malla
        }
    }

    /// <summary>
    /// La colisión de un grupo (por ejemplo varios costales) se cambia por una caja en cada pieza que se ve:
    /// si las piezas están separadas, una sola colisión grande dejaba paredes invisibles entre ellas.
    /// </summary>
    static void AjustarALoQueSeVe(Collider c)
    {
        bool puso = false;
        foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || r == null || mf.transform == c.transform) continue;
            if (mf.GetComponent<Collider>() != null) { puso = true; continue; }
            var tam = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
            if (Mathf.Max(tam.x, tam.y, tam.z) < TamMinimo) continue;
            mf.gameObject.AddComponent<BoxCollider>(); // se ajusta solo a su malla (también si la pieza está escondida)
            puso = true;
        }
        c.enabled = false; // la colisión grande del grupo ya no estorba
        if (!puso) { /* grupo sin piezas visibles: nada que chocar */ }
    }
}
