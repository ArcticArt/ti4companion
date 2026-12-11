using Ti4Companion.Shared;

namespace Ti4Companion.ApiService.Data;

// ---------------------------------------------------------------------------
// Session / runtime state.
//
// Reference / game content (factions, strategy cards, objectives, technologies, agendas, planets,
// units, leaders, breakthroughs, faction abilities/starting units) now lives in its own master DB —
// see Data/Master/MasterEntities.cs + MasterDbContext. Session entities reference content only by its
// loose string logical id (slug / strategy-card number), never by foreign key.
// ---------------------------------------------------------------------------

public class GameSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JoinCode { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastActivityUtc { get; set; } = DateTimeOffset.UtcNow;
    public Language DefaultLanguage { get; set; } = Language.En;
    public Expansion ActiveExpansions { get; set; } = Expansion.Base;
    public int CurrentRound { get; set; } = 1;
    public GamePhase Phase { get; set; } = GamePhase.Setup;
    public Guid? SpeakerPlayerId { get; set; }
    public Guid? ActivePlayerId { get; set; }

    /// <summary>
    /// The turn that is running right now began because THIS player passed (null = it began some other way).
    /// It is what lets a pass be taken back properly (a bug report from 2026-09): a player who passed by mistake gets the
    /// turn back only while nothing has happened since — the next player has not played a strategy action, the
    /// host has not moved the turn on. Every other way a turn changes clears it. Kept as state rather than read
    /// back out of the match log, because two entries written in the same request can carry the same timestamp.
    /// </summary>
    public Guid? TurnHandedOverBy { get; set; }
    /// <summary>Strategy card whose action is currently being resolved (drives the display emphasis).</summary>
    public int? ActiveStrategyCardId { get; set; }
    /// <summary>Agenda currently up for a vote, or null.</summary>
    public string? CurrentAgendaId { get; set; }
    /// <summary>A FREE vote with no agenda card: the title the host typed (null = none running). Mutually
    /// exclusive with <see cref="CurrentAgendaId"/> — the whole agenda machinery (influence, hidden/open,
    /// locking, totals, tally, wall) keys off the elect kind, so a free vote only has to supply that plus a
    /// headline instead of an agenda.</summary>
    public string? CustomVoteTitle { get; set; }

    /// <summary>What the free vote elects. Null unless <see cref="CustomVoteTitle"/> is set.</summary>
    public ElectType? CustomVoteElect { get; set; }

    /// <summary>When false (default), a device may only edit its own player; when true, anyone may edit anyone.</summary>
    public bool AllowEditAllPlayers { get; set; }
    /// <summary>Inactivity window after which the auto-wipe worker may delete this session (0 = keep
    /// forever). Server-set only, from <c>Ti4:DefaultRetentionHours</c>. A <see cref="Paused"/> session
    /// gets the longer <c>Ti4:PausedRetentionHours</c> window instead — see SessionCleanupWorker.</summary>
    public int RetentionHours { get; set; } = 2160;
    public bool ShowTechOverview { get; set; }
    /// <summary>What the wall display currently shows (any player may switch it).</summary>
    public DisplayMode DisplayMode { get; set; } = DisplayMode.JoinQr;   // a fresh session opens on the QR: people are still joining
    /// <summary>When true, agenda votes are cast face-down and only revealed when the host flips them.</summary>
    public bool AgendaVotesHidden { get; set; }

    /// <summary>Intermediate step of a face-down vote: the totals are public but not who voted what.
    /// Only meaningful while <see cref="AgendaVotesHidden"/> is still true; reset with the vote.</summary>
    public bool AgendaTotalsRevealed { get; set; }
    /// <summary>Agenda phase: false while players enter their available influence and the host picks an
    /// agenda; true once the host has started the vote (influence then locks). Cleared on cancel / new
    /// agenda / next round.</summary>
    public bool VotingStarted { get; set; }

