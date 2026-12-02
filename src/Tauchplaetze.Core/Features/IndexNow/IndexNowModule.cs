using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.IndexNow;

internal class IndexNowModule : ICoreModule
{
    private const string UserAgent = "tauchplaetze.ch/1.0 (+https://tauchplaetze.ch)";

    public void Register(IServiceCollection services)
    {
        services.AddOptions<IndexNowOptions>()
            .BindConfiguration(IndexNowOptions.Section)
            .Validate(o => o.HasValidKey, "IndexNow:Key must have 32-128 characters of letters, digits and '-'.")
            .ValidateOnStart();
        services.AddSingleton<IndexNowOutbox>();
        services.AddHttpClient<IndexNowClient>(client => client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent));
    }
}
