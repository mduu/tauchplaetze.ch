using Microsoft.AspNetCore.Components;
using Tauchplaetze.Core.Features.Translations;
using Tauchplaetze.Core.Features.Translations.Queries;
using Tauchplaetze.Web.CrossCutting.Localization;

namespace Tauchplaetze.Web.Features.Editorial;

/// <summary>
/// «Automatisch übersetzen» in einem Sprach-Tab (`cms.md`, «Automatisch übersetzen»). Übersetzt alle Texte aus einer ausgefüllten Sprache
/// in die Sprache des Tabs. Das Ergebnis steht nur im Formular, gespeichert wird wie sonst. Ein vorhandener Text wird erst nach Rückfrage ersetzt.
/// </summary>
public abstract class TextTranslatorBase : AdminPage
{
    /// <summary>Hat die Sprache schon einen Text?</summary>
    [Parameter, EditorRequired]
    public Func<string, bool> HasText { get; set; } = default!;

    /// <summary>Übersetzt aus der ersten in die zweite Sprache und schreibt das Ergebnis ins Formular. <c>null</c>: gelungen.</summary>
    [Parameter, EditorRequired]
    public Func<string, string, Task<TranslationError?>> Translate { get; set; } = default!;

    [Parameter, EditorRequired]
    public string Target { get; set; } = "";

    [Parameter]
    public EventCallback Changed { get; set; }

    protected TranslationAllowance? Allowance { get; private set; }

    protected string? Source { get; set; }

    protected bool Running { get; private set; }

    protected bool Confirming { get; private set; }

    protected string? Message { get; private set; }

    protected bool Failed { get; private set; }

    /// <summary>Sprachen mit Text, Deutsch zuerst.</summary>
    protected IReadOnlyList<string> Sources => [.. Languages.All.Where(l => l != Target && HasText(l)).OrderBy(l => l == Languages.Default ? 0 : 1)];

    /// <summary>Ohne Recht oder ohne Schlüssel fehlt der Button ganz. Bei Limit oder Budget steht er mit Hinweis da.</summary>
    protected bool Visible => Allowance is { Blocker: not (TranslationError.NotAllowed or TranslationError.Unavailable) } && Sources.Count > 0;

    protected string SelectedSource => Source is not null && Sources.Contains(Source) ? Source : Sources[0];

    protected string? Blocked => Allowance?.Blocker is { } blocker ? L[$"Translate_Error_{blocker}"].Value : null;

    protected override Task Load() => Refresh();

    protected async Task Start()
    {
        if (HasText(Target) && !Confirming)
        {
            Confirming = true;
            return;
        }

        Confirming = false;
        Running = true;
        Message = null;
        var error = await Translate(SelectedSource, Target);
        Running = false;
        Failed = error is not null;
        Message = error is null ? L["Translate_Done"] : L[$"Translate_Error_{error}"];
        if (error is null)
        {
            await Changed.InvokeAsync();
        }

        await Refresh();
    }

    protected void Cancel() => Confirming = false;

    private async Task Refresh() => Allowance = await Query<GetTranslationAllowanceQuery, TranslationAllowance>(new GetTranslationAllowanceQuery(UserId));
}
