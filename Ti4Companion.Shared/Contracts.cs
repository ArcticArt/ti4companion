namespace Ti4Companion.Shared;

// ---------------------------------------------------------------------------
// Content DTOs (carry both languages so the client can switch instantly).
// ---------------------------------------------------------------------------

// Every content DTO carries the coarse Expansion flag (for the client's active-expansion filtering)
// PLUS the granular provenance: Version (counts up across reprints) and Source (Base/PoK/Codex I-IV/TE).
// The API serves the newest revision per logical id, so the client still sees one row per item.

public record FactionDto(
    string Id, string Name, string NameDe, Expansion Expansion,
    string ColorHex, int? InitiativeOverride, string? IconPath,
    IReadOnlyList<string> StartingTechnologies, IReadOnlyList<PlayerColor> PreferredColors,
    FactionComplexity Complexity, int Commodities, string FlavorText, string FlavorTextDe,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary><paramref name="RevisionLabel"/> is the printed Ω marking, if any ("Ω" Codex, "ΩΩ" Thunder's
/// Edge), empty for the original printing.</summary>
public record StrategyCardDto(
    int Id, string Name, string NameDe, int Initiative, string ColorHex,
    string PrimaryText, string PrimaryTextDe,
    string SecondaryText, string SecondaryTextDe,
    string RevisionLabel = "", int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary><paramref name="Stage"/> is <c>StageI</c>/<c>StageII</c> for public objectives or
/// <c>Secret</c> for secret ones (the old IsSecret flag is folded in). <paramref name="Phase"/> is the
/// scoring phase — usually <c>Status</c>, but a secret may score in another phase.</summary>
public record ObjectiveDto(
    string Id, string Name, string NameDe, string Requirement, string RequirementDe,
    int Points, ObjectiveStage Stage, GamePhase Phase, Expansion Expansion,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A technology. For unit-upgrade techs (<see cref="TechColor.Unit"/>) the stat boxes and ★
/// keyword <paramref name="Abilities"/> are structured (not parsed from <paramref name="Text"/>), so
/// <paramref name="Text"/>/<paramref name="TextDe"/> hold only the bilingual prose. Non-unit techs leave
/// the stats null and carry their full effect in <paramref name="Text"/>.</summary>
public record TechnologyDto(
    string Id, string Name, string NameDe, TechColor Color, string Prerequisites,
    string Text, string TextDe, Expansion Expansion, string? FactionId, UnitType UnitType,
    int? Cost, int ProducedCount, int? Combat, int CombatDice, int? Move, int? Capacity,
    IReadOnlyList<UnitAbilityDto> Abilities,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>One atomic unit ability (a ★ keyword bullet on a unit / unit-upgrade card). The keyword name
/// is localized at render time from <see cref="UnitAbility"/>; <paramref name="Value"/> is the printed
/// value ("5" for BOMBARDMENT 5, "X" for PRODUCTION X; null for valueless keywords like SUSTAIN DAMAGE)
/// and <paramref name="Dice"/> is the "(xN)" multiplier (ANTI-FIGHTER BARRAGE 6(x3) → 3), else 1.</summary>
public record UnitAbilityDto(UnitAbility Ability, string? Value, int Dice = 1);

public record AgendaDto(
    string Id, string Name, string NameDe, AgendaType Type, string Elect,
    string Text, string TextDe, Expansion Expansion, bool RemovedInPok,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>Planet names aren't translated (no NameDe). <paramref name="Trait2"/> is the second trait of a
/// dual-trait planet (or None); <paramref name="TechSkip1"/>/<paramref name="TechSkip2"/> are tech-specialty
/// colours (TE planets can have two); <paramref name="IsStation"/> marks a TE space station;
/// <paramref name="SystemTileId"/> references the system tile by its <c>TileNumber</c> (a string, e.g. "82A").</summary>
public record PlanetDto(
    string Id, string Name, PlanetTrait Trait, PlanetTrait Trait2,
    int Resources, int Influence, TechColor? TechSkip1, TechColor? TechSkip2,
    string? HomeFactionId, bool Legendary, string LegendaryEffect, string LegendaryEffectDe,
    bool IsStation, bool GrantsRelic, string? SystemTileId,
    string FlavorText, string FlavorTextDe, Expansion Expansion,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A buildable unit at its base level (standard units + faction "Stufe I" units, flagships and
/// mechs). Stats are structured for a future production planner; the level-II upgrades live as
/// <see cref="TechnologyDto"/> unit-colour techs. <paramref name="ProducedCount"/> is how many units one
/// build yields (2 for fighters/infantry, else 1); <paramref name="Cost"/> is the printed card cost for
/// that build (null for structures placed via Construction). <paramref name="Combat"/>/<paramref name="CombatDice"/>
/// split a "5(x2)" combat value; <paramref name="Abilities"/> is the atomic ★ keyword list (e.g.
/// SUSTAIN DAMAGE, BOMBARDMENT 5). Null Move/Capacity = not applicable (ground forces, structures).</summary>
public record UnitDto(
    string Id, string Name, string NameDe, UnitType UnitType, string? FactionId,
    int? Cost, int ProducedCount, int? Combat, int CombatDice, int? Move, int? Capacity,
    string Text, string TextDe, IReadOnlyList<UnitAbilityDto> Abilities, Expansion Expansion,
    int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A named faction ability (e.g. Sol's "Orbital Drop"); a faction has one or more, ordered.</summary>
public record FactionAbilityDto(
    string Id, string FactionId, string Name, string NameDe, string Text, string TextDe, int Order,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A Prophecy of Kings faction leader. <paramref name="UnlockCondition"/> is empty for Agents
/// (always unlocked); <paramref name="Subtitle"/> is the epithet shown under the name; <paramref
/// name="FlavorText"/> is the lore blurb.</summary>
public record LeaderDto(
    string Id, string FactionId, LeaderType LeaderType, string Name, string NameDe,
    string Subtitle, string SubtitleDe,
    string Text, string TextDe, string UnlockCondition, string UnlockConditionDe,
    string FlavorText, string FlavorTextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A Thunder's Edge faction Breakthrough (one per faction, TE-only so no version/source).
/// <paramref name="ConnectedColor1"/>/<paramref name="ConnectedColor2"/> are the two tech colours it
/// connects — both null for the Nekro Virus breakthrough.</summary>
public record BreakthroughDto(
    string Id, string FactionId, string Name, string NameDe, string Text, string TextDe,
    TechColor? ConnectedColor1, TechColor? ConnectedColor2);

/// <summary>A bilingual label for one value of a content enum (UnitType, TechColor, …) so the client can
/// show localized type names.</summary>
public record TypeValueDto(string Type, int Value, string Name, string NameDe);

/// <summary>A promissory note (faction-specific, or generic when <paramref name="FactionId"/> is null).</summary>
public record PromissoryNoteDto(
    string Id, string? FactionId, string Name, string NameDe, string Text, string TextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>An action card.</summary>
public record ActionCardDto(
    string Id, string Name, string NameDe, string Text, string TextDe, string FlavorText, string FlavorTextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>An exploration card. <paramref name="Deck"/> = Cultural / Hazardous / Industrial / Frontier.</summary>
public record ExplorationDto(
    string Id, string Deck, string Name, string NameDe, string Text, string TextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A relic.</summary>
public record RelicDto(
    string Id, string Name, string NameDe, string Text, string TextDe, string FlavorText, string FlavorTextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A Thunder's Edge Galactic Event.</summary>
public record GalacticEventDto(
    string Id, string Name, string NameDe, string Text, string TextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>A faction-specific extra card (e.g. the Nekro Valefar Assimilators, or TE faction components).</summary>
public record FactionCardDto(
    string Id, string FactionId, string Name, string NameDe, string Text, string TextDe,
    Expansion Expansion, int Version = 1, ContentSource Source = ContentSource.Base);

/// <summary>One line of a faction's starting fleet: how many of a unit (by unit slug) it begins with.</summary>
public record FactionStartingUnitDto(string FactionId, string UnitId, int Count);

/// <summary>A system tile ("Systemtafel"). <paramref name="Id"/> is the printed tile number as a string
/// (e.g. "01", "82A", "125") — the double-sided / multi-system tiles use letters. Carries the tile's
/// anomaly (<paramref name="IsAnomaly"/> / <paramref name="Anomalies"/>), wormhole (<paramref name="Wormholes"/>)
/// and home-system (<paramref name="IsHomeSystem"/> / <paramref name="HomeFactionId"/>) info.</summary>
public record SystemTileDto(
    string Id, int SortOrder, SystemTileColor Color, bool IsHomeSystem, string? HomeFactionId,
    bool IsAnomaly, AnomalyType Anomalies, WormholeType Wormholes, bool IsHyperlane, bool IsFracture,
    string Description, string Planets, Expansion Expansion, ContentSource Source);

public record ContentBundleDto(
    IReadOnlyList<FactionDto> Factions,
    IReadOnlyList<StrategyCardDto> StrategyCards,
    IReadOnlyList<ObjectiveDto> Objectives,
    IReadOnlyList<TechnologyDto> Technologies,
    IReadOnlyList<AgendaDto> Agendas,
    IReadOnlyList<PlanetDto> Planets,
    IReadOnlyList<UnitDto> Units,
    IReadOnlyList<FactionAbilityDto> FactionAbilities,
    IReadOnlyList<LeaderDto> Leaders,
    IReadOnlyList<BreakthroughDto> Breakthroughs,
    IReadOnlyList<FactionStartingUnitDto> StartingUnits,
    IReadOnlyList<TypeValueDto> TypeValues,
    IReadOnlyList<PromissoryNoteDto> PromissoryNotes,
    IReadOnlyList<ActionCardDto> ActionCards,
    IReadOnlyList<ExplorationDto> Explorations,
    IReadOnlyList<RelicDto> Relics,
    IReadOnlyList<GalacticEventDto> GalacticEvents,
    IReadOnlyList<FactionCardDto> FactionCards,
    IReadOnlyList<SystemTileDto> SystemTiles);

// ---------------------------------------------------------------------------
// Session / runtime state DTOs.
// ---------------------------------------------------------------------------

public record PlayerStrategyCardDto(int StrategyCardId, bool IsExhausted);

public record PlayerDto(
    Guid Id, string Name, string? FactionId, string ColorHex, int SeatOrder,
    bool HasPassed, bool IsReady, bool IsHost, int? Initiative,
    IReadOnlyList<PlayerStrategyCardDto> StrategyCards,
    IReadOnlyList<string> TechnologyIds,
    int Influence,
    /// <summary>Status phase: done scoring, so the turn has moved on.</summary>
    bool StatusDone = false,
    /// <summary>Strategy action: this player is taking the secondary and hasn't finished — their clock runs.</summary>
    bool SecondaryPending = false,
    /// <summary>Technology action: this player still owes an entry, so the table's clock stands still.</summary>
    bool TechPromptPending = false,
    /// <summary>Out of the game: still in the standings, no longer in any order (turns, picks, votes).</summary>
    bool Eliminated = false,
    /// <summary>Total victory points: public objectives scored + every <see cref="PointEntries"/> row. Computed
    /// server-side in one place, so the wall, the control views and the archived summary cannot disagree.</summary>
    int VictoryPoints = 0,
    /// <summary>Points that are not public objectives (secret, Support for the Throne, custodians, …).</summary>
    IReadOnlyList<PointEntryDto>? PointEntries = null);

/// <summary>One victory point entry that is not a public objective. <paramref name="RefId"/> is the content slug
/// (secret objective / agenda / relic / promissory note), <paramref name="FromPlayerId"/> whose card it is
/// (Support for the Throne), <paramref name="Label"/> free text.</summary>
public record PointEntryDto(Guid Id, PointSource Source, string? RefId, Guid? FromPlayerId, string? Label, int Points, int Round);

/// <summary><paramref name="CustomName"/>/<paramref name="CustomPoints"/> are set for an objective added
/// by hand (e.g. a secret made public via "Classified Document Leaks") rather than from the content set.</summary>
public record SessionObjectiveDto(
    Guid Id, string ObjectiveId, IReadOnlyList<Guid> ScoredByPlayerIds,
    string? CustomName, int? CustomPoints,
    /// <summary>Red Tape variant: the marker on this objective has been taken off.</summary>
    bool MarkerRemoved = false,
    /// <summary>Red Tape Lite: purged — it can never be scored and its tape never comes off.</summary>
    bool Purged = false,
    /// <summary>Red Tape Lite: proposed for purging, waiting for the table to confirm. Only what was already
    /// on the table when the fifth Stage I came clear is ever flagged, so a later reveal is never swept up.</summary>
    bool PurgePending = false,
    /// <summary>Who scored this in the CURRENT round — the wall glows those. Computed server-side so the
    /// client doesn't reimplement "this round".</summary>
    IReadOnlyList<Guid>? ScoredThisRoundPlayerIds = null);

public record StrategyCardStateDto(int StrategyCardId, int TradeGoods);

/// <summary><paramref name="Choice"/> is the elected candidate key for elect agendas
/// (player id / planet id / strategy-card number / law id / free text), null for For/Against.
/// <paramref name="Locked"/> = secret vote committed (can't be reopened until reset).</summary>
public record AgendaVoteDto(Guid PlayerId, VoteOutcome Outcome, int Votes, string? Choice, bool Locked);

/// <summary>Votes per elected candidate (player id / planet id / card number / law id / free text).</summary>
public record AgendaChoiceTallyDto(string Choice, int Votes);

/// <summary>
/// Aggregate result of the current vote, WITHOUT attribution — the intermediate step of a face-down vote
/// (Galactic Event / hidden agenda), where the table sees the totals before it sees who voted how. The
/// server computes it precisely because the per-player rows stay redacted at that point.
/// </summary>
public record AgendaTotalsDto(int For, int Against, int Abstained, IReadOnlyList<AgendaChoiceTallyDto> Choices);

public record SessionStateDto(
    Guid Id, string JoinCode, string Name,
    Language DefaultLanguage, Expansion ActiveExpansions,
    int CurrentRound, GamePhase Phase,
    Guid? SpeakerPlayerId, Guid? ActivePlayerId, int? ActiveStrategyCardId,
    string? CurrentAgendaId, bool AllowEditAllPlayers,
    bool ShowTechOverview, DisplayMode DisplayMode, bool AgendaVotesHidden, bool VotingStarted, bool Paused, int RetentionHours,
    int TurnTimerSeconds, int StrategyCardsPerPlayer, RedTapeVariant RedTapeVariant, int RedTapeCardNumber, bool PromptTechOnAction,
    bool TrackSecondaryAbilities,
    DateTimeOffset CreatedAtUtc, DateTimeOffset LastActivityUtc,
    IReadOnlyList<PlayerDto> Players,
    IReadOnlyList<SessionObjectiveDto> Objectives,
    IReadOnlyList<StrategyCardStateDto> StrategyCardStates,
    IReadOnlyList<AgendaVoteDto> AgendaVotes,
    /// <summary>Face-down vote: totals are public, attribution is not (see <see cref="AgendaTotals"/>).</summary>
    bool AgendaTotalsRevealed = false,
    /// <summary>Set once the totals are public — while the votes themselves are still redacted.</summary>
    AgendaTotalsDto? AgendaTotals = null,
    /// <summary>Status phase: post-scoring steps the table has ticked off.</summary>
    StatusStep StatusStepsDone = StatusStep.None,
    /// <summary>Status phase: whose turn it is to score (initiative order), null when everyone is done.
    /// Derived server-side so the client can't drift from the rule the server enforces.</summary>
    Guid? StatusScorerId = null,
    /// <summary>Wall display: show the join QR code. On during setup, off once the game starts.</summary>
    bool ShowJoinQr = true,
    /// <summary>Status phase: which of the three stages the table is on (score → reveal → checklist).</summary>
    StatusStage StatusStage = StatusStage.Scoring,
    /// <summary>The strategy card whose secondary round is open (null = none). Outlives the turn advance:
    /// the others keep resolving after the active player is done.</summary>
    int? SecondaryCardId = null,
    /// <summary>Who played that primary — they and the host run the secondary round.</summary>
    Guid? SecondaryOwnerId = null,
    /// <summary>Politics is on the table and the new speaker has not been appointed yet.</summary>
    bool SpeakerPending = false,
    /// <summary>Red Tape Lite: the round its random removal was already answered in (0 = never). The client
    /// uses it to announce that one is still coming this round.</summary>
    int RedTapeRandomRound = 0,
    /// <summary>Red Tape Lite: the round a random removal is currently being asked about (0 = nothing
    /// pending). Non-zero means the host has an open question — nothing has been removed yet.</summary>
    int RedTapeRandomPendingRound = 0,
    /// <summary>Red Tape Lite: the objective a random removal just cleared, until the host closes the result
    /// (null = nothing to show). The wall puts it up large, like any other freshly revealed objective.</summary>
    Guid? RedTapeRandomRevealedId = null,
    /// <summary>A combat is running between these two players (null = none). The wall shows them facing each
    /// other and the turn clock stops.</summary>
    Guid? CombatAId = null,
    Guid? CombatBId = null,
    /// <summary>Who has the technology picker open (null = nobody). Their time on turn is stopped while it is.</summary>
    Guid? TechPickPlayerId = null,
    /// <summary>The table is being asked to record the technologies from the Technology action (the option
    /// <c>PromptTechOnAction</c>, raised when that card's secondary round closed). Every device shows the
    /// popup for its own seat; the host can also fill in for the others. <b>The clock stands still while it
    /// is open.</b></summary>
    bool TechPromptOpen = false,
    /// <summary>Who played that Technology card — they and the host may move the table on early.</summary>
    Guid? TechPromptOwnerId = null,
    /// <summary>Trade goods that were on the Red Tape carrier card when it was taken this round: the variant's
    /// SPECIAL allows one further marker per good, so the allowance is <c>1 + this</c>.</summary>
    int RedTapeCarrierGoods = 0,
    /// <summary>Free vote with no agenda card: the headline the host typed (null = none running).</summary>
    string? CustomVoteTitle = null,
    /// <summary>What the free vote elects (null unless one is running).</summary>
    ElectType? CustomVoteElect = null,
    /// <summary>
    /// Which seat the CALLING device holds in this session, resolved from its <c>X-Device-Token</c> — the
    /// answer to "am I still this player?". Null means the device holds no seat here.
    /// <para>
    /// <b>Only <c>GET /api/sessions/{code}</c> fills this in</b>; every other response leaves it null, because
    /// they are produced by a shared save-and-return path that has no request in scope. So it is read in
    /// exactly one place — the client's read path (<c>SessionStore.ConnectAsync</c>/<c>RefreshAsync</c>) —
    /// where it answers the one question nothing else can: somebody has taken this device's seat over. Before
    /// this existed, the displaced device kept a session that looked completely alive and silently did
    /// nothing, because the server no longer recognised it as that player.
    /// </para></summary>
    Guid? CallerPlayerId = null,
    /// <summary>What the turn clock shows (off / countdown / stopwatch). <c>TurnTimerSeconds</c> is the
    /// countdown's budget.</summary>
    TurnTimerMode TurnTimerMode = TurnTimerMode.Off,
    /// <summary>Show victory points on the control views and the wall.</summary>
    bool TrackVictoryPoints = false,
    /// <summary>Points to win (10, 14, or what the table set). Reaching it is signalled, never enforced.</summary>
    int VictoryPointGoal = GameRules.DefaultVictoryPointGoal);

/// <summary>A single match-log event. Structured (not pre-rendered) so the client localizes it and
/// the statistics view diffs the timeline kinds for durations. See <see cref="SessionLogKind"/>.</summary>
public record SessionLogEntryDto(
    Guid Id, DateTimeOffset TimestampUtc, SessionLogKind Kind,
    Guid? ActorPlayerId, Guid? TargetPlayerId, GamePhase? Phase, int? Round, string? Detail);

/// <summary>Returned when creating or joining a session: the state plus this device's identity.</summary>
public record JoinResultDto(SessionStateDto Session, Guid PlayerId, string DeviceToken);

// ---------------------------------------------------------------------------
// Request bodies.
// ---------------------------------------------------------------------------

public record CreateSessionRequest(
    string Name, Language Language, Expansion? ActiveExpansions,
    string HostName, string? FactionId, string? ColorHex, string? DeviceToken);

/// <summary>Join a session. With <paramref name="ClaimPlayerId"/> set, take over (claim) that existing
/// non-host seat instead of creating a new player; otherwise a new player is added (capped at 8).
///
/// <paramref name="Unclaimed"/> is the HOST laying out a seat in setup for somebody who is not here yet.
/// Such a seat gets NO device token, because no device holds it. It used to be given a freshly generated
/// one, which made every empty chair look like its own device — a six-player table set up on one iPad
/// reported six devices. Anyone joining later claims the seat and puts their real token on it.</summary>
public record JoinSessionRequest(string Name, string? FactionId, string? ColorHex, string? DeviceToken,
    Guid? ClaimPlayerId = null, bool Unclaimed = false);

/// <summary>Declare a combat. <paramref name="PlayerId"/> defaults to whoever is up.</summary>
public record StartCombatRequest(Guid OpponentId, Guid? PlayerId = null);

/// <summary>Archive a finished match: keep the summary, drop the rest. <paramref name="Reset"/> keeps the
/// session as a fresh setup with the same table; otherwise it is deleted.</summary>
public record ArchiveSessionRequest(bool Reset);

public record UpdateSessionRequest(
    string? Name, Language? Language, Expansion? ActiveExpansions,
    bool? ShowTechOverview, bool? AllowEditAllPlayers,
    GamePhase? Phase, int? CurrentRound, Guid? SpeakerPlayerId,
    bool? AgendaVotesHidden = null,
    /// <summary>Per-player time budget per round in seconds; 0 turns the turn timer off.</summary>
    int? TurnTimerSeconds = null,
    /// <summary>Strategy cards per player: 0 = automatic, 1 or 2 to pin it.</summary>
    int? StrategyCardsPerPlayer = null,
    /// <summary>Which Red Tape variant to play (None turns it off).</summary>
    RedTapeVariant? RedTapeVariant = null,
    /// <summary>Which strategy card carries the Red Tape ability: 2 (Diplomacy) or 8 (Imperial).</summary>
    int? RedTapeCardNumber = null,
    /// <summary>Offer a technology entry after the Technology strategy action.</summary>
    bool? PromptTechOnAction = null,
    /// <summary>Follow who is taking a strategy card's secondary ability. Only has an effect while the turn
    /// timer is on, which is also the only time the option is offered.</summary>
    bool? TrackSecondaryAbilities = null,
    /// <summary>Show the join QR code on the wall display (shared state — the wall is shared).</summary>
    bool? ShowJoinQr = null,
    /// <summary>Off / countdown / stopwatch. An older client that only sends <c>TurnTimerSeconds</c> still works:
    /// a budget then means countdown, 0 means off.</summary>
    TurnTimerMode? TurnTimerMode = null,
    /// <summary>Show victory points on the control views and the wall.</summary>
    bool? TrackVictoryPoints = null,
    /// <summary>Points to win, clamped to <see cref="GameRules.VictoryPointGoalMin"/>..<see cref="GameRules.VictoryPointGoalMax"/>.</summary>
    int? VictoryPointGoal = null);

/// <summary>Host: mark a player as out of the game (or back in, to undo a mistake).</summary>
public record SetEliminatedRequest(bool Eliminated);

/// <summary>Add a victory point entry that is not a public objective. For a secret objective the server takes the
/// points from the card itself; otherwise <paramref name="Points"/> (non-zero, at most
/// <see cref="GameRules.PointEntryMaxAbs"/> either way). <see cref="PointSource.Other"/> needs a
/// <paramref name="Label"/>.</summary>
public record AddPointsRequest(PointSource Source, int Points, string? RefId = null, Guid? FromPlayerId = null, string? Label = null);

/// <summary>Red Tape variant: take the marker off an objective (or put it back).
/// <para>
/// <paramref name="Override"/> removes it despite one of the variant's TIMING rules (host only, and the UI
/// only sends it once a dialog was confirmed). A purged objective is never overridable — that is not a lock.
/// </para></summary>
public record SetObjectiveMarkerRequest(bool Removed, bool Override = false);

/// <summary>Answer one of Red Tape Lite's two questions (purge / random removal): yes or no. Both actions are
/// irreversible and change who can still win, so the app proposes and the table decides.</summary>
public record RedTapeAnswerRequest(bool Confirm);

// The per-player technology picker (and its request record) is gone: recording is a table-wide prompt after
// the action now, so the two routes for it carry no body at all.

/// <summary>Seat order as one list, in table order. Assigning it in a single call keeps the order
/// consistent — reordering player by player would leave duplicate seats visible in between.</summary>
public record SetSeatOrderRequest(IReadOnlyList<Guid> PlayerIds);

/// <summary>Status phase: this player is done scoring (or wants their turn back).</summary>
public record SetStatusDoneRequest(bool Done);

/// <summary>Status phase: tick one of the shared post-scoring steps off (or back on).</summary>
public record SetStatusStepRequest(StatusStep Step, bool Done);

/// <summary>Move the status phase to a stage. Absolute, not "next": a double tap must not skip a stage.</summary>
public record SetStatusStageRequest(StatusStage Stage);

/// <summary>Which instance is answering. A non-empty <paramref name="Label"/> is shown as a permanent
/// badge on every screen — set on the staging instance so a test game is never mistaken for a real one.
/// Comes from configuration (<c>Ti4:InstanceLabel</c>), not from the hostname: the label has to survive a
/// LAN address, a renamed subdomain and a second staging box.</summary>
public record InstanceDto(string Label);

/// <summary>A bug report typed in the app. Everything but the text is context the reporter never has to
/// think about: where they were, which build, which browser. Nothing here identifies a person, and no IP is
/// stored with it.</summary>
public record BugReportRequest(
    string Text,
    string? JoinCode = null,
    string? PlayerName = null,
    string? Context = null,
    string? Version = null,
    string? UserAgent = null,
    /// <summary>Optional: how the reporter would like to be reached about this report.</summary>
    string? Contact = null);

/// <summary>An announcement from whoever runs the instance, shown at the top of every screen until the
/// reader clicks it away. <paramref name="Text"/> empty means there is nothing to say.
/// <para>
/// <paramref name="Id"/> changes whenever the message does, and it is the ONLY thing the client stores when
/// somebody dismisses it: a device that has closed one message must still be shown the next.
/// </para></summary>
public record NoticeDto(string Text, string Id);

/// <summary>How busy the instance is, for the start page. Counts only — never anything that could identify a
/// session or a player. <paramref name="Active"/> is "last activity within the hour"; the page shows the
/// number, not the rule.</summary>
public record ActivityDto(int Last24h, int Active);

// ---------------------------------------------------------------------------
// The archived match: what a finished game leaves behind once its session is deleted.
//
// These are AGGREGATES, deliberately. The match log itself is cascade-deleted with the session and is not
// served: it names who did what, minute by minute, and a code that outlives the game by a year should not
// keep that around. The durations below are computed once, at archive time, from that log.
// ---------------------------------------------------------------------------

/// <summary>One player's line in an archived match.</summary>
public record MatchSummaryPlayerDto(
    string Name, string? FactionId, string ColorHex, int SeatOrder,
    int Points, int TechnologyCount, int TimeOnTurnSeconds);

/// <summary>One round's duration in an archived match. One entry per round NUMBER.</summary>
public record MatchSummaryRoundDto(int Round, int Seconds);

/// <summary>One phase type's total in an archived match.</summary>
public record MatchSummaryPhaseDto(GamePhase Phase, int Seconds);

/// <summary>
/// A finished game, looked up by its join code after the session itself is gone. Carries what the in-game
/// statistics view shows — match duration, per round, per phase, per player on turn — plus the final
/// standings, and nothing else.
/// </summary>
public record MatchSummaryDto(
    string JoinCode, string Name,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? StartedAtUtc, DateTimeOffset LastActivityUtc,
    int DurationSeconds, int PausedSeconds,
    int RoundsReached, GamePhase EndPhase, int PlayerCount, int DeviceCount, int ObjectivesRevealed,
    Expansion ActiveExpansions, int TurnTimerSeconds, int StrategyCardsPerPlayer, RedTapeVariant RedTapeVariant,
    string? WinnerName, string? WinnerFactionId, int TopPoints,
    DateTimeOffset RecordedAtUtc,
    IReadOnlyList<MatchSummaryPlayerDto> Players,
    IReadOnlyList<MatchSummaryRoundDto> Rounds,
    IReadOnlyList<MatchSummaryPhaseDto> Phases);

/// <summary>A browser's Web Push subscription, exactly as `PushManager.subscribe()` hands it over.
/// <paramref name="Endpoint"/> is the push service URL and identifies the browser.</summary>
public record PushSubscribeRequest(string Endpoint, string P256dh, string Auth);

/// <summary>The VAPID public key a browser needs to subscribe. Empty when push is not configured, which is
/// the client's signal to hide the feature entirely.</summary>
public record PushKeyDto(string PublicKey);

public record SetDisplayModeRequest(DisplayMode Mode);

public record RevealCustomObjectiveRequest(string Name, int Points);

public record UpdatePlayerRequest(
    string? Name, string? FactionId, string? ColorHex, bool? HasPassed, bool? IsReady, int? SeatOrder);

public record AssignStrategyCardRequest(int StrategyCardId);

public record SetStrategyCardUsedRequest(bool Used);

/// <summary>Set or clear the strategy action currently being resolved (drives the display emphasis).</summary>
public record SetActiveStrategyCardRequest(int? StrategyCardId);

public record SetActivePlayerRequest(Guid? PlayerId);

/// <summary>Politics: appoint this player as the new speaker.</summary>
public record SetSpeakerRequest(Guid PlayerId);

public record SetPassedRequest(bool Passed);

public record RevealObjectiveRequest(string ObjectiveId);

public record ScoreObjectiveRequest(Guid PlayerId);

public record AddTechnologyRequest(string TechnologyId);

/// <summary>Reveal an agenda, start a FREE vote, or clear both. Exactly one of <paramref name="AgendaId"/>
/// and <paramref name="CustomTitle"/> is meaningful; both null means "next agenda" (spends locked votes).</summary>
public record SetAgendaRequest(string? AgendaId, string? CustomTitle = null, ElectType? CustomElect = null);

/// <summary>A player's available influence for the agenda phase (entered before voting starts). Not a
/// cap on votes — action cards/abilities can exceed it; it's tracked only for display and the
/// auto-deduction when the next agenda is revealed.</summary>
public record SetInfluenceRequest(Guid PlayerId, int Influence);

/// <summary>Host starts the vote on the revealed agenda, open or face-down (<paramref name="Hidden"/>).</summary>
public record StartVotingRequest(bool Hidden);

/// <summary>Commit a vote: sets the vote and locks it in one atomic step. The choice is only
/// transmitted on lock, so in a face-down vote nobody — not even the host — sees it beforehand.
/// Used for both open and hidden voting (a vote counts only once locked).</summary>
public record LockVoteRequest(Guid PlayerId, VoteOutcome Outcome, int Votes, string? Choice);

/// <summary>Who takes the secondary of the strategy action that is running. The request carries the WHOLE
/// set, not a single toggle, so there is never an intermediate state the table could misread.</summary>
public record SetSecondaryPlayersRequest(IReadOnlyList<Guid>? PlayerIds);
