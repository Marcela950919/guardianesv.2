using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sectores del mapa que el jugador ya visitó. Se conserva al ir a un minijuego y volver al mapa
/// (dura mientras el juego esté abierto).
/// </summary>
public static class RecorridoMapa
{
    static readonly List<string> s_Visitados = new List<string>();

    public static IReadOnlyList<string> Visitados => s_Visitados;

    public static bool Visitado(string sector) => s_Visitados.Contains(sector);

    static readonly List<string> s_Aprendidos = new List<string>();

    /// <summary>Sectores cuyo video se vio completo: su información queda guardada para el resumen final.</summary>
    public static IReadOnlyList<string> Aprendidos => s_Aprendidos;
    public static bool Aprendido(string sector) => s_Aprendidos.Contains(sector);
    public static void MarcarAprendido(string sector)
    {
        if (!string.IsNullOrEmpty(sector) && !s_Aprendidos.Contains(sector)) s_Aprendidos.Add(sector);
    }

    /// <summary>Ya salió la ventana final con la información del recorrido.</summary>
    public static bool ResumenFinalMostrado;

    /// <summary>Marca el sector como visitado. Devuelve true si es la primera vez.</summary>
    public static bool Registrar(string sector)
    {
        if (string.IsNullOrEmpty(sector) || s_Visitados.Contains(sector)) return false;
        s_Visitados.Add(sector);
        return true;
    }

    /// <summary>El Fantasma del Olvido ya se presentó en este recorrido.</summary>
    public static bool FantasmaPresentado;
    /// <summary>Apariciones del fantasma que ya ocurrieron (por número de sectores visitados).</summary>
    public static readonly HashSet<int> AparicionesFantasma = new HashSet<int>();

    /// <summary>Dónde quedó el personaje la última vez que llegó a un punto del mapa.</summary>
    public static bool HayPosicion { get; private set; }
    public static Vector3 UltimaPosicion { get; private set; }
    public static Quaternion UltimaRotacion { get; private set; } = Quaternion.identity;

    /// <summary>
    /// Se pone en true al salir del mapa hacia un minijuego: al volver, el personaje aparece
    /// en el punto donde estaba y no al inicio del mapa.
    /// </summary>
    public static bool VolverAlUltimoPunto;

    public static void GuardarPosicion(Vector3 posicion, Quaternion rotacion)
    {
        UltimaPosicion = posicion;
        UltimaRotacion = rotacion;
        HayPosicion = true;
    }

    public static void Reiniciar()
    {
        HayPosicion = false;
        s_Aprendidos.Clear();
        ResumenFinalMostrado = false;
        VolverAlUltimoPunto = false;
        s_Visitados.Clear();
        FantasmaPresentado = false;
        AparicionesFantasma.Clear();
        BienvenidaMapa.Reiniciar();
    }
}
