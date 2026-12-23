using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Editorial;

internal class EditorialModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddOptions<NotificationOptions>().BindConfiguration(NotificationOptions.Section);
        services.AddSingleton<IRevisionStore, BlobRevisionStore>();
        services.AddScoped<RevisionWriter>();
        services.AddScoped<FillingStationRevisionWriter>();
        services.AddScoped<AccountRevisions>();
        services.AddScoped<EditorialNotifications>();
        services.AddScoped<RevisionNames>();
    }
}
