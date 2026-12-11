using Microsoft.EntityFrameworkCore;
using Ti4Companion.ApiService.Data;
using Ti4Companion.Shared;

namespace Ti4Companion.ApiService.Services;

/// <summary>
/// Background worker that deletes inactive sessions. Each session is wiped once it has been idle
/// for longer than its own <see cref="GameSession.RetentionHours"/> (configurable per session), except
/// that a <see cref="GameSession.Paused"/> session gets the longer <c>Ti4:PausedRetentionHours</c>
/// window — a pause means an interrupted game somebody intends to resume.
/// At this scale the session table is tiny, so we load and filter in memory to avoid provider-
/// specific date arithmetic.
/// </summary>
public class SessionCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration config,
    ILogger<SessionCleanupWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let startup migration/seed finish first.
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        // One line in the journal so the active windows are visible without reading the config file.
        logger.LogInformation(
            "Session cleanup active: default {DefaultHours} h after last activity, paused {PausedHours} h, " +
            "archived matches {SummaryDays} d, checked every {Minutes} min",
            config.GetValue("Ti4:DefaultRetentionHours", GameRules.DefaultRetentionHours),
            config.GetValue("Ti4:PausedRetentionHours", GameRules.PausedRetentionHours),
            config.GetValue("Ti4:SummaryRetentionDays", GameRules.SummaryRetentionDays),
            Interval.TotalMinutes);

        using var timer = new PeriodicTimer(Interval);
        do
        {
            await CleanupAsync(stoppingToken);
        }
        while (await SafeWaitAsync(timer, stoppingToken));
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ti4DbContext>();

            var now = DateTimeOffset.UtcNow;
            var pausedHours = config.GetValue("Ti4:PausedRetentionHours", GameRules.PausedRetentionHours);
            // Load the graph: a session about to be deleted is summarised first, which needs its players
            // and objectives. Stale sessions are a handful at a time, so the extra joins are cheap.
            var all = await db.Sessions
                .Include(s => s.Players).ThenInclude(p => p.Technologies)
                .Include(s => s.Players).ThenInclude(p => p.PointEntries)
                .Include(s => s.Objectives).ThenInclude(o => o.Scores)
                .ToListAsync(ct);
            var stale = all
                .Where(s =>
                {
                    var hours = RetentionHoursFor(s, pausedHours);
                    return hours > 0 && s.LastActivityUtc.AddHours(hours) < now;
                })
                .ToList();

            if (stale.Count > 0)
            {
                // Last chance to keep a record: the session and its log go away with the delete below.
                var recorded = 0;
                foreach (var s in stale)
                {
                    if (await SessionSummaryService.TryRecordAsync(db, s, ct)) recorded++;
                }

                db.Sessions.RemoveRange(stale);
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Auto-wiped {Count} inactive session(s), summarised {Recorded}: {Codes}",
                    stale.Count, recorded, string.Join(", ", stale.Select(s => s.JoinCode)));
            }

            await PurgeOldSummariesAsync(db, now, ct);
        }
        catch (OperationCanceledException) { /* shutting down */ }
        catch (Exception ex)
        {
            logger.LogError(ex, "Session cleanup failed");
        }
    }

    /// <summary>
    /// Drop archived matches older than <c>Ti4:SummaryRetentionDays</c> (0 = keep forever). A summary is
    /// readable by join code, so it is player names sitting on the box; a year is long enough to look up
    /// last autumn's game and short enough that the record does not accumulate without end.
    /// <para>
    /// ⚠️ The cut-off is applied IN MEMORY. EF cannot translate a <see cref="DateTimeOffset"/> comparison
    /// on SQLite (it is stored as TEXT) — the same reason the session sweep above materialises first.
    /// Only the id and the timestamp are read, so the query stays small however many summaries there are.
    /// </para></summary>
    private async Task PurgeOldSummariesAsync(Ti4DbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var days = config.GetValue("Ti4:SummaryRetentionDays", GameRules.SummaryRetentionDays);
        if (days <= 0) return;

        var cutoff = now.AddDays(-days);
        var expired = (await db.SessionSummaries
                .Select(s => new { s.Id, s.RecordedAtUtc, s.JoinCode })
                .ToListAsync(ct))
            .Where(s => s.RecordedAtUtc < cutoff)
            .ToList();
        if (expired.Count == 0) return;

        // The player, round and phase rows cascade off the summary, so removing the parents is enough.
        var ids = expired.Select(s => s.Id).ToList();
        db.SessionSummaries.RemoveRange(db.SessionSummaries.Where(s => ids.Contains(s.Id)));
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Purged {Count} archived match(es) older than {Days} days: {Codes}",
            expired.Count, days, string.Join(", ", expired.Select(s => s.JoinCode)));
    }

    /// <summary>
    /// Effective inactivity window for one session. A stored 0 means "never wipe" and always wins;
    /// otherwise a paused session is held for at least <paramref name="pausedHours"/>, never less than
    /// its own window.
    /// </summary>
    private static int RetentionHoursFor(GameSession session, int pausedHours) =>
        session.RetentionHours <= 0 ? 0
            : session.Paused ? Math.Max(session.RetentionHours, pausedHours)
            : session.RetentionHours;

    private static async Task<bool> SafeWaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }
}
