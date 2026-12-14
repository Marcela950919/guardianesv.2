using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Sack of the Año Viejo Bailarín mini-game: it looks empty, half full or full according to the sawdust bar.
/// When the reward piece appears (the full sack to carry), this sack hides.
/// </summary>
public class SackStages : MonoBehaviour
{
    [Tooltip("The sawdust bar of the mini-game (BarraAserrin).")]
    [FormerlySerializedAs("barra")] public Slider bar;
    [Tooltip("The stages in order: empty, half full, full.")]
    [FormerlySerializedAs("estados")] public GameObject[] stages;
    [Tooltip("The piece that appears when the mini-game ends. When it appears, this sack hides.")]
    [FormerlySerializedAs("piezaRecompensa")] public GameObject rewardPiece;
    [Tooltip("From which part of the bar it looks half full.")]
    [FormerlySerializedAs("desdeMedio")] [Range(0.05f, 0.95f)] public float halfFrom = 0.5f;
    [FormerlySerializedAs("duracionRebote")] [Min(0.05f)] public float bounceDuration = 0.35f;

    Vector3[] m_Scales;
    int m_Current = -1;
    bool m_Finished;

    void Start()
    {
        m_Scales = new Vector3[stages.Length];
        for (int i = 0; i < stages.Length; i++)
            if (stages[i] != null) m_Scales[i] = stages[i].transform.localScale;
        Show(0, false);
    }

    void Update()
    {
        if (m_Finished) return;

        if (rewardPiece != null && rewardPiece.activeInHierarchy)
        {
            m_Finished = true; // the full sack is now the piece to carry
            foreach (var s in stages) if (s != null) s.SetActive(false);
            return;
        }

        if (bar == null || !bar.gameObject.activeInHierarchy) return;
        float v = bar.normalizedValue;
        int i = v >= 0.999f ? 2 : (v >= halfFrom ? 1 : 0);
        i = Mathf.Min(i, stages.Length - 1);
        if (i != m_Current) Show(i, true);
    }

    void Show(int i, bool bounce)
    {
        if (stages == null || stages.Length == 0) return;
        m_Current = i;
        for (int k = 0; k < stages.Length; k++)
            if (stages[k] != null) stages[k].SetActive(k == i);
        if (bounce && stages[i] != null) StartCoroutine(Bounce(stages[i].transform, m_Scales[i]));
    }

    IEnumerator Bounce(Transform t, Vector3 scale)
    {
        for (float k = 0f; k < 1f; k += Time.deltaTime / bounceDuration)
        {
            // it stretches up and settles, as if sawdust fell on it
            float s = Mathf.Sin(k * Mathf.PI) * 0.25f * (1f - k);
            t.localScale = Vector3.Scale(scale, new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f));
            yield return null;
        }
        t.localScale = scale;
    }
}
