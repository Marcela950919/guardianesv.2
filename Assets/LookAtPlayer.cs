using UnityEngine;
using UnityEngine.Serialization;

/// <summary>The characters of the Año Viejo game turn to face forward: towards the camera, and towards the player when they come close.</summary>
public class LookAtPlayer : MonoBehaviour
{
    [FormerlySerializedAs("distanciaParaMirar")] public float lookDistance = 12f;
    [FormerlySerializedAs("velocidadGiro")] public float turnSpeed = 240f; // degrees per second

    Transform m_Model, m_Player;

    void Start()
    {
        m_Model = transform.Find("Modelo 3D");
        var p = GameObject.FindWithTag("Player");
        if (p != null) m_Player = p.transform;
        Turn(TowardsCamera(), 360f); // at once, facing the camera
    }

    void LateUpdate()
    {
        if (m_Player == null) return;
        Vector3 d = m_Player.position - transform.position; d.y = 0f;
        Vector3 target = d.magnitude < lookDistance ? d : TowardsCamera();
        Turn(target, turnSpeed * Time.unscaledDeltaTime);
    }

    Vector3 TowardsCamera()
    {
        var cam = Camera.main;
        Vector3 v = cam != null ? -cam.transform.forward : Vector3.back;
        v.y = 0f;
        return v;
    }

    // the Meshy models of this game face their -Y axis (they come lying down in the file)
    Vector3 Front()
    {
        Vector3 f = m_Model != null ? m_Model.TransformDirection(Vector3.down) : transform.forward;
        if (Mathf.Abs(f.y) > 0.7f) f = transform.forward; // in case a model comes another way
        f.y = 0f;
        return f;
    }

    void Turn(Vector3 towards, float maxDegrees)
    {
        if (towards.sqrMagnitude < 0.01f) return;
        Vector3 f = Front();
        if (f.sqrMagnitude < 0.0001f) return;
        float angle = Vector3.SignedAngle(f, towards, Vector3.up);
        transform.Rotate(Vector3.up, Mathf.Clamp(angle, -maxDegrees, maxDegrees), Space.World);
    }
}
