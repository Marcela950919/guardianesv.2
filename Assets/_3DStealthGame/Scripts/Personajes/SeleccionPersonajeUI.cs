using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pantalla de selección: cada botón llama a Elegir(índice) y luego se carga el mapa.
/// Las vistas previas giran despacio y la del personaje bajo el mouse se agranda un poco.
/// </summary>
public class SeleccionPersonajeUI : MonoBehaviour
{
    [SerializeField] string escenaMapa = "mapa";
    [Tooltip("Escena a la que regresa la flecha de volver.")]
    [SerializeField] string escenaAnterior = "VideoIntro";
    [Tooltip("Modelos 3D de vista previa, en el mismo orden que los personajes (0 = Aj, 1 = Michelle).")]
    [SerializeField] Transform[] vistasPrevias;
    [SerializeField] float velocidadGiro = 25f;

    int m_Resaltado = -1;
    Vector3[] m_Escalas;

    void Start()
    {
        if (vistasPrevias == null) vistasPrevias = new Transform[0];
        m_Escalas = new Vector3[vistasPrevias.Length];
        for (int i = 0; i < vistasPrevias.Length; i++) if (vistasPrevias[i]) m_Escalas[i] = vistasPrevias[i].localScale;
    }

    void Update()
    {
        for (int i = 0; i < vistasPrevias.Length; i++)
        {
            var t = vistasPrevias[i];
            if (t == null) continue;
            if (i == m_Resaltado) t.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);
            else t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0f, 180f, 0f), 90f * Time.deltaTime);
            t.localScale = Vector3.Lerp(t.localScale, m_Escalas[i] * (i == m_Resaltado ? 1.1f : 1f), 10f * Time.deltaTime);
        }
    }

    /// <summary>Para los eventos de "pasar el mouse" de cada botón.</summary>
    public void Resaltar(int indice) => m_Resaltado = indice;
    public void QuitarResaltado() => m_Resaltado = -1;

    /// <summary>Flecha de volver: regresa a la escena anterior.</summary>
    public void Volver()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaAnterior);
    }

    public void Elegir(int indice)
    {
        PersonajeSeleccionado.Indice = indice;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaMapa);
    }
}
