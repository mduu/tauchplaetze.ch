using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Features.Translations.Commands;

/// <summary>Übersetzt die Texte und Preise einer Füllstation, mit denselben Regeln wie bei den Plätzen (<see cref="TranslateSiteTextCommand"/>).</summary>
/// <param name="Prices">Preis in der Sprache der Quelle, pro Name des Gases.</param>
public record TranslateStationTextsCommand(string UserId, StationTexts Source, IReadOnlyDictionary<string, string> Prices, string TargetCulture);

public record StationTranslationResult(StationTexts? Texts, IReadOnlyDictionary<string, string> Prices, TranslationError? Error);

internal class TranslateStationTextsHandler(MachineTranslator translator) : ICommandHandler<TranslateStationTextsCommand, StationTranslationResult>
{
    public async Task<StationTranslationResult> Handle(TranslateStationTextsCommand command, CancellationToken ct = default)
    {
        var source = StationTextFields.Of(command.Source, command.Prices);
        var reply = await translator.Translate(
            command.UserId, command.Source.Culture, command.TargetCulture, source, StationTextFields.AreValid(source),
            result => StationTextFields.HashOf(StationTextFields.ToTexts(command.TargetCulture, result)), ct);
        return reply.Fields is { } fields
            ? new StationTranslationResult(StationTextFields.ToTexts(command.TargetCulture, fields), StationTextFields.ToPrices(fields), null)
            : new StationTranslationResult(null, new Dictionary<string, string>(), reply.Error);
    }
}
