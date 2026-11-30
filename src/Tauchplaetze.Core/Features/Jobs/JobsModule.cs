using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Jobs;

internal class JobsModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddSingleton<JobActivity>();
    }
}
