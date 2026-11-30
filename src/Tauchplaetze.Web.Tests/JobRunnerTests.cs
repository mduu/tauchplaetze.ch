using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Jobs;
using Tauchplaetze.Core.Features.Jobs.Commands;
using Tauchplaetze.Web.CrossCutting.Jobs;

namespace Tauchplaetze.Web.Tests;

public class JobRunnerTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeQuery<BeginJobRunCommand, DateTimeOffset> begin = new(_ => Start);

    private readonly FakeQuery<EndJobRunCommand, Unit> end = new(_ => Unit.Value);

    [Fact]
    public async Task Ein_Fehler_im_Lauf_wird_als_Fehler_gemeldet_und_geht_an_den_Worker_zurueck()
    {
        // Arrange
        var runner = Runner();

        // Act
        var thrown = await Record.ExceptionAsync(() => runner.Run(JobName.Discharge, (_, _) => throw new TimeoutException("BAFU antwortet nicht"), CancellationToken.None));

        // Assert
        Assert.IsType<TimeoutException>(thrown);
        Assert.Equal((JobName.Discharge, Start), (end.LastQuery!.Job, end.LastQuery.StartedAt));
        Assert.Equal((JobOutcome.Failed, "BAFU antwortet nicht"), (end.LastQuery.Result.Outcome, end.LastQuery.Result.Error));
    }

    [Fact]
    public async Task Kann_der_Lauf_nicht_gemeldet_werden_laeuft_der_Job_trotzdem()
    {
        // Arrange
        end.Answer = _ => throw new InvalidOperationException("Datenbank weg");
        var runner = Runner();
        var ran = false;

        // Act
        var thrown = await Record.ExceptionAsync(() => runner.Run(JobName.Terrain, (_, _) =>
        {
            ran = true;
            return Task.FromResult(JobResult.Done(("checked", 1)));
        }, CancellationToken.None));

        // Assert
        Assert.Null(thrown);
        Assert.True(ran);
    }

    private JobRunner Runner()
    {
        var services = new ServiceCollection()
            .AddSingleton<ICommandHandler<BeginJobRunCommand, DateTimeOffset>>(begin)
            .AddSingleton<ICommandHandler<EndJobRunCommand, Unit>>(end)
            .BuildServiceProvider();
        return new JobRunner(services.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System, NullLogger<JobRunner>.Instance);
    }
}
