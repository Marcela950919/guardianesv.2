using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Costal del minijuego del Año Viejo Bailarín: se ve vacío, medio lleno o lleno según la barra de aserrín.
/// Cuando aparece la pieza de recompensa (el costal lleno para llevar), este costal se esconde.
/// </summary>
public class CostalPorEstados : MonoBehaviour
{
    [Tooltip("La barra de aserrín del minijuego (BarraAserrin).")]
    public Slider barra;
    [Tooltip("Los estados en orden: vacío, medio lleno, lleno.")]
    public GameObject[] estados;
    [Tooltip("La pieza que aparece al terminar el minijuego. Al aparecer, este costal se esconde.")]
    public GameObject piezaRecompensa;
    [Tooltip("A partir de qué parte de la barra se ve medio lleno.")]
    [Range(0.05f, 0.95f)] public float desdeMedio = 0.5f;
    [Min(0.05f)] public float duracionRebote = 0.35f;

    Vector3[] m_Escalas;
    int m_Actual = -1;
    bool m_Termino;

    void Start()
    {
        m_Escalas = new Vector3[estados.Length];
        for (int i = 0; i < estados.Length; i++)
            if (estados[i] != null) m_Escalas[i] = estados[i].transform.localScale;
        Mostrar(0, false);
    }

    void Update()
    {
        if (m_Termino) return;

        if (piezaRecompensa != null && piezaRecompensa.activeInHierarchy)
        {
            m_Termino = true; // el costal lleno ya es la pieza para llevar
            foreach (var e in estados) if (e != null) e.SetActive(false);
            return;
        }

        if (barra == null || !barra.gameObject.activeInHierarchy) return;
        float v = barra.normalizedValue;
        int i = v >= 0.999f ? 2 : (v >= desdeMedio ? 1 : 0);
        i = Mathf.Min(i, estados.Length - 1);
        if (i != m_Actual) Mostrar(i, true);
    }

    void Mostrar(int i, bool rebote)
    {
        if (estados == null || estados.Length == 0) return;
        m_Actual = i;
        for (int k = 0; k < estados.Length; k++)
            if (estados[k] != null) estados[k].SetActive(k == i);
        if (rebote && estados[i] != null) StartCoroutine(Rebote(estados[i].transform, m_Escalas[i]));
    }

    IEnumerator Rebote(Transform t, Vector3 escala)
    {
        for (float k = 0f; k < 1f; k += Time.deltaTime / duracionRebote)
        {
            // se estira hacia arriba y se asienta, como si le cayera aserrín encima
            float s = Mathf.Sin(k * Mathf.PI) * 0.25f * (1f - k);
            t.localScale = Vector3.Scale(escala, new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f));
            yield return null;
        }
        t.localScale = escala;
    }
}