    /// <summary>Host paused the game: all mutations are rejected (except resume) and the paused interval is
    /// excluded from the statistics.</summary>
    public bool Paused { get; set; }

    /// <summary>Time budget per player per round in seconds, used by <see cref="TurnTimerMode.Countdown"/>.
    /// Purely informational — running out is signalled, never enforced. Kept even while the mode is
    /// something else, so switching back restores the budget the table had.</summary>
    public int TurnTimerSeconds { get; set; }

    /// <summary>What the turn clock shows: off, a countdown against <see cref="TurnTimerSeconds"/>, or a
    /// stopwatch with no limit. Before this existed, "a timer is running" meant <c>TurnTimerSeconds &gt; 0</c>;
    /// the migration set <see cref="TurnTimerMode.Countdown"/> wherever that held.</summary>
    public TurnTimerMode TurnTimerMode { get; set; }

    /// <summary>Show each player's victory points (public objectives + <see cref="PlayerPointEntry"/> rows)
    /// on the control views and the wall. A table option, on for new sessions.</summary>
    public bool TrackVictoryPoints { get; set; } = true;

    /// <summary>Points to win: 10 for the standard game, 14 for the long one. Only ever SIGNALLED — reaching it
    /// lights the player up, the app does not end anything.</summary>
    public int VictoryPointGoal { get; set; } = GameRules.DefaultVictoryPointGoal;

    /// <summary>Strategy cards per player per round: <c>0</c> (default) follows the printed rule, <c>1</c>
    /// or <c>2</c> pin it. See <see cref="GameRules.StrategyCardsPerPlayer"/>.</summary>
    public int StrategyCardsPerPlayer { get; set; }

    /// <summary>Which Red Tape variant is in play (<see cref="RedTapeVariant.None"/> = off). A taped
    /// objective carries a removable marker and cannot be scored.</summary>
    public RedTapeVariant RedTapeVariant { get; set; }

    /// <summary>Which strategy card carries the Red Tape ability. <b>Bureaucracy</b> replaces either
    /// Diplomacy (2) or Imperial (8) and the table decides which; <b>Lite</b> is always Diplomacy (it
    /// replaces no card, so there is nothing to choose). Settled by
    /// <see cref="GameRules.RedTapeCarrierCard"/> whenever the variant or the choice changes, so it can never
    /// disagree with the variant. 0 while no variant is set.</summary>
    public int RedTapeCardNumber { get; set; }

    /// <summary>Follow who is taking a strategy card's secondary ability, so each of them can stop their own
    /// clock (see the secondary round). Its own option rather than riding on the turn timer, but only
    /// offered while the timer is on — without a clock there is nothing for it to separate.</summary>
    public bool TrackSecondaryAbilities { get; set; }

    /// <summary>The round in which Red Tape Lite's random removal was ANSWERED (0 = never) — confirmed or
    /// declined, either way it is settled for that round. It is due once per round at most, and this is what
    /// makes that idempotent across the two places the status phase can end.</summary>
    public int RedTapeRandomRound { get; set; }

    /// <summary>The round a random removal is currently being ASKED about (0 = nothing pending). The app no
    /// longer takes the tape off by itself: it proposes, the table confirms (see
    /// <see cref="Services.RedTape.ProposeRandom"/>). Stored as the round rather than a bool because the
    /// proposal outlives the round change — <c>NextRound</c> raises it while still in the old round, so
    /// answering it afterwards must settle THAT round, not the new one.</summary>
    public int RedTapeRandomPendingRound { get; set; }

    /// <summary>
    /// Which objective a random removal just cleared (null = nothing to show). SESSION state, not per device,
    /// because the wall has to put that card up large — the same treatment a normally revealed objective
    /// gets. The host clears it by closing the popup (<c>POST /redtape/random/seen</c>), and the round change
    /// clears it too so it can never outlive the moment it belongs to.
    /// </summary>
    public Guid? RedTapeRandomRevealedId { get; set; }

