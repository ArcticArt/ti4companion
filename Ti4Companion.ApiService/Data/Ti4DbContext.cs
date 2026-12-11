using Microsoft.EntityFrameworkCore;

namespace Ti4Companion.ApiService.Data;

public class Ti4DbContext(DbContextOptions<Ti4DbContext> options) : DbContext(options)
{
    // Session state (reference content lives in MasterDbContext / ti4master.db)
    public DbSet<GameSession> Sessions => Set<GameSession>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerStrategyCard> PlayerStrategyCards => Set<PlayerStrategyCard>();
    public DbSet<StrategyCardState> StrategyCardStates => Set<StrategyCardState>();
    public DbSet<SessionObjective> SessionObjectives => Set<SessionObjective>();
    public DbSet<ObjectiveScore> ObjectiveScores => Set<ObjectiveScore>();
    public DbSet<PlayerTechnology> PlayerTechnologies => Set<PlayerTechnology>();
    public DbSet<AgendaVote> AgendaVotes => Set<AgendaVote>();
    public DbSet<PlayerPointEntry> PlayerPointEntries => Set<PlayerPointEntry>();
    public DbSet<SessionLogEntry> SessionLog => Set<SessionLogEntry>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    // Outlives the sessions themselves (no FK, no cascade) — see SessionSummary.
    public DbSet<SessionSummary> SessionSummaries => Set<SessionSummary>();
    public DbSet<SessionSummaryPlayer> SessionSummaryPlayers => Set<SessionSummaryPlayer>();
    public DbSet<SessionSummaryRound> SessionSummaryRounds => Set<SessionSummaryRound>();
    public DbSet<SessionSummaryPhase> SessionSummaryPhases => Set<SessionSummaryPhase>();

    // Typed by a player in the app, read by the Ops tool over SSH. No relation to a session on purpose.
    public DbSet<BugReport> BugReports => Set<BugReport>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // ---- Sessions ----
        // Guid keys are assigned in the entity initializers, so treat them as app-generated.
        foreach (var entity in new[]
                 {
                     typeof(GameSession), typeof(Player), typeof(PlayerStrategyCard),
                     typeof(StrategyCardState), typeof(SessionObjective), typeof(ObjectiveScore),
                     typeof(PlayerTechnology), typeof(AgendaVote), typeof(SessionLogEntry),
                     typeof(SessionSummary), typeof(SessionSummaryPlayer), typeof(SessionSummaryRound),
                     typeof(SessionSummaryPhase), typeof(PushSubscription), typeof(PlayerPointEntry),
                 })
        {
            b.Entity(entity).Property<Guid>("Id").ValueGeneratedNever();
        }

        b.Entity<GameSession>().HasIndex(x => x.JoinCode).IsUnique();

        // Push subscriptions: the endpoint URL is the browser's identity, so it is unique — resubscribing
        // the same browser has to update the row, not add another. Indexed by session for the send path.
        b.Entity<PushSubscription>().HasIndex(x => x.Endpoint).IsUnique();
        b.Entity<PushSubscription>().HasIndex(x => x.SessionId);
        // A real FK with cascade delete but NO navigation on either side: the rows stay out of the session
        // graph (they must never ride along into a DTO) while the database still removes them with their
        // session. Cheaper and harder to forget than cleaning up by hand in the worker and the delete route.
        b.Entity<PushSubscription>()
            .HasOne<GameSession>().WithMany()
            .HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<GameSession>()
            .HasMany(x => x.Players).WithOne(p => p.Session)
            .HasForeignKey(p => p.SessionId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<GameSession>()
            .HasMany(x => x.Objectives).WithOne(o => o.Session)
            .HasForeignKey(o => o.SessionId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<GameSession>()
            .HasMany(x => x.StrategyCardStates).WithOne(s => s.Session)
            .HasForeignKey(s => s.SessionId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<GameSession>()
            .HasMany(x => x.AgendaVotes).WithOne(v => v.Session)
            .HasForeignKey(v => v.SessionId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Player>()
            .HasMany(p => p.StrategyCards).WithOne(s => s.Player)
            .HasForeignKey(s => s.PlayerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Player>()
            .HasMany(p => p.Technologies).WithOne(t => t.Player)
            .HasForeignKey(t => t.PlayerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Player>()
            .HasMany(p => p.PointEntries).WithOne(e => e.Player)
            .HasForeignKey(e => e.PlayerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<SessionObjective>()
            .HasMany(o => o.Scores).WithOne(s => s.SessionObjective)
            .HasForeignKey(s => s.SessionObjectiveId).OnDelete(DeleteBehavior.Cascade);

        // Match log: no navigation on GameSession (kept out of the loaded graph), but cascade-deleted.
        b.Entity<SessionLogEntry>()
            .HasOne<GameSession>().WithMany()
            .HasForeignKey(l => l.SessionId).OnDelete(DeleteBehavior.Cascade);

        // Helpful lookups
        b.Entity<Player>().HasIndex(x => x.SessionId);
        b.Entity<PlayerStrategyCard>().HasIndex(x => new { x.SessionId, x.PlayerId });
        b.Entity<PlayerTechnology>().HasIndex(x => new { x.SessionId, x.PlayerId });
        b.Entity<PlayerPointEntry>().HasIndex(x => new { x.SessionId, x.PlayerId });
        b.Entity<SessionObjective>().HasIndex(x => x.SessionId);
        b.Entity<StrategyCardState>().HasIndex(x => new { x.SessionId, x.StrategyCardId }).IsUnique();
        b.Entity<AgendaVote>().HasIndex(x => new { x.SessionId, x.PlayerId }).IsUnique();
        b.Entity<SessionLogEntry>().HasIndex(x => new { x.SessionId, x.TimestampUtc });

        // ---- Bug reports (same reasoning: no relationship to Sessions, so they outlive them) ----
        // Indexed on "unread first, newest first", which is the only way the Ops tool ever reads them.
        b.Entity<BugReport>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<BugReport>().HasIndex(x => new { x.IsRead, x.CreatedAtUtc });

        // ---- Session summaries (survive the session's auto-wipe: no relationship to Sessions) ----
        b.Entity<SessionSummary>().HasIndex(x => x.SessionId).IsUnique();  // re-recording updates in place
        b.Entity<SessionSummary>().HasIndex(x => x.CreatedAtUtc);
        b.Entity<SessionSummary>()
            .HasMany(x => x.Players).WithOne(p => p.Summary)
            .HasForeignKey(p => p.SessionSummaryId).OnDelete(DeleteBehavior.Cascade);
        // The archived statistics hang off the SUMMARY, not off the session: by the time anyone reads
        // them the session — and with it the match log they were computed from — is gone.
        b.Entity<SessionSummary>()
            .HasMany(x => x.Rounds).WithOne(r => r.Summary)
            .HasForeignKey(r => r.SessionSummaryId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SessionSummary>()
            .HasMany(x => x.Phases).WithOne(p => p.Summary)
            .HasForeignKey(p => p.SessionSummaryId).OnDelete(DeleteBehavior.Cascade);
        // Looking a finished game up by its join code is the whole point of the read endpoint, so it gets
        // an index. NOT unique: a code is freed when its session is wiped and can legitimately come round
        // again, and the older summary must not be overwritten or refused because of it.
        b.Entity<SessionSummary>().HasIndex(x => x.JoinCode);
    }
}
