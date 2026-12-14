using UnityEngine;

/// <summary>
/// Pieza del Año Viejo: al tocarla, el jugador la carga sobre la cabeza
/// hasta llevarla al punto de entrega (una pieza a la vez).
/// </summary>
public class CollectiblePiece : MonoBehaviour
{
    private void OnTriggerEnter(Collider other) => Intentar(other);

    // Si llegó con las manos ocupadas y se queda encima, la recoge apenas quede libre.
    private void OnTriggerStay(Collider other) => Intentar(other);

    private void Intentar(Collider other)
    {
        if (!other.CompareTag("Player") || GameManager.instance == null) return;
        GameManager.instance.RecogerPieza(gameObject);
    }
}
