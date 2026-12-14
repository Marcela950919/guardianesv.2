using UnityEngine;

/// <summary>
/// Año Viejo piece: when touched, the player carries it on their head
/// until taking it to the delivery point (one piece at a time).
/// </summary>
public class CollectiblePiece : MonoBehaviour
{
    private void OnTriggerEnter(Collider other) => TryPickUp(other);

    // If the player arrived with their hands full and stays on top, it is picked up as soon as they are free.
    private void OnTriggerStay(Collider other) => TryPickUp(other);

    private void TryPickUp(Collider other)
    {
        if (!other.CompareTag("Player") || GameManager.instance == null) return;
        GameManager.instance.PickUpPiece(gameObject);
    }
}
