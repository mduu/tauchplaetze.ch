using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Features.Translations.Commands;

/// <summary>
/// Übersetzt die Texte eines Platzes von <c>Source.Culture</c> nach <paramref name="TargetCulture"/> (`cms.md`, «Automatisch übersetzen»).
/// Das Ergebnis ist nur ein Vorschlag für das Formular. Gleicher Text kommt aus dem Cache und zählt nicht.
/// </summary>
public record TranslateSiteTextCommand(string UserId, DiveSiteContentTranslation Source, string TargetCulture);

internal class TranslateSiteTextHandler(MachineTranslator translator) : ICommandHandler<TranslateSiteTextCommand, TranslationResult>
{
    public async Task<TranslationResult> Handle(TranslateSiteTextCommand command, CancellationToken ct = default)
    {
        var source = SiteTextFields.Of(command.Source);
        var reply = await translator.Translate(
            command.UserId, command.Source.Culture, command.TargetCulture, source, SiteTextFields.AreValid(source),
            result => SiteTextFields.HashOf(command.TargetCulture, result), ct);
        return reply.Fields is { } fields
            ? new TranslationResult(SiteTextFields.ToText(command.TargetCulture, fields), null)
            : TranslationResult.Fail(reply.Error!.Value);
    }
}
