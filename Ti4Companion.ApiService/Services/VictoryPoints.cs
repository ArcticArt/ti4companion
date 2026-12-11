using Ti4Companion.ApiService.Data;

namespace Ti4Companion.ApiService.Services;

/// <summary>
/// Victory points per player, in ONE place: the DTO the table sees (<c>Mapping</c>) and the permanent summary
/// (<see cref="SessionSummaryService"/>) both read this, so the wall, the phones and the archived match cannot
/// come out with different totals.
/// <para>
/// A total is the printed points of every public objective the player scored (or the hand-typed points of a
/// hand-added one) plus <see cref="Player.VictoryPointAdjustment"/> — the +1 / −1 the table gave by hand, with
/// no reason attached. Never below zero: taking a score back can lower the objective part after a −1 was
/// given, and a negative score is not a thing in the game. The objective points come from the startup cache
/// <see cref="ObjectivePoints"/>, because the printed values live in the master DB.
/// </para></summary>
public static class VictoryPoints
{
    public static Dictionary<Guid, int> PerPlayer(GameSession session)
    {
        var result = session.Players.ToDictionary(p => p.Id, p => p.VictoryPointAdjustment);
        foreach (var o in session.Objectives)
        {
            var value = o.CustomPoints
                ?? (ObjectivePoints.Points.TryGetValue(o.ObjectiveId, out var p) ? p : 0);
            foreach (var score in o.Scores)
                if (result.ContainsKey(score.PlayerId)) result[score.PlayerId] += value;
        }
        foreach (var id in result.Keys.ToList())
            if (result[id] < 0) result[id] = 0;
        return result;
    }
}
