using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

/// <summary>
/// Selection screen: each button calls Choose(index) and then the map loads.
/// The previews spin slowly and the one of the character under the mouse grows a little.
/// </summary>
public class CharacterSelectionUI : MonoBehaviour
{
    [FormerlySerializedAs("escenaMapa")] [SerializeField] string mapScene = "mapa";
    [Tooltip("Scene the back arrow returns to.")]
    [FormerlySerializedAs("escenaAnterior")] [SerializeField] string previousScene = "VideoIntro";
    [Tooltip("3D preview models, in the same order as the characters (0 = Aj, 1 = Michelle).")]
    [FormerlySerializedAs("vistasPrevias")] [SerializeField] Transform[] previews;
    [FormerlySerializedAs("velocidadGiro")] [SerializeField] float spinSpeed = 25f;

    int m_Highlighted = -1;
    Vector3[] m_Scales;

    void Start()
    {
        if (previews == null) previews = new Transform[0];
        m_Scales = new Vector3[previews.Length];
        for (int i = 0; i < previews.Length; i++) if (previews[i]) m_Scales[i] = previews[i].localScale;
    }

    void Update()
    {
        for (int i = 0; i < previews.Length; i++)
        {
            var t = previews[i];
            if (t == null) continue;
            if (i == m_Highlighted) t.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            else t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0f, 180f, 0f), 90f * Time.deltaTime);
            t.localScale = Vector3.Lerp(t.localScale, m_Scales[i] * (i == m_Highlighted ? 1.1f : 1f), 10f * Time.deltaTime);
        }
    }

    /// <summary>For the "mouse over" events of each button.</summary>
    public void Highlight(int index) => m_Highlighted = index;
    public void ClearHighlight() => m_Highlighted = -1;

    /// <summary>Back arrow: returns to the previous scene.</summary>
    public void GoBack()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(previousScene);
    }

    public void Choose(int index)
    {
        SelectedCharacter.Index = index;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mapScene);
    }
}
