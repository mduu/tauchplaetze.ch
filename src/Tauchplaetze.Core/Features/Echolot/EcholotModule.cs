using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Echolot;

internal class EcholotModule : ICoreModule
{
    public void Register(IServiceCollection services) => services.AddSingleton<IEcholotNews, EmbeddedEcholotNews>();
}