    /// <summary>Status phase: which of the post-scoring steps the table has ticked off. Reset when the
    /// status phase begins.</summary>
    public StatusStep StatusStepsDone { get; set; }

    /// <summary>Status phase: which of the three stages (score → reveal → checklist) the table is on. Reset
    /// with <see cref="StatusStepsDone"/>.</summary>
    public StatusStage StatusStage { get; set; }

    /// <summary>The strategy card whose secondary the table is working through, or null when no secondary
    /// round is open. Deliberately survives the turn advance: the other players keep resolving their
    /// secondary after the active player is done, and their clocks have to keep running until they say so.
    /// Closed when the next strategy action is played, or when the action phase / round ends.
    /// Only ever set while the turn timer is in use — without time tracking there is nothing to gain from
    /// tracking secondaries, and the app should not ask the table for input it has no use for.</summary>
    public int? SecondaryCardId { get; set; }

    /// <summary>Who played that primary. They (and the host) run the secondary round; a player may always
    /// declare their own secondary done.</summary>
    public Guid? SecondaryOwnerId { get; set; }

    /// <summary>Politics was played and no new speaker has been appointed yet. The turn cannot be ended
    /// until it is — the one place the app blocks a step, because the whole card is that appointment and
    /// forgetting it silently changes who picks first next round.</summary>
    public bool SpeakerPending { get; set; }

    /// <summary>A combat is being resolved: the player who declared it and their opponent (both null when
    /// no combat is running). The wall shows the two of them facing each other, and the turn clock stops —
    /// rolling dice against someone else is not "time on turn". See <c>MatchStats</c>.</summary>
    public Guid? CombatAId { get; set; }
    public Guid? CombatBId { get; set; }

    /// <summary>Offer to record a technology after the Technology strategy action has been resolved.
    /// A table decision — the app never forces the entry.</summary>
    public bool PromptTechOnAction { get; set; }

    /// <summary>That offer is currently standing: every device shows the technology popup for its own seat
    /// (see TechPromptModal). Raised when the Technology card's SECONDARY round closes — the primary and the
    /// secondaries all research, so the sensible moment is when the table is done taking it, not while the
    /// action is still being played. Session state, because the whole table is asked at once. Cleared at the
    /// next turn/phase/round boundary, so a prompt nobody answered cannot stand for the rest of the
    /// evening.</summary>
    public bool TechPromptOpen { get; set; }

    /// <summary>Superseded by <see cref="TechPromptOpen"/>: the technology picker used to be one player's
    /// popup opened from a button on the player card, and that button is gone — recording happens table-wide
    /// after the action instead. Kept only so no migration has to drop a column; nothing reads it any
    /// more.</summary>
    public Guid? TechPickPlayerId { get; set; }

    /// <summary>Who played the Technology card the standing prompt belongs to — they, or the host, can move
    /// the table on before everybody has answered.</summary>
    public Guid? TechPromptOwnerId { get; set; }

    /// <summary>How many trade goods were lying on the Red Tape carrier card when it was taken this round
    /// (0 if nobody took it). The variant's SPECIAL removes one further marker per good, and the number only
    /// exists at the START of the action phase — the goods are collected and zeroed in the same step, so it is
    /// captured there and kept for the round.</summary>
    public int RedTapeCarrierGoods { get; set; }

    /// <summary>Superseded by <c>DisplayMode.JoinQr</c> (the QR became one of the wall areas, so a separate
    /// flag would be a second source of truth for one screen). Kept only so no migration has to drop a
    /// column; nothing reads it any more.</summary>
    public bool ShowJoinQr { get; set; } = true;

    public List<Player> Players { get; set; } = new();
    public List<SessionObjective> Objectives { get; set; } = new();
    public List<StrategyCardState> StrategyCardStates { get; set; } = new();
    public List<AgendaVote> AgendaVotes { get; set; } = new();
}

