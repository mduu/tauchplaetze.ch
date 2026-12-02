using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;

namespace Tauchplaetze.Core.Features.Contact;

internal class ContactModule : ICoreModule
{
    public void Register(IServiceCollection services)
    {
        services.AddOptions<ContactOptions>().BindConfiguration(ContactOptions.Section);
        services.AddOptions<ContactSpamOptions>().BindConfiguration(ContactSpamOptions.Section);
    }
}
