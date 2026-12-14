using UnityEngine;

/// <summary>
/// Stores which character the player chose (0 = Aj, 1 = Michelle) so every scene can use it.
/// </summary>
public static class SelectedCharacter
{
    const string Key = "PersonajeSeleccionado"; // saved key name kept so existing saves still work
    public static readonly string[] Names = { "Aj", "Michelle" };

    public static int Index
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Names.Length - 1);
        set { PlayerPrefs.SetInt(Key, Mathf.Clamp(value, 0, Names.Length - 1)); PlayerPrefs.Save(); }
    }

    public static string Name => Names[Index];
}
