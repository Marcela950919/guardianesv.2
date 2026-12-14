using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Al cargar la escena activa solo el personaje elegido en la selección y le pasa el control.
/// Va en cada escena jugable (mapa, Guardianes_reina, Juegoviejo).
/// </summary>
[DefaultExecutionOrder(-1000)]
public class AplicarPersonaje : MonoBehaviour
{
    [Tooltip("Un objeto por personaje, en orden: 0 = Aj, 1 = Michelle.")]
    [SerializeField] GameObject[] personajes;

    [Tooltip("Pone al personaje elegido en la posición y giro del primero (útil si cada uno es un jugador completo).")]
    [SerializeField] bool usarPosicionDelPrimero;

    [Header("Qué actualizar con el personaje elegido (opcional)")]
    [SerializeField] CinemachineCamera[] camarasQueLoSiguen;
    [SerializeField] CameraFollow[] seguidoresDeCamara;
    [Tooltip("En el mapa: el navegador de AJ usa el Animator del personaje elegido.")]
    [SerializeField] AjMapNavigator navegadorMapa;

    void Awake()
    {
        if (personajes == null || personajes.Length == 0) return;
        int indice = Mathf.Clamp(PersonajeSeleccionado.Indice, 0, personajes.Length - 1);
        var elegido = personajes[indice];
        if (elegido == null) return;

        if (usarPosicionDelPrimero && personajes[0] != null && indice != 0)
            elegido.transform.SetPositionAndRotation(personajes[0].transform.position, personajes[0].transform.rotation);

        for (int i = 0; i < personajes.Length; i++)
            if (personajes[i] != null) personajes[i].SetActive(i == indice);

        var t = elegido.transform;
        foreach (var cam in camarasQueLoSiguen)
            if (cam != null) { cam.Follow = t; cam.LookAt = t; }
        foreach (var seguidor in seguidoresDeCamara)
            if (seguidor != null) seguidor.target = t;
        if (navegadorMapa != null) navegadorMapa.SetAnimator(elegido.GetComponentInChildren<Animator>(true));
    }
}
