using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Web.Features.Susv;

namespace Tauchplaetze.Web.Tests;

public class SusvWorkerTests
{
    [Theory]
    [InlineData(true, true, false, 0, JobOutcome.Skipped, false, false)]
    [InlineData(true, false, false, 0, JobOutcome.Succeeded, false, true)]
    [InlineData(false, true, false, 0, JobOutcome.Succeeded, true, false)]
    [InlineData(false, false, true, 0, JobOutcome.Partial, true, false)]
    [InlineData(false, false, false, 1, JobOutcome.Partial, true, true)]
    public void Der_Job_meldet_nur_Zaehler_des_Teils_der_lief_und_eine_fehlende_Sprache_als_teilweise_gelungen(
        bool entriesLocked, bool stationsNotDue, bool stationsFailed, int missingCultures, JobOutcome expected, bool withEntries, bool withStations)
    {
        // Arrange
        var entries = new ImportSusvEntriesResult(entriesLocked ? 0 : 40, 0, 0, 0, 0, Locked: entriesLocked);
        var stations = new ImportSusvFillingStationsResult(52, 0, 0, Failed: stationsFailed, NotDue: stationsNotDue, MissingCultures: [.. Enumerable.Repeat("it", missingCultures)]);

        // Act
        var result = SusvWorker.Outcome(entries, stations);

        // Assert
        Assert.Equal((expected, withEntries, withStations), (result.Outcome, result.Counters.ContainsKey("entries"), result.Counters.ContainsKey("stations")));
    }
}
