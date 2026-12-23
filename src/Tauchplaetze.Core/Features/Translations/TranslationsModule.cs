using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Translations;

internal class TranslationsModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddOptions<TranslationOptions>().BindConfiguration(TranslationOptions.Section);
        services.AddScoped<TranslationQuota>();
        services.AddScoped<MachineTranslator>();
        services.AddSingleton<ITextTranslator, ClaudeTextTranslator>();
    }
}
