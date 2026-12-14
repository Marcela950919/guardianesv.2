using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Still zone that makes the player trip (mud puddle, campfire, poisonous mushrooms...).
/// If the player enters while carrying a piece, the piece is dropped and goes back to its place.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TripObstacle : MonoBehaviour
{
    [FormerlySerializedAs("mensaje")] [TextArea] public string message = "¡Tropezaste! La pieza volvió a su lugar";
    [FormerlySerializedAs("fuerzaEmpuje")] public float pushForce = 5f;
    float m_LastHit = -10f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time - m_LastHit < 1f) return;
        m_LastHit = Time.time;
        // it only bothers the player when carrying something: without a piece they can pass
        // the piece falls outside the patch (where the player came in), so it can be picked up without slipping again
        Vector3 towardsPlayer = other.transform.position - transform.position; towardsPlayer.y = 0f;
        if (towardsPlayer.sqrMagnitude < 0.01f) towardsPlayer = Vector3.forward;
        float radius = 1.5f;
        if (TryGetComponent<SphereCollider>(out var sphere)) radius = sphere.radius * transform.lossyScale.x;
        Vector3 where = transform.position + towardsPlayer.normalized * (radius + 1.2f);
        if (GameManager.instance == null || !GameManager.instance.DropPieces(message, where)) return;
        var rb = other.attachedRigidbody;
        if (rb != null)
        {
            Vector3 dir = rb.position - transform.position; dir.y = 0f;
            rb.linearVelocity = dir.normalized * pushForce + Vector3.up * 2f;
        }
    }
}
