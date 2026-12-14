using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>The finished crown grows in front of the camera and keeps spinning.</summary>
public class FinalCrown : MonoBehaviour
{
    [FormerlySerializedAs("camaraObjetivo")] public Transform targetCamera;
    [FormerlySerializedAs("distanciaFrenteCamara")] public Vector3 offsetFromCamera = new Vector3(0f, -0.1f, 2.0f);
    [FormerlySerializedAs("duracionCrecimiento")] public float growDuration = 0.8f;
    [FormerlySerializedAs("tamanoFinal")] public Vector3 finalSize = new Vector3(2.5f, 2.5f, 2.5f);
    [FormerlySerializedAs("velocidadGiro")] public float spinSpeed = 45f;

    private void OnEnable()
    {
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }

        transform.localScale = Vector3.zero;
        StartCoroutine(GrowIn());
    }

    private IEnumerator GrowIn()
    {
        float time = 0f;

        while (time < growDuration)
        {
            time += Time.deltaTime;
            float progress = Mathf.Clamp01(time / growDuration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);

            if (targetCamera != null)
            {
                transform.position = targetCamera.TransformPoint(offsetFromCamera);
                transform.rotation = targetCamera.rotation * Quaternion.Euler(0f, time * spinSpeed, 0f);
            }

            transform.localScale = Vector3.LerpUnclamped(Vector3.zero, finalSize, eased);
            yield return null;
        }

        while (true)
        {
            if (targetCamera != null)
            {
                transform.position = targetCamera.TransformPoint(offsetFromCamera);
                transform.Rotate(Vector3.up * spinSpeed * Time.deltaTime, Space.Self);
            }
            yield return null;
        }
    }
}
