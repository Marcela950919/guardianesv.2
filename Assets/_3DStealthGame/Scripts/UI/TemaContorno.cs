using TMPro;
using UnityEngine;

/// <summary>
/// Pone el contorno oscuro a un texto cuando aparece en pantalla.
/// (TextMesh Pro no deja ponérselo mientras el texto está oculto.) Lo agrega TemaGuardianes.
/// </summary>
public class TemaContorno : MonoBehaviour
{
    public float grosor = 0.18f;

    void OnEnable()
    {
        var t = GetComponent<TMP_Text>();
        if (t != null && t.fontSharedMaterial != null)
        {
            t.outlineWidth = grosor;
            t.outlineColor = (Color32)TemaGuardianes.Berenjena;
        }
        Destroy(this);
    }
}
