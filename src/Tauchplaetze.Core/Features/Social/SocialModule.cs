using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Social;

internal class SocialModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddOptions<InstagramOptions>().BindConfiguration(InstagramOptions.Section);
        services.AddSingleton<SocialFonts>();
        services.AddSingleton<SocialImageRenderer>();
        services.AddSingleton<ISocialImageStore, SocialImageStore>();
        services.AddScoped<InstagramTokens>();
        services.AddHttpClient<InstagramClient>(client => client.Timeout = TimeSpan.FromSeconds(60));
    }
}