public class Player
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public GameSession? Session { get; set; }
    public string Name { get; set; } = "";
    public string? FactionId { get; set; }
    public string ColorHex { get; set; } = "#cccccc";
    public int SeatOrder { get; set; }
    public bool HasPassed { get; set; }
    /// <summary>Status phase: this player is done scoring, so the turn moves on in initiative order.
    /// Reset when the status phase begins.</summary>
    public bool StatusDone { get; set; }
    /// <summary>Strategy action: this player said they take the secondary and has not finished yet, so their
    /// clock runs alongside the active player's. Cleared by their own "done" and when the turn moves on.
    /// This is the only point where several players' clocks legitimately run at once — and therefore the
    /// only place "decision time on secondaries" can be measured without asking the table for extra input.</summary>
    public bool SecondaryPending { get; set; }
    /// <summary>A Technology action has been resolved and this player has not yet said they are done recording
    /// what they researched (see <c>GameSession.TechPromptOpen</c>). The table's clock stands still until
    /// nobody is pending — or until the card's owner / the host moves it on.</summary>
    public bool TechPromptPending { get; set; }
    /// <summary>True once the player has confirmed faction and colour and is ready to start.</summary>
    public bool IsReady { get; set; }
    /// <summary>The session creator. Stable regardless of seat order; grants host privileges.</summary>
    public bool IsHost { get; set; }
    /// <summary>Available influence the player entered for the agenda phase. Not a vote cap (action
    /// cards/abilities can exceed it); used for display and auto-deducted when the next agenda is
    /// revealed. Reset at the start of each agenda phase / round.</summary>
    public int Influence { get; set; }
    public string? DeviceToken { get; set; }

    /// <summary>
    /// Out of the game (the host said so). An eliminated player stays in the session — in the standings, the
    /// statistics and the summary — but leaves every ORDER: turns, strategy picks, the status-phase scorer,
    /// votes, the technology prompt. Deleting the seat instead is what wedged a table (a bug report from 2026-09): the
    /// player was the active one and the speaker, both pointers went to null, and the action view had no way out.
    /// <para>
    /// They still COUNT for "strategy cards per player": the rules say a game that started with five or more
    /// players keeps taking one card each after an elimination, which is exactly what counting the seats that
    /// were there at the start gives (a four-player start keeps two each either way).
    /// </para></summary>
    public bool Eliminated { get; set; }

    public List<PlayerStrategyCard> StrategyCards { get; set; } = new();
    public List<PlayerTechnology> Technologies { get; set; } = new();
    public List<PlayerPointEntry> PointEntries { get; set; } = new();
}

/// <summary>
/// One victory point (or several, or a lost one) that does NOT come from a public objective: a scored secret,
/// Support for the Throne, the custodians, Imperial, an agenda, a relic, or anything else the table types in.
/// Public objectives are counted from <see cref="ObjectiveScore"/>; the total is the sum of both (see
/// <c>VictoryPoints</c>). Losing a point is deleting its row — Support for the Throne going back, a relic
/// changing hands — so the list always reads as "what this player holds right now".
/// </summary>
public class PlayerPointEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid PlayerId { get; set; }
    public Player? Player { get; set; }
    public PointSource Source { get; set; }
    /// <summary>Loose content reference: the secret objective / agenda / relic / promissory note slug.</summary>
    public string? RefId { get; set; }
    /// <summary>Whose card it is, where that matters: the player whose Support for the Throne this is. When that
    /// player is eliminated, their notes go back into the box — and this point with them.</summary>
    public Guid? FromPlayerId { get; set; }
    /// <summary>Free text the table typed (for <see cref="PointSource.Other"/>, or a note on any other).</summary>
    public string? Label { get; set; }
    /// <summary>Usually 1; may be negative (an agenda that takes a point away).</summary>
    public int Points { get; set; }
    public int Round { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public class PlayerStrategyCard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid PlayerId { get; set; }
    public Player? Player { get; set; }
    public int StrategyCardId { get; set; }
    /// <summary>True once the player has performed this card's strategic action this round.</summary>
    public bool IsExhausted { get; set; }
}

