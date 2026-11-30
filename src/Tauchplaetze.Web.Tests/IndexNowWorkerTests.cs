using System.Net;
using Tauchplaetze.Core.Features.IndexNow.Commands;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Web.Features.IndexNow;

namespace Tauchplaetze.Web.Tests;

public class IndexNowWorkerTests
{
    [Theory]
    [InlineData(0, null, JobOutcome.Idle)]
    [InlineData(3, HttpStatusCode.OK, JobOutcome.Succeeded)]
    [InlineData(0, HttpStatusCode.TooManyRequests, JobOutcome.Failed)]
    [InlineData(3, HttpStatusCode.InternalServerError, JobOutcome.Failed)]
    public void Ein_Fehlerstatus_zaehlt_als_Fehler_auch_wenn_die_URLs_fuer_einen_Retry_zurueck_in_die_Queue_gingen(int urls, HttpStatusCode? status, JobOutcome expected)
    {
        // Arrange
        var result = new SubmitIndexNowResult(urls, status);

        // Act
        var outcome = IndexNowWorker.Outcome(result).Outcome;

        // Assert
        Assert.Equal(expected, outcome);
    }
}
