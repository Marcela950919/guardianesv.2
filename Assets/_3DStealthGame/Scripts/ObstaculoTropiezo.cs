using UnityEngine;

/// <summary>
/// Zona quieta que hace tropezar al jugador (charco de barro, fogata, hongos venenosos...).
/// Si entra llevando una pieza, la suelta y la pieza vuelve a su lugar.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ObstaculoTropiezo : MonoBehaviour
{
    [TextArea] public string mensaje = "¡Tropezaste! La pieza volvió a su lugar";
    public float fuerzaEmpuje = 5f;
    float m_UltimoGolpe = -10f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider otro)
    {
        if (!otro.CompareTag("Player") || Time.time - m_UltimoGolpe < 1f) return;
        m_UltimoGolpe = Time.time;
        // solo molesta si lleva algo: sin pieza puede pasar
        // la pieza cae fuera de la mancha (por donde entró el jugador), para poder recogerla sin volver a resbalar
        Vector3 haciaJugador = otro.transform.position - transform.position; haciaJugador.y = 0f;
        if (haciaJugador.sqrMagnitude < 0.01f) haciaJugador = Vector3.forward;
        float radio = 1.5f;
        if (TryGetComponent<SphereCollider>(out var esfera)) radio = esfera.radius * transform.lossyScale.x;
        Vector3 donde = transform.position + haciaJugador.normalized * (radio + 1.2f);
        if (GameManager.instance == null || !GameManager.instance.SoltarPiezas(mensaje, donde)) return;
        var rb = otro.attachedRigidbody;
        if (rb != null)
        {
            Vector3 dir = rb.position - transform.position; dir.y = 0f;
            rb.linearVelocity = dir.normalized * fuerzaEmpuje + Vector3.up * 2f;
        }
    }
}
