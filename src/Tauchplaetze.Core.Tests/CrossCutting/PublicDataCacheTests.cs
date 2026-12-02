using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.CrossCutting;

/// <remarks>Ohne Datenbank: Das Laden ist eine steuerbare Task, der <see cref="TauchplaetzeDbContext"/> öffnet nie eine Verbindung.</remarks>
public class PublicDataCacheTests
{
    private readonly PublicDataCache cache = Create();

    private int loads;

    [Fact]
    public async Task Fragen_zwei_Anfragen_gleichzeitig_denselben_Eintrag_laedt_nur_eine()
    {
        // Arrange
        var source = new TaskCompletionSource<int>();
        var first = Get(source.Task);
        var second = Get(source.Task);

        // Act
        source.SetResult(1);

        // Assert
        Assert.Equal((1, 1), (await first, await second));
        Assert.Equal(1, loads);
    }

    [Fact]
    public async Task Wird_ein_Tag_waehrend_des_Ladens_geleert_laedt_die_naechste_Anfrage_neu()
    {
        // Arrange
        var source = new TaskCompletionSource<int>();
        var during = Get(source.Task);
        await cache.Evict(PublicCacheTags.Discharge, TestContext.Current.CancellationToken);
        source.SetResult(1);

        // Act
        var after = await Get(Task.FromResult(2));

        // Assert
        Assert.Equal((1, 2), (await during, after));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Scheitert_das_Laden_laedt_die_naechste_Anfrage_neu_auch_wenn_niemand_mehr_wartete(bool waiterCancelled)
    {
        // Arrange
        var source = new TaskCompletionSource<int>();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var failing = Get(source.Task, cancel.Token);
        if (waiterCancelled)
        {
            await cancel.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => failing);
        }

        source.SetException(new TimeoutException());
        await Assert.ThrowsAnyAsync<Exception>(() => failing);

        // Act
        var retry = await Get(Task.FromResult(2));

        // Assert
        Assert.Equal(2, retry);
        Assert.Equal(2, loads);
    }

    private Task<int> Get(Task<int> load, CancellationToken? ct = null) =>
        cache.Get("discharge:2091", [PublicCacheTags.Discharge], (_, _, _) =>
        {
            Interlocked.Increment(ref loads);
            return load;
        }, ct ?? TestContext.Current.CancellationToken);

    private static PublicDataCache Create()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TauchplaetzeDbContext>(o => o.UseSqlServer("Server=unused"));
        return new PublicDataCache(
            new MemoryCache(new MemoryCacheOptions()),
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            new FixedTime(FixedTime.SpikeDay),
            Options.Create(new PublicCacheOptions { Minutes = 60 }));
    }
}