/// <summary>Per-session trade goods that have accumulated on a strategy card while it went unpicked.</summary>
public class StrategyCardState
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public GameSession? Session { get; set; }
    public int StrategyCardId { get; set; }
    public int TradeGoods { get; set; }
}

public class SessionObjective
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public GameSession? Session { get; set; }
    public string ObjectiveId { get; set; } = "";
    /// <summary>Set for a hand-added objective (e.g. a secret made public); <see cref="ObjectiveId"/> is then blank.</summary>
    public string? CustomName { get; set; }
    public int? CustomPoints { get; set; }
    public DateTimeOffset RevealedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Red Tape variant: the tape that sits on this objective has been pulled off. Only shown while
    /// <see cref="GameSession.RedTapeVariant"/> is set; until then the objective cannot be scored — the one
    /// rule the app does enforce, and only for a table that chose the variant.</summary>
    public bool MarkerRemoved { get; set; }

    /// <summary>Red Tape Lite: purged once five Stage I objectives were clear — it can never be scored and its
    /// tape never comes off. See <see cref="Services.RedTape.ConfirmPurge"/>.</summary>
    public bool Purged { get; set; }

    /// <summary>Red Tape Lite: proposed for purging, awaiting the table's confirmation. Flagged at the moment
    /// the fifth Stage I tape came off and cleared either way when the question is answered.
    /// <para>
    /// This flag is the whole reason a purge cannot sweep up an objective revealed LATER: only what was
    /// already on the table when the fifth came clear is ever marked, so a later reveal can never be part of
    /// the set no matter how long the question goes unanswered.
    /// </para></summary>
    public bool PurgePending { get; set; }
    public List<ObjectiveScore> Scores { get; set; } = new();
}

/// <summary>
/// One Web Push subscription: a browser on one device, for one player in one session. The endpoint URL is
/// the identity a push service gives out, so it is the unique key — resubscribing the same browser updates
/// the row instead of piling up duplicates.
///
/// Deliberately NOT part of the session graph (no navigation from <see cref="GameSession"/>): it is written
/// and read on its own, and loading it with every session read would put encryption keys into every DTO
/// path for no reason. It IS deleted with the session, by the cleanup worker, since the subscription is
/// worthless afterwards.
/// </summary>
public class PushSubscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid PlayerId { get; set; }
    /// <summary>Which device this subscription belongs to, so a player who moves phones can be cleaned up.</summary>
    public string DeviceToken { get; set; } = "";
    /// <summary>Push service URL. Unique — it identifies the browser instance.</summary>
    public string Endpoint { get; set; } = "";
    /// <summary>Client public key (base64url), from the browser's subscription.</summary>
    public string P256dh { get; set; } = "";
    /// <summary>Client auth secret (base64url), from the browser's subscription.</summary>
    public string Auth { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Set when the push service last rejected this subscription as gone (404/410), so a dead row
    /// is dropped rather than retried forever.</summary>
    public DateTimeOffset? FailedAtUtc { get; set; }
}

public class ObjectiveScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionObjectiveId { get; set; }
    public SessionObjective? SessionObjective { get; set; }
    public Guid PlayerId { get; set; }
    public DateTimeOffset ScoredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Game round this was scored in, so the wall can glow what was scored *this* round. Stored
    /// rather than derived from <see cref="ScoredAtUtc"/> — the round boundary only exists in the match
    /// log, and the display should not have to diff a timeline to draw a highlight.</summary>
    public int Round { get; set; }
}

