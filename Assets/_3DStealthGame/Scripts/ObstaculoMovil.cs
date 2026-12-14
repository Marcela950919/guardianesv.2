using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Obstáculo que va y viene entre dos puntos (por ejemplo un bloque de icopor rodando).
/// Si choca con el jugador lo empuja y, si llevaba una pieza, la suelta y la pieza vuelve a su lugar.
/// Si encuentra algo sólido en el camino (una mesa, un personaje, el jugador), rebota y se devuelve
/// en vez de atravesarlo.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ObstaculoMovil : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza desde su posición inicial (ida y vuelta).")]
    public Vector3 recorrido = new Vector3(8f, 0f, 0f);
    [Tooltip("Velocidad en metros por segundo.")]
    public float velocidad = 3f;
    [Tooltip("Pausa en cada extremo, en segundos.")]
    public float pausa = 0.6f;
    [Tooltip("Gira mientras avanza, como un tronco rodando (grados por metro). 0 = no gira.")]
    public float giroPorMetro = 0f;
    [Tooltip("Eje local alrededor del cual rueda.")]
    public Vector3 ejeDeGiro = Vector3.up;
    [Tooltip("Desfase para que no todos los obstáculos se muevan igual (0 a 1).")]
    [Range(0f, 1f)] public float desfase = 0f;
    [Tooltip("Si está activo, sube y baja con el terreno para no flotar ni hundirse.")]
    public bool seguirTerreno = true;
    [Tooltip("Altura sobre el terreno (por ejemplo, el radio del tronco).")]
    public float alturaSobreSuelo = 0.45f;
    [Tooltip("Rebota y se devuelve cuando hay algo sólido adelante (mesas, personajes, el jugador).")]
    public bool rebotarConObstaculos = true;

    [Header("Choque con el jugador")]
    public float fuerzaEmpuje = 7f;
    [TextArea] public string mensaje = "¡Te golpeó un tronco! La pieza volvió a su lugar";

    Rigidbody m_Rb;
    Vector3 m_Inicio;
    Quaternion m_RotInicio;
    float m_Pos;          // 0 = inicio, 1 = final del recorrido
    float m_Dir = 1f;     // 1 = de ida, -1 = de vuelta
    float m_Espera;
    float m_GiroAcumulado;
    float m_UltimoGolpe = -10f;
    readonly HashSet<Collider> m_Propios = new HashSet<Collider>();
    readonly HashSet<Collider> m_YaTocabaAlEmpezar = new HashSet<Collider>();
    static readonly Collider[] s_Encontrados = new Collider[24];
    float m_MitadLargo;   // medio largo del bloque a lo largo de su eje (es un cilindro acostado)
    float m_Min = 0f, m_Max = 1f; // parte del recorrido libre de obstáculos

    void Awake()
    {
        m_Rb = GetComponent<Rigidbody>();
        m_Rb.isKinematic = true;
        m_Rb.interpolation = RigidbodyInterpolation.Interpolate;
        m_Inicio = transform.position;
        m_RotInicio = transform.rotation;
        foreach (var c in GetComponentsInChildren<Collider>(true)) m_Propios.Add(c);

        // el desfase arranca cada obstáculo en un punto distinto del recorrido
        float d = desfase * 2f;
        if (d <= 1f) { m_Pos = d; m_Dir = 1f; } else { m_Pos = 2f - d; m_Dir = -1f; }

        AlinearModelo();
        if (correrCosasDelCamino) AbrirCamino();
    }

    /// <summary>
    /// El dibujo del bloque (su modelo 3D) queda acostado a lo largo del eje de giro y centrado,
    /// para que ruede derecho y no dé vueltas chuecas (como una hélice) aunque se haya girado en la escena.
    /// </summary>
    void AlinearModelo()
    {
        Vector3 eje = transform.TransformDirection(ejeDeGiro.sqrMagnitude > 0.0001f ? ejeDeGiro.normalized : Vector3.forward);
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (mf.transform == transform || mf.sharedMesh == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            var t = mf.transform;
            var mb = mf.sharedMesh.bounds;
            Vector3 tam = Vector3.Scale(mb.size, t.lossyScale);
            Vector3 largoLocal = tam.x >= tam.y && tam.x >= tam.z ? Vector3.right : tam.y >= tam.z ? Vector3.up : Vector3.forward;
            Vector3 largo = t.TransformDirection(largoLocal);
            if (Vector3.Dot(largo, eje) < 0f) largo = -largo;
            t.rotation = Quaternion.FromToRotation(largo, eje) * t.rotation;
            // su centro sobre el eje del bloque
            Vector3 centro = t.TransformPoint(mb.center);
            t.position += transform.position - centro;
        }
    }

    [Tooltip("Al empezar, corre hacia un lado los muebles y adornos que estén en el camino del bloque, para que no los atraviese.")]
    public bool correrCosasDelCamino = true;

    /// <summary>Muebles del taller y adornos del aserrín (bolsas, radio, tablas) que se pueden correr.</summary>
    static List<Transform> CosasMovibles()
    {
        var lista = new List<Transform>();
        foreach (var raiz in RaicesDeEscena())
        {
            if (raiz.name != "Taller") continue;
            foreach (Transform zona in raiz.transform)
            {
                if (zona.GetComponent<Renderer>() != null || zona.name.Contains("Edificio")) continue;
                foreach (Transform mueble in zona) lista.Add(mueble);
            }
        }
        foreach (var ot in FindObjectsByType<ObstaculoTropiezo>(FindObjectsInactive.Exclude))
            foreach (Transform hijo in ot.transform)
                if (hijo.name != "Modelo 3D" && hijo.GetComponentInChildren<Renderer>() != null) lista.Add(hijo);
        lista.RemoveAll(t => t.GetComponentInChildren<ObstaculoMovil>(true) != null || t.GetComponentInChildren<CollectiblePiece>(true) != null);
        return lista;
    }

    static IEnumerable<Transform> RaicesDeEscena()
    {
        foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) yield return g.transform;
    }

    static bool BoundsVisibles(Transform t, out Bounds b)
    {
        b = default; bool hay = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        return hay;
    }

    /// <summary>Corre a un lado lo que esté en la franja por donde rueda el bloque.</summary>
    void AbrirCamino()
    {
        Vector3 dir = recorrido; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

        if (!BoundsVisibles(transform, out var propio)) return;
        float mitadLargo = Mathf.Max(Radio(), Mathf.Max(propio.extents.x, propio.extents.z) * 0.9f);
        Vector3 eje = transform.TransformDirection(ejeDeGiro.sqrMagnitude > 0.0001f ? ejeDeGiro.normalized : Vector3.forward);
        eje.y = 0f; eje = eje.sqrMagnitude > 0.0001f ? eje.normalized : Vector3.forward;

        Vector3 p0 = Centro(Posicion(0f)), p1 = Centro(Posicion(1f));
        float anchoMedio = Mathf.Abs(Vector3.Dot(eje, perp)) * mitadLargo + Radio() + 0.25f;
        float largoExtra = Mathf.Abs(Vector3.Dot(eje, dir)) * mitadLargo + Radio() + 0.25f;
        float c = Vector3.Dot(p0, perp);
        float d0 = Mathf.Min(Vector3.Dot(p0, dir), Vector3.Dot(p1, dir)) - largoExtra;
        float d1 = Mathf.Max(Vector3.Dot(p0, dir), Vector3.Dot(p1, dir)) + largoExtra;
        float y = p0.y;

        foreach (var cosa in CosasMovibles())
        {
            if (!BoundsVisibles(cosa, out var b)) continue;
            if (b.max.y < y - Radio() * 0.6f || b.min.y > y + Radio() * 2f) continue; // al ras del piso o en lo alto
            if (b.size.x > 8f || b.size.z > 8f) continue; // algo muy grande: mejor no moverlo
            float pMin = float.MaxValue, pMax = float.MinValue, qMin = float.MaxValue, qMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var esq = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, 0f, (i & 2) == 0 ? b.min.z : b.max.z);
                float pp = Vector3.Dot(esq, perp), qq = Vector3.Dot(esq, dir);
                pMin = Mathf.Min(pMin, pp); pMax = Mathf.Max(pMax, pp); qMin = Mathf.Min(qMin, qq); qMax = Mathf.Max(qMax, qq);
            }
            if (qMax < d0 || qMin > d1 || pMax < c - anchoMedio || pMin > c + anchoMedio) continue;
            float corrimiento = (pMin + pMax) * 0.5f >= c ? (c + anchoMedio) - pMin : (c - anchoMedio) - pMax;
            cosa.position += perp * corrimiento;
        }
        Physics.SyncTransforms();
    }

    void Start()
    {
        // lo que ya tocaba al empezar (por ejemplo el piso del taller) no lo hace rebotar
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in GetComponentsInChildren<Renderer>()) if (r.enabled) b.Encapsulate(r.bounds);
        m_MitadLargo = Mathf.Max(Radio(), Mathf.Max(b.extents.x, b.extents.z) * 0.9f);
        int n = Contactos(Posicion(m_Pos));
        for (int i = 0; i < n; i++) m_YaTocabaAlEmpezar.Add(s_Encontrados[i]);
        CalcularTramoLibre();
        m_Rb.position = Posicion(m_Pos);
    }

    /// <summary>
    /// Recorta el recorrido para que el bloque no llegue a nada que esté en el camino
    /// (mesas, personajes, paredes), aunque no tenga colisión. Se mide con lo que se ve.
    /// </summary>
    void CalcularTramoLibre()
    {
        float largo = recorrido.magnitude;
        if (largo < 0.01f) return;
        var obstaculos = new System.Collections.Generic.List<Bounds>();
        foreach (var r in FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
            if (r.transform.IsChildOf(transform)) continue;
            if (r.GetComponentInParent<ObstaculoMovil>() != null || r.GetComponentInParent<CollectiblePiece>(true) != null) continue;
            if (r.GetComponentInParent<ObstaculoTropiezo>() != null) continue; // el aserrín regado se puede pisar
            var raiz = r.transform.root;
            if (raiz.CompareTag("Player") || r.CompareTag("Player")) continue;
            obstaculos.Add(r.bounds);
        }
        float y = Centro(Posicion(m_Pos)).y;
        obstaculos.RemoveAll(b => b.max.y < y - Radio() * 0.5f || b.min.y > y + Radio() * 2f); // piso o cosas en lo alto

        // lo que ya toca donde empieza no cuenta (si no, el bloque no tendría por dónde moverse)
        obstaculos.RemoveAll(o => CajaEn(m_Pos).Intersects(o));
        float paso = 0.1f / largo, margen = 0.15f / largo;
        float t = m_Pos;
        while (t < 1f) { float sig = Mathf.Min(1f, t + paso); if (TocaAlguno(sig, obstaculos)) { t = Mathf.Max(m_Pos, t - margen); break; } t = sig; }
        m_Max = t;
        t = m_Pos;
        while (t > 0f) { float sig = Mathf.Max(0f, t - paso); if (TocaAlguno(sig, obstaculos)) { t = Mathf.Min(m_Pos, t + margen); break; } t = sig; }
        m_Min = t;
    }

    bool TocaAlguno(float t, System.Collections.Generic.List<Bounds> obstaculos)
    {
        var caja = CajaEn(t);
        foreach (var b in obstaculos) if (caja.Intersects(b)) return true;
        return false;
    }

    Bounds CajaEn(float t)
    {
        Vector3 c = Centro(Posicion(t));
        Vector3 eje = transform.TransformDirection(ejeDeGiro.sqrMagnitude > 0.0001f ? ejeDeGiro.normalized : Vector3.forward);
        eje.y = 0f; eje = eje.sqrMagnitude > 0.0001f ? eje.normalized : Vector3.forward;
        float h = Mathf.Max(0f, m_MitadLargo - Radio()), r = Radio();
        return new Bounds(c, new Vector3(Mathf.Abs(eje.x) * h * 2f + r * 2f, r * 2f, Mathf.Abs(eje.z) * h * 2f + r * 2f));
    }

    void FixedUpdate()
    {
        float largo = recorrido.magnitude;
        if (largo < 0.01f) return;
        if (m_Espera > 0f) { m_Espera -= Time.fixedDeltaTime; return; }

        // arranca y frena suave cerca de los extremos
        if (m_Max - m_Min < 0.001f) return; // no tiene por dónde rodar
        float cerca = Mathf.Min(m_Pos - m_Min, m_Max - m_Pos) * largo;
        float factor = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(cerca / 1.2f));
        float siguiente = Mathf.Clamp(m_Pos + m_Dir * velocidad * factor * Time.fixedDeltaTime / largo, m_Min, m_Max);

        Vector3 destino = Posicion(siguiente);
        if (rebotarConObstaculos && Bloqueado(destino))
        {
            m_Dir = -m_Dir;
            m_Espera = pausa * 0.5f;
            return;
        }

        float avance = (siguiente - m_Pos) * largo;
        m_Pos = siguiente;
        m_Rb.MovePosition(destino);
        if (giroPorMetro != 0f)
        {
            m_GiroAcumulado += avance * giroPorMetro;
            m_Rb.MoveRotation(m_RotInicio * Quaternion.AngleAxis(m_GiroAcumulado, ejeDeGiro));
        }

        if (m_Pos >= m_Max || m_Pos <= m_Min) { m_Dir = m_Pos >= m_Max ? -1f : 1f; m_Espera = pausa; }
    }

    Vector3 Posicion(float t)
    {
        Vector3 p = m_Inicio + recorrido * t;
        var ter = Terrain.activeTerrain;
        if (seguirTerreno && ter != null)
        {
            p.y = Mathf.Max(ter.SampleHeight(p) + ter.transform.position.y, PisoPlano(p, ter.transform.position.y - 1f)) + alturaSobreSuelo;
            // si en la escena lo pusiste más alto (por ejemplo encima de una plataforma), nunca baja de esa altura
            p.y = Mathf.Max(p.y, m_Inicio.y);
        }
        return p;
    }

    // pisos de color (plataformas planas encima del terreno): el bloque rueda por encima, no a través de ellos
    static List<Bounds> s_Pisos;
    static string s_PisosEscena;

    static float PisoPlano(Vector3 p, float minimo)
    {
        string escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        if (s_Pisos == null || s_PisosEscena != escena)
        {
            s_PisosEscena = escena;
            s_Pisos = new List<Bounds>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is SkinnedMeshRenderer) continue;
                var b = r.bounds;
                if (b.size.y < 0.3f && b.size.x > 3f && b.size.z > 3f && b.max.y < 1f) s_Pisos.Add(b);
            }
        }
        float y = minimo;
        foreach (var b in s_Pisos)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) y = Mathf.Max(y, b.max.y);
        return y;
    }

    float Radio() => Mathf.Max(0.2f, alturaSobreSuelo * 0.9f);
    Vector3 Centro(Vector3 pos) => pos + Vector3.up * (Radio() * 0.15f);

    /// <summary>Lo que toca el bloque (una cápsula a lo largo de su eje) si estuviera en esa posición.</summary>
    int Contactos(Vector3 pos)
    {
        Vector3 c = Centro(pos);
        Vector3 eje = transform.TransformDirection(ejeDeGiro.sqrMagnitude > 0.0001f ? ejeDeGiro.normalized : Vector3.forward);
        eje.y = 0f;
        if (eje.sqrMagnitude < 0.0001f) eje = Vector3.forward;
        eje.Normalize();
        float h = Mathf.Max(0f, m_MitadLargo - Radio());
        return Physics.OverlapCapsuleNonAlloc(c - eje * h, c + eje * h, Radio(), s_Encontrados, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>¿Hay algo sólido donde va a quedar? (no cuenta el piso ni lo que ya tocaba al empezar)</summary>
    bool Bloqueado(Vector3 destino)
    {
        Vector3 centro = Centro(destino);
        int n = Contactos(destino);
        for (int i = 0; i < n; i++)
        {
            var c = s_Encontrados[i];
            if (c == null || m_Propios.Contains(c) || m_YaTocabaAlEmpezar.Contains(c)) continue;
            if (c is TerrainCollider) continue;
            if (c.bounds.max.y < centro.y - Radio() * 0.5f) continue; // es piso o algo bajito
            if (c.CompareTag("Player")) Golpear(c);
            return true;
        }
        return false;
    }

    void OnCollisionEnter(Collision c) => Golpear(c.collider);
    void OnTriggerEnter(Collider c) => Golpear(c);

    void Golpear(Collider otro)
    {
        if (!otro.CompareTag("Player") || Time.time - m_UltimoGolpe < 1f) return;
        m_UltimoGolpe = Time.time;
        var rb = otro.attachedRigidbody;
        Vector3 donde = rb != null ? rb.position : otro.transform.position;
        if (rb != null)
        {
            Vector3 dir = rb.position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            rb.linearVelocity = dir.normalized * fuerzaEmpuje + Vector3.up * 2.5f;
        }
        // la pieza cae donde estaba el jugador al recibir el golpe
        if (GameManager.instance != null) GameManager.instance.SoltarPiezas(mensaje, donde);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? m_Inicio : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(a, a + recorrido);
        Gizmos.DrawWireSphere(a + recorrido, 0.3f);
    }
}
