using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.Analytics.Commands;

/// <summary>
/// Addiert die gesammelten Zahlen als Summen pro Tag, Stunde und Minute in die Datenbank (Story 011, «Speicher», Story 012). Gibt die Anzahl Tage zurück.
/// Löscht Minuten, die älter sind als <see cref="AnalyticsRules.MinuteRetention"/>.
/// Jeder MERGE gruppiert seine Quelle: Keys, die nur SQL Server gleich sieht (Collation, varchar), fasst er so zusammen.
/// </summary>
public record FlushUsageCommand;

internal class FlushUsageHandler(TauchplaetzeDbContext dbContext, UsageCollector collector, TimeProvider time, ILogger<FlushUsageHandler> logger) : ICommandHandler<FlushUsageCommand, int>
{
    private const string Sql = """
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        MERGE [UsageDays] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], SUM([Visitors]) AS [Visitors], SUM([PageViews]) AS [PageViews], SUM([BotHits]) AS [BotHits], SUM([BotNotFound]) AS [BotNotFound] FROM OPENJSON({0}) WITH ([Date] date, [Visitors] int, [PageViews] int, [BotHits] int, [BotNotFound] int) GROUP BY [Date]) AS s
        ON t.[Date] = s.[Date]
        WHEN MATCHED THEN UPDATE SET [Visitors] = t.[Visitors] + s.[Visitors], [PageViews] = t.[PageViews] + s.[PageViews],
            [BotHits] = t.[BotHits] + s.[BotHits], [BotNotFound] = t.[BotNotFound] + s.[BotNotFound]
        WHEN NOT MATCHED THEN INSERT ([Date], [Visitors], [PageViews], [BotHits], [BotNotFound]) VALUES (s.[Date], s.[Visitors], s.[PageViews], s.[BotHits], s.[BotNotFound]);
        MERGE [UsagePages] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Kind], [Key], [Language], SUM([Count]) AS [Count] FROM OPENJSON({1}) WITH ([Date] date, [Kind] varchar(20), [Key] varchar(120), [Language] varchar(2), [Count] int) GROUP BY [Date], [Kind], [Key], [Language]) AS s
        ON t.[Date] = s.[Date] AND t.[Kind] = s.[Kind] AND t.[Key] = s.[Key] AND t.[Language] = s.[Language]
        WHEN MATCHED THEN UPDATE SET [Views] = t.[Views] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Kind], [Key], [Language], [Views]) VALUES (s.[Date], s.[Kind], s.[Key], s.[Language], s.[Count]);
        MERGE [UsageSources] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Name], SUM([Count]) AS [Count] FROM OPENJSON({2}) WITH ([Date] date, [Name] varchar(100), [Count] int) GROUP BY [Date], [Name]) AS s
        ON t.[Date] = s.[Date] AND t.[Source] = s.[Name]
        WHEN MATCHED THEN UPDATE SET [Visitors] = t.[Visitors] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Source], [Visitors]) VALUES (s.[Date], s.[Name], s.[Count]);
        MERGE [UsageDevices] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Name], SUM([Count]) AS [Count] FROM OPENJSON({3}) WITH ([Date] date, [Name] varchar(10), [Count] int) GROUP BY [Date], [Name]) AS s
        ON t.[Date] = s.[Date] AND t.[Device] = s.[Name]
        WHEN MATCHED THEN UPDATE SET [Visitors] = t.[Visitors] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Device], [Visitors]) VALUES (s.[Date], s.[Name], s.[Count]);
        MERGE [UsageBots] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Name], SUM([Count]) AS [Count] FROM OPENJSON({4}) WITH ([Date] date, [Name] varchar(40), [Count] int) GROUP BY [Date], [Name]) AS s
        ON t.[Date] = s.[Date] AND t.[Bot] = s.[Name]
        WHEN MATCHED THEN UPDATE SET [Hits] = t.[Hits] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Bot], [Hits]) VALUES (s.[Date], s.[Name], s.[Count]);
        MERGE [UsageNotFound] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Name], SUM([Count]) AS [Count] FROM OPENJSON({5}) WITH ([Date] date, [Name] nvarchar(200), [Count] int) GROUP BY [Date], [Name]) AS s
        ON t.[Date] = s.[Date] AND t.[Path] = s.[Name]
        WHEN MATCHED THEN UPDATE SET [Hits] = t.[Hits] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Path], [Hits]) VALUES (s.[Date], s.[Name], s.[Count]);
        MERGE [UsageMinutes] WITH (HOLDLOCK) AS t
        USING (SELECT [Minute], SUM([PageViews]) AS [PageViews], SUM([Visitors]) AS [Visitors], SUM([BotHits]) AS [BotHits], SUM([BotNotFound]) AS [BotNotFound], SUM([NotFound]) AS [NotFound], SUM([Requests]) AS [Requests], SUM([Errors]) AS [Errors] FROM OPENJSON({6}) WITH ([Minute] datetime2(0), [PageViews] int, [Visitors] int, [BotHits] int, [BotNotFound] int, [NotFound] int, [Requests] int, [Errors] int) GROUP BY [Minute]) AS s
        ON t.[Minute] = s.[Minute]
        WHEN MATCHED THEN UPDATE SET [PageViews] = t.[PageViews] + s.[PageViews], [Visitors] = t.[Visitors] + s.[Visitors],
            [BotHits] = t.[BotHits] + s.[BotHits], [BotNotFound] = t.[BotNotFound] + s.[BotNotFound], [NotFound] = t.[NotFound] + s.[NotFound],
            [Requests] = t.[Requests] + s.[Requests], [Errors] = t.[Errors] + s.[Errors]
        WHEN NOT MATCHED THEN INSERT ([Minute], [PageViews], [Visitors], [BotHits], [BotNotFound], [NotFound], [Requests], [Errors])
            VALUES (s.[Minute], s.[PageViews], s.[Visitors], s.[BotHits], s.[BotNotFound], s.[NotFound], s.[Requests], s.[Errors]);
        MERGE [UsageHours] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Hour], SUM([Visitors]) AS [Visitors], SUM([PageViews]) AS [PageViews] FROM OPENJSON({7}) WITH ([Date] date, [Hour] tinyint, [Visitors] int, [PageViews] int) GROUP BY [Date], [Hour]) AS s
        ON t.[Date] = s.[Date] AND t.[Hour] = s.[Hour]
        WHEN MATCHED THEN UPDATE SET [Visitors] = t.[Visitors] + s.[Visitors], [PageViews] = t.[PageViews] + s.[PageViews]
        WHEN NOT MATCHED THEN INSERT ([Date], [Hour], [Visitors], [PageViews]) VALUES (s.[Date], s.[Hour], s.[Visitors], s.[PageViews]);
        MERGE [UsageHourSources] WITH (HOLDLOCK) AS t
        USING (SELECT [Date], [Hour], [Name], SUM([Count]) AS [Count] FROM OPENJSON({8}) WITH ([Date] date, [Hour] tinyint, [Name] varchar(100), [Count] int) GROUP BY [Date], [Hour], [Name]) AS s
        ON t.[Date] = s.[Date] AND t.[Hour] = s.[Hour] AND t.[Source] = s.[Name]
        WHEN MATCHED THEN UPDATE SET [Visitors] = t.[Visitors] + s.[Count]
        WHEN NOT MATCHED THEN INSERT ([Date], [Hour], [Source], [Visitors]) VALUES (s.[Date], s.[Hour], s.[Name], s.[Count]);
        DELETE FROM [UsageMinutes] WHERE [Minute] < {9};
        COMMIT;
        """;

