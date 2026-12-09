using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.Analytics.Commands;

/// <summary>
/// Schreibt die gesammelten Zahlen als Tagessummen in die Datenbank (Story 011, «Speicher»). Jede Row addiert ihren Zuwachs (Upsert).
/// Alle Tabellen gehen in einem Round Trip und einer Transaktion. Scheitert das Schreiben, bleiben die Zahlen für den nächsten Flush. Gibt die Anzahl Tage zurück.
/// Jeder MERGE gruppiert seine Quelle: Keys, die nur SQL Server gleich sieht (Collation, Zeichen ausserhalb von varchar), fasst er so zusammen.
/// </summary>
public record FlushUsageCommand;

internal class FlushUsageHandler(TauchplaetzeDbContext dbContext, UsageCollector collector, ILogger<FlushUsageHandler> logger) : ICommandHandler<FlushUsageCommand, int>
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
            ], ct);
        }
        catch
        {
            if (!collector.Restore(batch))
            {
                logger.LogWarning("Usage counts dropped after {Attempts} failed flushes", AnalyticsRules.FlushAttempts);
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
