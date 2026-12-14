using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Map sectors the player has already visited. Kept when going to a mini-game and back to the map
/// (lasts while the game is open).
/// </summary>
public static class MapTour
{
    static readonly List<string> s_Visited = new List<string>();

    public static IReadOnlyList<string> Visited => s_Visited;

    public static bool WasVisited(string sector) => s_Visited.Contains(sector);

    static readonly List<string> s_Learned = new List<string>();

    /// <summary>Sectors whose video was watched to the end: their information is kept for the final summary.</summary>
    public static IReadOnlyList<string> Learned => s_Learned;
    public static bool WasLearned(string sector) => s_Learned.Contains(sector);
    public static void MarkLearned(string sector)
    {
        if (!string.IsNullOrEmpty(sector) && !s_Learned.Contains(sector)) s_Learned.Add(sector);
    }

    /// <summary>The final window with the tour information has already been shown.</summary>
    public static bool FinalSummaryShown;

    /// <summary>Marks the sector as visited. Returns true the first time.</summary>
    public static bool Register(string sector)
    {
        if (string.IsNullOrEmpty(sector) || s_Visited.Contains(sector)) return false;
        s_Visited.Add(sector);
        return true;
    }

    /// <summary>The Ghost of Oblivion has already introduced itself in this tour.</summary>
    public static bool GhostIntroduced;
    /// <summary>Ghost appearances that already happened (by number of visited sectors).</summary>
    public static readonly HashSet<int> GhostAppearances = new HashSet<int>();

    /// <summary>Where the character was the last time it reached a map point.</summary>
    public static bool HasPosition { get; private set; }
    public static Vector3 LastPosition { get; private set; }
    public static Quaternion LastRotation { get; private set; } = Quaternion.identity;

    /// <summary>
    /// Set to true when leaving the map for a mini-game: on return, the character appears
    /// at the point where it was and not at the start of the map.
    /// </summary>
    public static bool ReturnToLastPoint;

    public static void SavePosition(Vector3 position, Quaternion rotation)
    {
        LastPosition = position;
        LastRotation = rotation;
        HasPosition = true;
    }

    public static void Reset()
    {
        HasPosition = false;
        s_Learned.Clear();
        FinalSummaryShown = false;
        ReturnToLastPoint = false;
        s_Visited.Clear();
        GhostIntroduced = false;
        GhostAppearances.Clear();
        MapWelcome.Reset();
    }
}
