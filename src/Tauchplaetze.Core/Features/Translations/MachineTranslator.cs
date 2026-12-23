using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Translations;

/// <summary>Die übersetzten Felder oder ein Fehler.</summary>
internal record MachineTranslationReply(IReadOnlyDictionary<string, string>? Fields, TranslationError? Error);

/// <summary>Übersetzt die Felder eines Platzes oder einer Füllstation, mit Cache, Limit und Budget (`cms.md`, «Automatisch übersetzen»).</summary>
internal class MachineTranslator(
    TauchplaetzeDbContext dbContext,
    AccountRoles roles,
    TranslationQuota quota,
    ITextTranslator translator,
    TimeProvider time,
    ILogger<MachineTranslator> logger)
{
    /// <param name="resultHashOf">Hash der Übersetzung, an dem das Speichern sie wiedererkennt.</param>
    public async Task<MachineTranslationReply> Translate(
        string userId, string sourceCulture, string targetCulture, IReadOnlyDictionary<string, string> source, bool isValid,
        Func<IReadOnlyDictionary<string, string>, string> resultHashOf, CancellationToken ct)
    {
        var rights = await roles.Of(userId);
        if (!rights.CanWrite)
        {
            return Fail(TranslationError.NotAllowed);
        }

        if (!SiteTextFields.Cultures.Contains(sourceCulture) || !SiteTextFields.Cultures.Contains(targetCulture) || sourceCulture == targetCulture || !isValid)
        {
            return Fail(TranslationError.InvalidInput);
        }

        var sourceHash = SiteTextFields.HashOf(sourceCulture, source, $"{targetCulture}|{translator.Version}");
        var cached = await dbContext.MachineTranslations.AsNoTracking().Where(t => t.SourceHash == sourceHash).Select(t => t.ResultJson).FirstOrDefaultAsync(ct);
        if (cached is not null)
        {
            return new MachineTranslationReply(JsonSerializer.Deserialize<Dictionary<string, string>>(cached)!, null);
        }

        if (await quota.Check(userId, rights, ct) is { } error)
        {
            return Fail(error);
        }

        var reply = await Call(sourceCulture, targetCulture, source, ct);
        if (reply is null)
        {
            return Fail(TranslationError.Failed);
        }

        var result = IsComplete(source, reply.Fields) ? reply.Fields! : null;
        dbContext.MachineTranslations.Add(new MachineTranslation
        {
            Id = Guid.CreateVersion7(),
            RequestedBy = userId,
            CreatedAt = time.GetUtcNow(),
            SourceCulture = sourceCulture,
            TargetCulture = targetCulture,
            SourceHash = result is null ? SiteTextFields.NoHash : sourceHash,
            ResultHash = result is null ? SiteTextFields.NoHash : resultHashOf(result),
            ResultJson = JsonSerializer.Serialize(result ?? new Dictionary<string, string>()),
            Model = translator.Version,
            InputTokens = reply.InputTokens,
            OutputTokens = reply.OutputTokens,
        });
        await dbContext.SaveChangesAsync(ct);
        return result is null ? Fail(TranslationError.Failed) : new MachineTranslationReply(result, null);
    }

    private static MachineTranslationReply Fail(TranslationError error) => new(null, error);

    private async Task<TranslatorReply?> Call(string sourceCulture, string targetCulture, IReadOnlyDictionary<string, string> source, CancellationToken ct)
    {
        try
        {
            return await translator.Translate(sourceCulture, targetCulture, source, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Machine translation {Source} to {Target} failed", sourceCulture, targetCulture);
            return null;
        }
    }

    /// <summary>Jedes Feld der Quelle ist übersetzt, kein anderes, und das Markdown hat dieselbe Struktur.</summary>
    private static bool IsComplete(IReadOnlyDictionary<string, string> source, IReadOnlyDictionary<string, string>? translated) =>
        translated is not null
        && translated.Keys.ToHashSet().SetEquals(source.Keys)
        && source.All(f => !string.IsNullOrWhiteSpace(translated[f.Key]) && MarkdownStructure.Matches(f.Value, translated[f.Key]));
}
