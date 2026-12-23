using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;
using Tauchplaetze.Core.Features.FillingStations.Sources;
using Tauchplaetze.Core.Features.Forecasts;

namespace Tauchplaetze.Core.Features.FillingStations;

internal class FillingStationsModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        ForecastsModule.AddSourceClient<SwisstopoCantonClient>(services, "https://api3.geo.admin.ch/");
        services.AddSingleton<PublicFillingStations>();
    }
}
