using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tauchplaetze.Core.Features.WaterBodies;

/// <summary>
/// Masse des groben 3D-Modells eines Sees (`data-sources.md`, «Modell eines ganzen Sees»). Die Datei selbst liegt als `lakes3d/{slug}.bin` bei der App.
/// <paramref name="East"/> und <paramref name="North"/> sind der Punkt unten links in LV95, <paramref name="Cell"/> der Abstand der Punkte in Metern.
/// </summary>
public record LakeModel(double East, double North, int Cell, int Columns, int Rows, IReadOnlyList<LakeRiver> Rivers, LakeModelGap? Gap = null);

/// <summary>Ein grosser Zu- oder Abfluss mit seiner Stelle am Ufer.</summary>
public record LakeRiver(LakeRiverKind Kind, double Latitude, double Longitude, LocalizedName Name);

public enum LakeRiverKind
{
    Inflow,

    Outflow,
}

/// <summary>Was swisstopo nicht vermessen hat. Das Modell zeigt es nicht.</summary>
public enum LakeModelGap
{
    /// <summary>Der Obersee des Zürichsees, oberhalb des Seedamms.</summary>
    Obersee,

    /// <summary>Der Teil des Lago Maggiore in Italien.</summary>
    Border,
}

/// <summary>Liest die Masse aller Modelle aus der eingebetteten Datei `Seed/lake-models.json`.</summary>
internal static class LakeModels
{
    private const string ResourceName = "Tauchplaetze.Core.Features.WaterBodies.Seed.lake-models.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static readonly Lazy<IReadOnlyDictionary<string, LakeModel>> Models = new(Read);

    public static IReadOnlyDictionary<string, LakeModel> All => Models.Value;

    /// <summary>Das Modell zum Slug des Gewässers, <c>null</c> ohne Tiefendaten.</summary>
    public static LakeModel? For(string slug) => Models.Value.GetValueOrDefault(slug);

    private static Dictionary<string, LakeModel> Read()
    {
        using var stream = typeof(LakeModels).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Ressource {ResourceName} fehlt.");
        return JsonSerializer.Deserialize<Dictionary<string, LakeModel>>(stream, JsonOptions) ?? [];
    }
}
