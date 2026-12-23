using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.FillingStations;

internal class FillingStationsModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddSingleton<PublicFillingStations>();
    }
}
