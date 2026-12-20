using Microsoft.Extensions.Options;

namespace Tauchplaetze.Core.Features.Accounts;

/// <summary>
/// Höchstens <see cref="AccountsOptions.RegistrationMailsPerHour"/> Mails aus Registrierungen innert einer Stunde, über alle Clients (`cms.md`, «Schutz der Konten»).
/// Zählt nur im Arbeitsspeicher (eine Instanz, `infrastructure.md`).
/// </summary>
internal class RegistrationMailLimit(IOptions<AccountsOptions> options, TimeProvider time)
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private readonly Lock gate = new();

    private readonly Queue<DateTimeOffset> started = new();

    /// <summary>True, wenn noch eine Mail gehen darf. Zählt sie dann mit.</summary>
    public bool TryStart()
    {
        lock (gate)
        {
            var now = time.GetUtcNow();
            while (started.TryPeek(out var oldest) && now - oldest >= Window)
            {
                started.Dequeue();
            }

            if (started.Count >= options.Value.RegistrationMailsPerHour)
            {
                return false;
            }

            started.Enqueue(now);
            return true;
        }
    }
}
