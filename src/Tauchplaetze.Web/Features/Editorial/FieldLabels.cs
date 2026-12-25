using System.Globalization;
using Microsoft.Extensions.Localization;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Editorial;

/// <summary>Texte für die Feld-Codes des Vergleichs (`Text.de.ApproachInfo`, `EntryPoint.1.fr.Name`, `Notice.1.ValidUntil`, `Sketch.2.Depth`).</summary>
internal static class FieldLabels
{
    public static string For(IStringLocalizer<AdminStrings> l, string field)
    {
        var parts = field.Split('.');
        return parts switch
        {
            ["Text", var culture, var name] => $"{l[$"Field_{name}"]} ({culture.ToUpperInvariant()})",
            ["Price", var gas, var culture] => $"{l["Field_Price", l[$"Gas_{gas}"]]} ({culture.ToUpperInvariant()})",
            ["EntryPoint", var index, "Location"] => $"{l["Field_EntryPoint", index]} · {l["Field_Location"]}",
            ["EntryPoint", var index, "Kind"] => $"{l["Field_EntryPoint", index]} · {l["Field_EntryKind"]}",
            ["EntryPoint", var index, var culture, var name] => $"{l["Field_EntryPoint", index]} · {l[$"Field_Entry{name}"]} ({culture.ToUpperInvariant()})",
            ["Notice", var index, var name] => $"{l["Field_Notice", index]} · {l[$"Field_Notice{name}"]}",
            ["Notice", var index, var culture, "Text"] => $"{l["Field_Notice", index]} · {l["Field_NoticeText"]} ({culture.ToUpperInvariant()})",
            ["Sketch", var index, var name] => $"{l["Field_Sketch", index]} · {l[$"Field_Sketch{name}"]}",
            ["Sketch", var index, var culture, "Label"] => $"{l["Field_Sketch", index]} · {l["Field_SketchLabel"]} ({culture.ToUpperInvariant()})",
            ["Media", var index, var name] => $"{l["Field_Media", index]} · {l[$"Field_Media{name}"]}",
            [("FillingPlan" or "ShopPlan") and var plan, "AlwaysOpen"] => $"{l[$"Field_{plan}"]} · {l["Field_AlwaysOpen"]}",
            [("FillingPlan" or "ShopPlan") and var plan, "Exception", var index] => $"{l[$"Field_{plan}"]} · {l["Field_HoursException", index]}",
            [("FillingPlan" or "ShopPlan") and var plan, var day] => $"{l[$"Field_{plan}"]} · {CultureInfo.CurrentUICulture.DateTimeFormat.GetDayName(Enum.Parse<DayOfWeek>(day))}",
            _ => l[$"Field_{field}"],
        };
    }

    /// <summary>Ja und Nein sowie die festen Werte von Füllstationen und Fotos in der Sprache der Seite. Alles andere steht, wie es gespeichert ist.</summary>
    public static string? Value(IStringLocalizer<AdminStrings> l, string field, string? value) => (field, value) switch
    {
        (_, "True") => l["Value_Yes"],
        (_, "False") => l["Value_No"],
        ("Operator", { } operatorName) => l[$"StationOperator_{operatorName}"],
        ("Access", "Public" or "MembersOnly" or "Unknown") => l[$"StationAccess_{value}"],
        ("Gases", { } gases) => string.Join(", ", gases.Split(", ").Select(g => l[$"Gas_{g}"].Value)),
        ({ } plan, { } hours) when plan.Contains("Plan.Exception.", StringComparison.Ordinal) => hours.Replace("Closed", l["Value_Closed"], StringComparison.Ordinal),
        ("Email" or "Phone", "Hidden") => l["Value_Hidden"],
        ("HeroMediaId", { } id) => ShortId(id),
        ({ } media, { } id) when IsMedia(media, "Photo") => ShortId(id),
        ({ } media, { } section) when IsMedia(media, "Section") => l[$"MediaSection_{section}"],
        _ => value,
    };

    private static bool IsMedia(string field, string name) => field.StartsWith("Media.", StringComparison.Ordinal) && field.EndsWith($".{name}", StringComparison.Ordinal);

    /// <summary>Das Ende der Id: Fotos vom gleichen Upload haben denselben Anfang.</summary>
    private static string ShortId(string id) => id.Length > 8 ? id[^8..] : id;
}
