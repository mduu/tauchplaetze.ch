using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Analytics.Commands;
using Tauchplaetze.Core.Features.Contact.Commands;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.Forecasts.Commands;
using Tauchplaetze.Core.Features.Jobs.Commands;
using Tauchplaetze.Core.Features.Mail.Commands;
using Tauchplaetze.Core.Features.Media.Commands;
using Tauchplaetze.Core.Features.Operations.Commands;
using Tauchplaetze.Core.Features.Social.Commands;
using Tauchplaetze.Core.Features.Terrain.Commands;
using Tauchplaetze.Core.Features.Translations.Commands;

namespace Tauchplaetze.Core.CrossCutting.Caching;

/// <summary>
/// Leert nach jedem Command, der öffentliche Seiten ändern kann, alle Caches für öffentliche Seiten (<see cref="IPublicCache"/>). Standard: alles.
/// Ein vergessener Command leert so zu viel, nie zu wenig. Ausgenommen sind nur Commands, die keine öffentliche Seite ändern.
/// </summary>
public static class CommandCacheEviction
{
    private static readonly HashSet<Type> WithoutPublicChange =
    [
        typeof(SignInCommand),
        typeof(SignInWithPasskeyCommand),
        typeof(AddPasskeyCommand),
        typeof(RemovePasskeyCommand),
        typeof(PublishInstagramCommand),
        typeof(RegisterCommand),
        typeof(ConfirmEmailCommand),
        typeof(RequestPasswordResetCommand),
        typeof(SendPasswordResetCommand),
        typeof(ResetPasswordCommand),
        typeof(SetPreferredCultureCommand),
        typeof(DeleteUnconfirmedAccountsCommand),
        typeof(SendContactMessageCommand),
        typeof(StartForecastRunCommand),
        typeof(ProcessMailQueueCommand),
        typeof(CheckDeadLettersCommand),
        typeof(DeleteDeadLettersCommand),
        typeof(ReplayDeadLettersCommand),
        typeof(CreateMailQueuesCommand),
        typeof(UploadMediaCommand),
        typeof(PurgeUnusedMediaCommand),
        typeof(MigrateDatabaseCommand),
        typeof(BackfillFirstDescribedCommand),
        typeof(TranslateSiteTextCommand),
        typeof(TranslateStationTextsCommand),
        typeof(RecalculateTerrainCommand),
        typeof(BeginJobRunCommand),
        typeof(EndJobRunCommand),
        typeof(RecordPageRequestCommand),
        typeof(FlushUsageCommand),
        typeof(RecordResponseCommand),
        typeof(RecordAppStartCommand),
    ];

    /// <summary>Der Tag, den ein Command aus den Caches nimmt. Null: keiner.</summary>
    public static string? TagFor(Type command) => command switch
    {
        _ when command == typeof(ImportDischargeCommand) => PublicCacheTags.Discharge,
        _ when command == typeof(ImportLakeLevelsCommand) => PublicCacheTags.LakeLevel,
        _ when WithoutPublicChange.Contains(command) => null,
        _ => PublicCacheTags.All,
    };

    /// <summary>
    /// Umhüllt jeden angemeldeten Command Handler. Der Core ruft das beim Anmelden auf, Tests nach dem Ersetzen eines Handlers.
    /// Bereits umhüllte Handler (Factory) bleiben unverändert.
    /// </summary>
    public static IServiceCollection EvictPublicCachesAfterCommands(this IServiceCollection services)
    {
        for (var i = 0; i < services.Count; i++)
        {
            var descriptor = services[i];
            if (IsCommandHandler(descriptor.ServiceType) && descriptor.ImplementationFactory is null && !descriptor.IsKeyedService)
            {
                services[i] = Wrap(descriptor);
            }
        }

        return services;
    }

    private static bool IsCommandHandler(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommandHandler<,>);

    private static ServiceDescriptor Wrap(ServiceDescriptor descriptor)
    {
        var arguments = descriptor.ServiceType.GetGenericArguments();
        var wrapper = typeof(EvictingCommandHandler<,>).MakeGenericType(arguments);
        return new ServiceDescriptor(descriptor.ServiceType, provider =>
        {
            var inner = descriptor.ImplementationInstance
                ?? ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!);
            return ActivatorUtilities.CreateInstance(provider, wrapper, inner, TagFor(arguments[0]) ?? "");
        }, descriptor.Lifetime);
    }

    /// <remarks>Leert zuerst den Daten-Cache: Sonst kann eine Seite dazwischen aus alten Daten in den Output Cache rendern.</remarks>
    private sealed class EvictingCommandHandler<TCommand, TResult>(ICommandHandler<TCommand, TResult> inner, string tag, IEnumerable<IPublicCache> caches)
        : ICommandHandler<TCommand, TResult>
    {
        /// <remarks>
        /// Leert auch nach einer Exception: Der Command kann vorher schon einen Teil gespeichert haben.
        /// Meldet das Ergebnis keine Änderung (<see cref="IPublicChange"/>), bleiben die Caches.
        /// </remarks>
        public async Task<TResult> Handle(TCommand command, CancellationToken ct = default)
        {
            TResult result;
            try
            {
                result = await inner.Handle(command, ct);
            }
            catch
            {
                await Evict();
                throw;
            }

            if (result is not IPublicChange { ChangedPublicPages: false })
            {
                await Evict();
            }

            return result;
        }

        private async Task Evict()
        {
            if (tag.Length == 0)
            {
                return;
            }

            foreach (var cache in caches.OrderBy(c => c is PublicDataCache ? 0 : 1))
            {
                await cache.Evict(tag, CancellationToken.None);
            }
        }
    }
}
