using System.Xml.Linq;

namespace Tauchplaetze.Web.Tests;

public class ResourceTests
{
    private static readonly string[] Translations = ["en", "fr", "it"];

    /// <remarks>Marke, Sprachnamen und Eigennamen (z.B. die BFS-Grossregion «Espace Mittelland») sind in allen Sprachen gleich (`i18n.md`).</remarks>
    private static readonly string[] SameInAllLanguages = ["Brand", "Passkeys_Title", "Passkeys_Name", "Account_Passkeys", "Language_de", "Language_en", "Language_fr", "Language_it", "Wind_Value", "Tile_Wind", "Profile_Value", "Start_Distance", "Place_lugano", "Place_bern", "Place_basel", "Place_stgallen", "Place_lausanne", "Place_chur", "Place_zuerich", "Place_luzern", "Directory_Filter", "Version", "MyData_Account", "Nav_Account", "Meta_NoIndex", "No", "Profile_Title", "Field_Slug", "Role_Admin", "Column_Status", "Field_Name", "Field_EntryName", "Field_Canton", "Field_Features", "Feature_Plateau", "Column_Name", "Field_Access", "Feature_Cave", "Field_EntryDescription", "Kind_Entry", "Field_Location", "Nav_Sites", "Dashboard_Sites", "Field_Municipality", "Column_Water", "Edit_Tab_Basics", "Pending_Done", "Versions_Title", "Field_WaterBodyId", "Field_UnderwaterDescription", "Field_SurroundingsInfo", "Field_SurroundingsRating", "History_Version", "History_Moderation", "Source_Alplakes", "Source_Alplakes_Url", "Source_OpenMeteo", "Source_OpenMeteo_Url", "Region_Mittelland", "Region_Ticino", "About_Source_Alplakes_Name", "About_Source_Swisstopo_Name", "About_Source_Osm_Name", "Nav_Moderation", "Forecast_Column_Start", "Forecast_Column_Status", "Forecast_Column_Calls", "Forecast_Failure_Http", "Forecast_Failure_Timeout", "Discharge_Value", "WaterTemperature_Value", "Emergency_Factsheet_Url", "Reports_Temperature", "About_Factor_Wind_Name", "Source_Forecast_Label", "Source_LakeModels_Label", "Source_Satellite_Label", "Info_Label", "Menu_Section_Info", "Nav_Susv", "Versions_Origin_Susv", "Field_WebsiteUrl", "Source_Susv_Label", "Susv_Distance", "Susv_FilterStatus", "Susv_Topic_Defibrillator", "Susv_Feature_Defibrillator", "Symbol_Depth", "Symbol_Defibrillator", "Symbol_Toilet", "Site3d_Sticker", "Site3d_Depth", "Site3d_Pause", "Site3d_Legend_Route", "Susv_Topic_Restriction", "Source_Url", "Partner_Title", "Footer_Partner", "Nav_Jobs", "Jobs_Title", "Jobs_Column_Job", "JobState_Succeeded", "Job_IndexNow", "JobCounter_urls", "Social_Photo", "Footer_Instagram", "Nav_Analytics", "Analytics_Bots", "Analytics_Column_Name", "Analytics_Device_Desktop", "Analytics_Device_Tablet", "Analytics_Page_Partner", "Analytics_Source_bing", "Analytics_Source_duckduckgo", "Analytics_Source_ecosia", "Analytics_Source_facebook", "Analytics_Source_google", "Analytics_Source_instagram", "Analytics_Source_yahoo", "Title", "Analytics_Live", "Filter_Labeled", "WaterProfile_SquareKm", "WaterOutlook_Median", "Gas_Nitrox", "Gas_Trimix", "Gas_Argon", "Operator_Shop", "Operator_Club", "MediaSection_Station", "PhotoSection_Station", "StationOperator_Shop", "StationOperator_Club", "Filter_Region_Label", "Hours_Shop", "Website", "View_List"];

    public static TheoryData<string> ResourceSets() => new(
        Directory.EnumerateFiles(LocalizationFolder(), "*.resx")
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(f => f.Count(c => c == '.') == 1)
            .Select(f => Path.GetFileNameWithoutExtension(f)));

    [Theory]
    [MemberData(nameof(ResourceSets))]
    public void Alle_vier_Sprachen_haben_dieselben_Schluessel(string resourceSet)
    {
        // Arrange
        var german = Entries(resourceSet, null);

        // Act
        var differences = Translations
            .Select(language => (language, keys: Entries(resourceSet, language).Keys.ToHashSet()))
            .Where(t => !t.keys.SetEquals(german.Keys))
            .Select(t => $"{resourceSet}.{t.language}.resx: fehlt {string.Join(", ", german.Keys.Except(t.keys))}, zu viel {string.Join(", ", t.keys.Except(german.Keys))}")
            .ToList();

        // Assert
        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }

    [Theory]
    [MemberData(nameof(ResourceSets))]
    public void Jede_Uebersetzung_ist_echt_und_nicht_der_deutsche_Text(string resourceSet)
    {
        // Arrange
        var german = Entries(resourceSet, null);

        // Act
        var findings = Translations
            .SelectMany(language => Entries(resourceSet, language)
                .Where(e => !SameInAllLanguages.Contains(e.Key))
                .Where(e => string.IsNullOrWhiteSpace(e.Value) || (german.TryGetValue(e.Key, out var de) && de == e.Value))
                .Select(e => $"{resourceSet}.{language}.resx: {e.Key}"))
            .ToList();

        // Assert
        Assert.True(findings.Count == 0, "Leer oder deutsch geblieben (i18n.md):\n  " + string.Join("\n  ", findings));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("it")]
    public void Jede_Kurzform_einer_Begruendung_passt_in_eine_schmale_Tageskachel(string? language)
    {
        // Arrange
        var entries = Entries("ForecastStrings", language);

        // Act
        var tooLong = entries
            .Where(e => e.Key.StartsWith("Reason_", StringComparison.Ordinal) && e.Key.EndsWith("_Short", StringComparison.Ordinal))
            .Where(e => e.Value.Length > 14)
            .Select(e => $"{e.Key} = «{e.Value}» ({e.Value.Length})")
            .ToList();
        var missing = entries.Keys
            .Where(k => k.StartsWith("Reason_", StringComparison.Ordinal) && !k.EndsWith("_Short", StringComparison.Ordinal))
            .Where(k => !entries.ContainsKey($"{k}_Short"))
            .ToList();

        // Assert
        Assert.True(tooLong.Count == 0, "Länger als 14 Zeichen:\n  " + string.Join("\n  ", tooLong));
        Assert.True(missing.Count == 0, "Ohne Kurzform: " + string.Join(", ", missing));
    }

    private static Dictionary<string, string> Entries(string resourceSet, string? language)
    {
        var file = Path.Combine(LocalizationFolder(), language is null ? $"{resourceSet}.resx" : $"{resourceSet}.{language}.resx");
        return XDocument.Load(file).Root!
            .Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
    }

    private static string LocalizationFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !Path.Exists(Path.Combine(directory.FullName, ".git")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException(), "src", "Tauchplaetze.Web", "Localization");
    }
}
