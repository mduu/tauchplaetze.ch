using Tauchplaetze.Core.Features.Susv.Commands;

namespace Tauchplaetze.Core.Tests.Features.Susv;

public class SyncSusvResultTests
{
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void Der_Abgleich_leert_die_Caches_wenn_ein_Teil_lief_aber_nicht_wenn_beide_gesperrt_oder_nicht_faellig_waren(bool entriesLocked, bool stationsNotDue, bool expected)
    {
        // Arrange
        var result = new SyncSusvResult(new ImportSusvEntriesResult(40, 0, 0, 0, 0, Locked: entriesLocked), new ImportSusvFillingStationsResult(0, 0, 0, NotDue: stationsNotDue));

        // Act
        var changed = result.ChangedPublicPages;

        // Assert
        Assert.Equal(expected, changed);
    }
}
