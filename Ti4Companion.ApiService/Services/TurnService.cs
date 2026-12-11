using Ti4Companion.ApiService.Data;
using Ti4Companion.Shared;

namespace Ti4Companion.ApiService.Services;

/// <summary>
/// Initiative and turn-order logic. Initiative is the lowest strategy-card number a player holds,
/// unless their faction overrides it (the Naalu Collective always act first with initiative 0).
/// Passed players are skipped during the action phase.
/// </summary>
public static class TurnService
{
    public static int? GetInitiative(Player p, IReadOnlyDictionary<string, int?> factionOverrides)
    {
        if (!string.IsNullOrEmpty(p.FactionId)
            && factionOverrides.TryGetValue(p.FactionId, out var ov) && ov.HasValue)
        {
            return ov.Value;
        }

        if (p.StrategyCards.Count == 0)
        {
            return null;
        }

        return p.StrategyCards.Min(s => s.StrategyCardId);
    }

    /// <summary>The players still in the game — every ORDER (turns, picks, scoring, votes) runs over these.
    /// An eliminated player stays in <see cref="GameSession.Players"/> for the standings and the statistics.</summary>
    public static IEnumerable<Player> InGame(GameSession s) => s.Players.Where(p => !p.Eliminated);

    /// <summary>The next player still in the game clockwise (= to the left) of <paramref name="fromPlayerId"/>
    /// in seat order, skipping that player. "If the speaker becomes eliminated, the speaker token passes to the
    /// player to the speaker's left."</summary>
    public static Guid? NextSeatAfter(GameSession s, Guid fromPlayerId)
    {
        var seated = s.Players.OrderBy(p => p.SeatOrder).ToList();
        var idx = seated.FindIndex(p => p.Id == fromPlayerId);
        for (var i = 1; i <= seated.Count; i++)
        {
            var c = seated[((idx < 0 ? 0 : idx) + i) % seated.Count];
            if (c.Id != fromPlayerId && !c.Eliminated) return c.Id;
        }
        return null;
    }

    /// <summary>Players ordered by initiative; those without a card sort last (by seat).</summary>
    public static List<Player> InitiativeOrder(IEnumerable<Player> players, IReadOnlyDictionary<string, int?> overrides)
        => players
            .OrderBy(p => GetInitiative(p, overrides) ?? int.MaxValue)
            .ThenBy(p => p.SeatOrder)
            .ToList();

    /// <summary>The first player to act in the action phase: lowest initiative that has not passed.</summary>
    public static Guid? FirstActive(GameSession s, IReadOnlyDictionary<string, int?> overrides)
        => InitiativeOrder(InGame(s), overrides).FirstOrDefault(p => !p.HasPassed)?.Id;

    /// <summary>The next player after the current active one (skipping passed players), wrapping around.</summary>
    public static Guid? NextActive(GameSession s, IReadOnlyDictionary<string, int?> overrides)
        => Step(s, overrides, +1);

    /// <summary>The previous player before the current active one (for undoing a misclick).</summary>
    public static Guid? PreviousActive(GameSession s, IReadOnlyDictionary<string, int?> overrides)
        => Step(s, overrides, -1);

    /// <summary>The next non-passed player after a given player in initiative order (used when that player passes).</summary>
    public static Guid? NextActiveAfter(GameSession s, IReadOnlyDictionary<string, int?> overrides, Guid fromPlayerId)
    {
        var order = InitiativeOrder(s.Players, overrides);
        if (order.Count == 0) return null;
        var idx = order.FindIndex(p => p.Id == fromPlayerId);
        if (idx < 0) return order.FirstOrDefault(p => !p.HasPassed && !p.Eliminated)?.Id;
        for (var i = 1; i <= order.Count; i++)
        {
            var c = order[(idx + i) % order.Count];
            if (c.Id != fromPlayerId && !c.HasPassed && !c.Eliminated) return c.Id;
        }
        return null;
    }

    /// <summary>
    /// Status phase: whose turn it is to score, in initiative order — the first player who hasn't marked
    /// themselves done. Null once everyone is through. Scoring used to be simultaneous, which made it
    /// impossible to see who still owed a decision.
    /// </summary>
    public static Guid? CurrentScorer(GameSession s, IReadOnlyDictionary<string, int?> overrides)
        => InitiativeOrder(InGame(s), overrides).FirstOrDefault(p => !p.StatusDone)?.Id;

    /// <summary>Players in pick/agenda order: starting with the speaker, then clockwise by seat.</summary>
    public static List<Player> SeatOrderFromSpeaker(GameSession s)
    {
        var seated = InGame(s).OrderBy(p => p.SeatOrder).ToList();
        if (seated.Count == 0) return seated;
        var start = s.SpeakerPlayerId is Guid sp ? seated.FindIndex(p => p.Id == sp) : 0;
        if (start < 0) start = 0;
        return Enumerable.Range(0, seated.Count).Select(i => seated[(start + i) % seated.Count]).ToList();
    }

    /// <summary>
    /// Whose turn it is to pick a strategy card: speaker first, then clockwise, one card per pass
    /// (so with 2 cards everyone takes their first before the speaker takes a second). Null once full.
    /// <para>
    /// Derived from WHO HOLDS WHAT, not from how many cards have been taken in total. The count-based version
    /// (<c>order[taken % count]</c>) was right until a card came back: with everybody served, a player
    /// returning their card handed the pick to whoever happened to sit at that index — usually the player who
    /// picked last — instead of back to them. Looking for the first player short of a card in this pass has no
    /// such hole, and behaves identically while the picking runs forward.
    /// </para></summary>
    public static Guid? CurrentPicker(GameSession s, int maxCards)
    {
        var order = SeatOrderFromSpeaker(s);
        if (order.Count == 0) return null;
        // Nothing left to take — a five-player table playing "two each" runs out at eight, and pointing at a
        // player who cannot pick is how the strategy phase looked stuck.
        if (order.Sum(p => p.StrategyCards.Count) >= GameRules.StrategyCardCount) return null;
        for (var pass = 0; pass < maxCards; pass++)
        {
            var next = order.FirstOrDefault(p => p.StrategyCards.Count <= pass);
            if (next is not null) return next.Id;
        }
        return null;
    }

    private static Guid? Step(GameSession s, IReadOnlyDictionary<string, int?> overrides, int dir)
    {
        var order = InitiativeOrder(InGame(s), overrides).Where(p => !p.HasPassed).ToList();
        if (order.Count == 0)
        {
            return null;
        }

        if (s.ActivePlayerId is null)
        {
            return order[0].Id;
        }

        var idx = order.FindIndex(p => p.Id == s.ActivePlayerId);
        if (idx < 0)
        {
            return order[0].Id;
        }

        return order[((idx + dir) % order.Count + order.Count) % order.Count].Id;
    }
}
