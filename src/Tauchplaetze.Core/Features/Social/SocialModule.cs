using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Social;

internal class SocialModule : ICoreModule
{
    /// <remarks>
    /// Ohne Resilience Handler: Ein Retry auf <c>media_publish</c> kann einen zweiten Post erzeugen, wenn der erste schon entstanden ist.
    /// Ein Fehler wartet auf den nächsten Lauf des Jobs.
    /// </remarks>
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers ist experimentell, aber der einzige Weg, den Handler der Service Defaults pro Client zu entfernen.
    public void Register(IServiceCollection services)
    {
        services.AddOptions<InstagramOptions>().BindConfiguration(InstagramOptions.Section);
        services.AddSingleton<SocialFonts>();
        services.AddSingleton<SocialImageRenderer>();
        services.AddSingleton<ISocialImageStore, SocialImageStore>();
        services.AddSingleton<Echolot.IEcholotNews, Echolot.EmbeddedEcholotNews>();
        services.AddHttpClient<InstagramClient>(client => client.Timeout = TimeSpan.FromSeconds(60))
            .RedactLoggedHeaders(_ => true)
            .RemoveAllResilienceHandlers();
    }
#pragma warning restore EXTEXP0001
}
