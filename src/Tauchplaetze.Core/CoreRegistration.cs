using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.CrossCutting.Mail;
using Tauchplaetze.Core.CrossCutting.Modules;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core;

/// <summary>Meldet den Core bei einem Host an. Die Fassaden rufen nur diese Methode.</summary>
public static class CoreRegistration
{
    /// <summary>Name des Connection Strings der Datenbank (Aspire-Ressource).</summary>
    public const string DatabaseConnectionName = "tauchplaetze";

    /// <summary>Name des Connection Strings von Blob Storage (Aspire-Ressource).</summary>
    public const string BlobsConnectionName = "blobs";

    /// <summary>Name des Connection Strings der Storage Queues (Aspire-Ressource, Mail-Queue).</summary>
    public const string QueuesConnectionName = "queues";

    /// <summary>Meldet Datenbank, Handler und die Module aller Slices an.</summary>
    public static IHostApplicationBuilder AddTauchplaetzeCore(this IHostApplicationBuilder builder)
    {
        KeyVaultReferences.EnsureResolved(builder.Configuration);

        var connectionString = builder.Configuration.GetConnectionString(DatabaseConnectionName)
            ?? throw new InvalidOperationException($"Connection String «{DatabaseConnectionName}» fehlt.");

        builder.Services.AddDbContext<TauchplaetzeDbContext>(options => options.UseTauchplaetzeSqlServer(connectionString));
        builder.EnrichSqlServerDbContext<TauchplaetzeDbContext>();
        builder.AddAzureBlobServiceClient(BlobsConnectionName);
        builder.AddAzureQueueServiceClient(QueuesConnectionName);

        builder.Services.AddOptions<MailOptions>()
            .Bind(builder.Configuration.GetSection(MailOptions.Section))
            .Validate(o => !o.SendsPasswordWithoutTls, "Mail:UseTls must be true when Mail:UserName is set.")
            .ValidateOnStart();
        builder.Services.Configure<PublicSiteOptions>(builder.Configuration.GetSection(PublicSiteOptions.Section));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddHandlers(typeof(CoreRegistration).Assembly);
        builder.Services.AddCoreModules(typeof(CoreRegistration).Assembly);
        builder.Services.Configure<PublicCacheOptions>(builder.Configuration.GetSection(PublicCacheOptions.Section));
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<PublicDataCache>();
        builder.Services.AddSingleton<IPublicCache>(provider => provider.GetRequiredService<PublicDataCache>());
        builder.Services.AddSingleton<PublicHydroData>();
        builder.Services.AddSingleton<PublicSusvData>();
        builder.Services.EvictPublicCachesAfterCommands();

        return builder;
    }
}
