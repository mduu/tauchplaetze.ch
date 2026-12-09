using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Analytics;

internal class AnalyticsModule : ICoreModule
{
    public void Register(IServiceCollection services) => services.AddSingleton<UsageCollector>();
}
