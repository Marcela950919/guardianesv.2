using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Adds the dark outline to a text when it appears on screen.
/// (TextMesh Pro does not allow it while the text is hidden.) Added by GuardianesTheme.
/// </summary>
public class ThemeOutline : MonoBehaviour
{
    [FormerlySerializedAs("grosor")] public float thickness = 0.18f;

    void OnEnable()
    {
        var t = GetComponent<TMP_Text>();
        if (t != null && t.fontSharedMaterial != null)
        {
            t.outlineWidth = thickness;
            t.outlineColor = (Color32)GuardianesTheme.Eggplant;
        }
        Destroy(this);
    }
}
