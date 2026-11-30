using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;
using Tauchplaetze.Core.Features.Forecasts;

namespace Tauchplaetze.Core.Features.Terrain;

internal class TerrainModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddScoped<TerrainBacklog>();
        services.AddScoped<ITerrainStore, BlobTerrainStore>();
        ForecastsModule.AddSourceClient<SwisstopoTerrainSource>(services, "https://data.geo.admin.ch/");
        services.AddScoped<ITerrainSource>(provider => provider.GetRequiredService<SwisstopoTerrainSource>());
    }
}
