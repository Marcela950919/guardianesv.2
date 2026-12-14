using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes the playable character bigger at runtime (the saved scene is not changed).
/// Only the visible models (Aj, Michelle...) grow; the collider stays the same, so the character
/// still fits through the same places. After growing, the feet are put back on the floor.
/// Used by the Año Viejo game (OldYearIntroTour) and the Queen game (QueenLevelPlayerSize).
/// </summary>
public static class PlayerScaler
{
    public static IEnumerator Enlarge(float factor)
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null || Mathf.Approximately(factor, 1f)) yield break;

        // the floor under the player
        float floor = float.MinValue;
        foreach (var h in Physics.RaycastAll(player.transform.position + Vector3.up * 3f, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
            if (!h.collider.transform.IsChildOf(player.transform) && h.point.y > floor) floor = h.point.y;

        // the character models (Aj, Michelle...) are direct children of the player with an animated model inside
        var models = new List<Transform>();
        foreach (Transform child in player.transform)
        {
            if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue;
            child.localScale *= factor;
            foreach (var smr in child.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true; // exact size of the pose
            models.Add(child);
        }
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null && gm.carryPoint != null) gm.carryPoint.localPosition *= factor; // pieces go above the tallest head
        // a bigger character takes longer steps: the animation plays slower so the feet do not slide
        var movement = player.GetComponent<PlayerMovement>();
        if (movement != null && movement.naturalAnimationSpeed > 0f) movement.naturalAnimationSpeed *= factor;
        if (floor == float.MinValue) yield break;

        // two frames later (already drawn with the new size): feet right on the floor
        yield return null; yield return null;
        foreach (var child in models)
        {
            if (!child.gameObject.activeInHierarchy) continue;
            float feet = float.MaxValue;
            foreach (var smr in child.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (smr.enabled) feet = Mathf.Min(feet, smr.bounds.min.y);
            if (feet < float.MaxValue) child.position += Vector3.up * (floor + 0.02f - feet);
        }

        // the carried pieces go above the head (not inside it)
        yield return null;
        if (gm != null && gm.carryPoint != null)
        {
            float head = float.MinValue;
            foreach (var child in models)
            {
                if (!child.gameObject.activeInHierarchy) continue;
                foreach (var smr in child.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (smr.enabled) head = Mathf.Max(head, smr.bounds.max.y);
            }
            if (head > float.MinValue)
            {
                var cp = gm.carryPoint;
                cp.position = new Vector3(cp.position.x, head + 0.6f, cp.position.z);
            }
        }
    }
}
