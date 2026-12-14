using UnityEngine;

/// <summary>Los personajes del juego del Año Viejo giran para quedar de frente: a la cámara, y al jugador cuando se acerca.</summary>
public class MirarAlJugador : MonoBehaviour
{
    public float distanciaParaMirar = 12f;
    public float velocidadGiro = 240f; // grados por segundo

    Transform m_Modelo, m_Jugador;

    void Start()
    {
        m_Modelo = transform.Find("Modelo 3D");
        var j = GameObject.FindWithTag("Player");
        if (j != null) m_Jugador = j.transform;
        Girar(HaciaCamara(), 360f); // de una vez, de frente a la cámara
    }

    void LateUpdate()
    {
        if (m_Jugador == null) return;
        Vector3 d = m_Jugador.position - transform.position; d.y = 0f;
        Vector3 objetivo = d.magnitude < distanciaParaMirar ? d : HaciaCamara();
        Girar(objetivo, velocidadGiro * Time.unscaledDeltaTime);
    }

    Vector3 HaciaCamara()
    {
        var cam = Camera.main;
        Vector3 v = cam != null ? -cam.transform.forward : Vector3.back;
        v.y = 0f;
        return v;
    }

    // los modelos de Meshy de este juego miran hacia su eje -Y (vienen acostados en el archivo)
    Vector3 Frente()
    {
        Vector3 f = m_Modelo != null ? m_Modelo.TransformDirection(Vector3.down) : transform.forward;
        if (Mathf.Abs(f.y) > 0.7f) f = transform.forward; // por si un modelo viene de otra forma
        f.y = 0f;
        return f;
    }

    void Girar(Vector3 hacia, float maxGrados)
    {
        if (hacia.sqrMagnitude < 0.01f) return;
        Vector3 f = Frente();
        if (f.sqrMagnitude < 0.0001f) return;
        float ang = Vector3.SignedAngle(f, hacia, Vector3.up);
        transform.Rotate(Vector3.up, Mathf.Clamp(ang, -maxGrados, maxGrados), Space.World);
    }
}