    public async Task<int> Handle(FlushUsageCommand command, CancellationToken ct = default)
    {
        var batch = collector.TakeBatch();
        if (batch.Count == 0)
        {
            return 0;
        }

        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(Sql,
            [
                Json(batch.Select(d => new { d.Date, d.Visitors, d.PageViews, d.BotHits, d.BotNotFound })),
                Json(batch.SelectMany(d => d.Pages.Select(p => new { d.Date, Kind = p.Key.Kind.ToString(), p.Key.Key, p.Key.Language, Count = p.Value }))),
                Json(Counts(batch, d => d.Sources)),
                Json(Counts(batch, d => d.Devices.ToDictionary(e => e.Key.ToString(), e => e.Value))),
                Json(Counts(batch, d => d.Bots)),
                Json(Counts(batch, d => d.NotFound)),
                Json(batch.SelectMany(d => d.Minutes.Select(m => new
                {
                    Minute = m.Key.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    m.Value.PageViews,
                    m.Value.Visitors,
                    m.Value.BotHits,
                    m.Value.BotNotFound,
                    m.Value.NotFound,
                    m.Value.Requests,
                    m.Value.Errors,
                }))),
                Json(batch.SelectMany(d => d.Hours.Select(h => new { d.Date, Hour = h.Key, h.Value.Visitors, h.Value.PageViews }))),
                Json(batch.SelectMany(d => d.Hours.SelectMany(h => h.Value.Sources.Select(s => new { d.Date, Hour = h.Key, Name = s.Key, Count = s.Value })))),
                (time.GetUtcNow() - AnalyticsRules.MinuteRetention).UtcDateTime,
            ], ct);
        }
        catch when (ct.IsCancellationRequested)
        {
            collector.Restore(batch);
            throw;
        }
        catch
        {
            if (!collector.Failed(batch))
            {
                logger.LogWarning("Usage batch dropped after {Attempts} failed flushes", AnalyticsRules.FlushAttempts);
            }

            throw;
        }

        collector.Written();
        return batch.Count;
    }

    private static IEnumerable<object> Counts(IReadOnlyList<DayCounts> batch, Func<DayCounts, Dictionary<string, int>> select) =>
        batch.SelectMany(d => select(d).Select(e => new { d.Date, Name = e.Key, Count = e.Value }));

    private static string Json<T>(IEnumerable<T> rows) => JsonSerializer.Serialize(rows);
}