/// <summary>
/// Permanent record of a finished game. Deliberately **not** related to <see cref="GameSession"/> by a
/// foreign key: the session itself is auto-wiped after its retention window, and this row has to outlive
/// it so long-term statistics stay possible. It holds aggregates only — never the individual steps, so it
/// is not a copy of the match log.
/// <para>
/// No IP addresses and no device identifiers are stored. A MAC address cannot be collected at all (it
/// never leaves the visitor's own network segment); <see cref="DeviceCount"/> counts distinct device
/// tokens, which answers "how many devices were at the table" without keeping the tokens themselves.
/// </para>
/// </summary>
public class SessionSummary
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Id of the session this summarises. Unique, so a re-record updates instead of duplicating.</summary>
    public Guid SessionId { get; set; }
    public string JoinCode { get; set; } = "";
    public string Name { get; set; } = "";

    public DateTimeOffset CreatedAtUtc { get; set; }
    /// <summary>When the game itself began (first phase change), or null if it never started.</summary>
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset LastActivityUtc { get; set; }
    /// <summary>Net play time: start → last activity, with paused intervals removed.</summary>
    public int DurationSeconds { get; set; }
    /// <summary>How much of that span the game spent paused (already excluded from the duration).</summary>
    public int PausedSeconds { get; set; }

    public int RoundsReached { get; set; }
    public GamePhase EndPhase { get; set; }
    public int PlayerCount { get; set; }
    /// <summary>Distinct device tokens seen on this session — the closest honest answer to "how many devices".</summary>
    public int DeviceCount { get; set; }
    public int ObjectivesRevealed { get; set; }

    public Expansion ActiveExpansions { get; set; }
    public Language DefaultLanguage { get; set; }
    public int TurnTimerSeconds { get; set; }
    public TurnTimerMode TurnTimerMode { get; set; }
    public int StrategyCardsPerPlayer { get; set; }
    /// <summary>Which Red Tape variant the table played (0 = none). Was a bool while there was only one.</summary>
    public RedTapeVariant RedTapeVariant { get; set; }

    /// <summary>Highest score; null when nobody scored or the top score is shared.</summary>
    public string? WinnerName { get; set; }
    public string? WinnerFactionId { get; set; }
    public int TopPoints { get; set; }

    public DateTimeOffset RecordedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<SessionSummaryPlayer> Players { get; set; } = new();

    /// <summary>Per-round durations, so the archived statistics survive the log they were computed from.</summary>
    public List<SessionSummaryRound> Rounds { get; set; } = new();
    /// <summary>Per-phase-type totals, same reason.</summary>
    public List<SessionSummaryPhase> Phases { get; set; } = new();
}

/// <summary>One player's outcome inside a <see cref="SessionSummary"/>.</summary>
public class SessionSummaryPlayer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionSummaryId { get; set; }
    public SessionSummary? Summary { get; set; }
    public string Name { get; set; } = "";
    public string? FactionId { get; set; }
    public string ColorHex { get; set; } = "";
    public int SeatOrder { get; set; }
    public int Points { get; set; }
    public int TechnologyCount { get; set; }
    /// <summary>The player was eliminated before the game ended.</summary>
    public bool Eliminated { get; set; }

    /// <summary>
    /// Time this player spent on turn, in seconds — the same figure the in-game statistics show, computed
    /// once at archive time by <see cref="Ti4Companion.Shared.MatchStats"/>. It has to be STORED: it is
    /// derived from the match log, and the log is cascade-deleted with the session, so nothing could
    /// recompute it afterwards.
    /// </summary>
    public int TimeOnTurnSeconds { get; set; }
}

/// <summary>One round's duration inside a <see cref="SessionSummary"/>. One row per round NUMBER, spans
/// summed — a host correcting the round backwards must not produce two rows labelled "Round 3".</summary>
public class SessionSummaryRound
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionSummaryId { get; set; }
    public SessionSummary? Summary { get; set; }
    public int Round { get; set; }
    public int Seconds { get; set; }
}

/// <summary>One phase type's total inside a <see cref="SessionSummary"/>.</summary>
public class SessionSummaryPhase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionSummaryId { get; set; }
    public SessionSummary? Summary { get; set; }
    public GamePhase Phase { get; set; }
    public int Seconds { get; set; }
}

