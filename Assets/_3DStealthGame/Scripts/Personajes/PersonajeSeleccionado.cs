using UnityEngine;

/// <summary>
/// Guarda qué personaje eligió el jugador (0 = Aj, 1 = Michelle) para que todas las escenas lo usen.
/// </summary>
public static class PersonajeSeleccionado
{
    const string Clave = "PersonajeSeleccionado";
    public static readonly string[] Nombres = { "Aj", "Michelle" };

    public static int Indice
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Clave, 0), 0, Nombres.Length - 1);
        set { PlayerPrefs.SetInt(Clave, Mathf.Clamp(value, 0, Nombres.Length - 1)); PlayerPrefs.Save(); }
    }

    public static string Nombre => Nombres[Indice];
}