public class PlayerTechnology
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid PlayerId { get; set; }
    public Player? Player { get; set; }
    public string TechnologyId { get; set; } = "";
}

/// <summary>A player's vote on the current agenda.</summary>
public class AgendaVote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public GameSession? Session { get; set; }
    public Guid PlayerId { get; set; }
    public VoteOutcome Outcome { get; set; }
    public int Votes { get; set; }
    /// <summary>Elected candidate key for elect agendas (player id / planet id / card number / law id /
    /// free text); null for plain For/Against votes.</summary>
    public string? Choice { get; set; }
    /// <summary>Secret voting: once locked, this vote can't be opened or changed by anyone (not even
    /// the host) until the host resets all votes — so passing the tablet around doesn't leak choices.</summary>
    public bool Locked { get; set; }
}

/// <summary>
/// One match-log event. Structured (not pre-rendered prose) so the client can localize it; the
/// statistics view diffs the timeline kinds (<see cref="SessionLogKind.PhaseChange"/> /
/// <see cref="SessionLogKind.RoundChange"/> / <see cref="SessionLogKind.TurnChange"/>) to derive
/// durations. Kept out of the session graph (<c>WithGraph()</c>) and loaded only for the log view, so
/// it never bloats the per-mutation round-trips. Cascade-deleted with its session.
/// </summary>
public class SessionLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;
    public SessionLogKind Kind { get; set; }
    /// <summary>Player who performed the action (resolved from the caller's device token); null for
    /// server/system events or spectator-triggered ones.</summary>
    public Guid? ActorPlayerId { get; set; }
    /// <summary>Player the action targeted (e.g. the new active player, the scorer, the voter).</summary>
    public Guid? TargetPlayerId { get; set; }
    /// <summary>Phase context (set for <see cref="SessionLogKind.PhaseChange"/>).</summary>
    public GamePhase? Phase { get; set; }
    /// <summary>Round context.</summary>
    public int? Round { get; set; }
    /// <summary>Free-form detail: an id (card/objective/agenda/tech) or a small encoded value.</summary>
    public string? Detail { get; set; }
}

/// <summary>
/// A bug report typed into the app by whoever hit the problem. Deliberately its own table with NO relation
/// to <see cref="GameSession"/>: a report about a session must outlive it (the retention worker wipes
/// sessions, and the interesting reports are often about a game that has since ended), so the session is
/// referenced by its join CODE, as text, and nothing cascades.
/// <para>
/// Read only by the Ops tool over SSH, like <see cref="SessionSummary"/> — reports are free text somebody
/// typed, so there is no HTTP endpoint that hands them out.
/// </para>
/// </summary>
public class BugReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>What the reporter wrote. Capped server-side; the client caps it too.</summary>
    public string Text { get; set; } = "";

    /// <summary>The session the reporter was in, by join code — not an FK, see the class remark.</summary>
    public string? JoinCode { get; set; }

    /// <summary>Which seat they held, if any, so a report can be matched to what the log shows.</summary>
    public string? PlayerName { get; set; }

    /// <summary>Phase and round at the moment of writing, as text, because the point is what the reporter
    /// saw and not what the session says now.</summary>
    public string? Context { get; set; }

    /// <summary>Which build this was, straight from the assembly the browser is running.</summary>
    public string? Version { get; set; }

    /// <summary>The browser's own description of itself. Kept because "iPhone, home screen" and "Chrome on
    /// Windows" are the first question for half of these reports. No IP address is stored, here or anywhere.</summary>
    public string? UserAgent { get; set; }

    /// <summary>How to reach the reporter about THIS report — an address, a handle, whatever they chose to
    /// type. Optional, and the only field here a person puts their own identity into, so it exists for one
    /// purpose (asking them back, telling them it is fixed) and is never used for anything else.</summary>
    public string? Contact { get; set; }

    /// <summary>Set once the report has been read in the Ops tool.</summary>
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAtUtc { get; set; }
}
