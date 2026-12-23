using System.Text.RegularExpressions;

namespace Tauchplaetze.Web.Tests;

public partial class StyleSheetTests
{
    private static readonly string[] GlobalStyleSheets =
    [
        "lib/leaflet/leaflet.css",
        "lib/leaflet.markercluster/MarkerCluster.css",
        "css/fonts.css",
        "css/tokens.css",
        "css/base.css",
        "_content/MudBlazor/MudBlazor.min.css",
        "Tauchplaetze.Web.styles.css",
    ];

    [Fact]
    public void Global_laedt_die_Website_nur_Design_System_Bibliotheken_und_das_Bundle_der_CSS_Isolation()
    {
        // Arrange
        var app = File.ReadAllText(Path.Combine(WebFolder(), "Components", "App.razor"));

        // Act
        var extra = ForeignStyleSheets(app);

        // Assert
        Assert.True(extra.Count == 0,
            "Globales Stylesheet ausserhalb der Liste. CSS einer Seite gehört in die CSS Isolation (design-system.md):\n  " + string.Join("\n  ", extra));
    }

    [Fact]
    public void Ein_zusaetzliches_globales_Stylesheet_faellt_auf()
    {
        // Arrange
        const string app = """
            <link rel="stylesheet" href="@Assets["css/base.css"]" />
            <link rel="stylesheet" href="@Assets["css/finder.css"]" />
            """;

        // Act
        var extra = ForeignStyleSheets(app);

        // Assert
        Assert.Equal(["css/finder.css"], extra);
    }

    [Fact]
    public void Jedes_Stylesheet_schliesst_jede_Regel_sonst_verwirft_der_Browser_alles_danach()
    {
        // Arrange
        var files = Directory.EnumerateFiles(WebFolder(), "*.css", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}lib{Path.DirectorySeparatorChar}") && !f.EndsWith(".min.css"));

        // Act
        var broken = files.Where(f => !IsBalanced(File.ReadAllText(f))).Select(Path.GetFileName).ToList();

        // Assert
        Assert.Empty(broken);
    }

    private static List<string> ForeignStyleSheets(string markup) =>
        [.. StyleSheetLinks().Matches(markup).Select(m => m.Groups["href"].Value).Where(href => !GlobalStyleSheets.Contains(href))];

    private static bool IsBalanced(string css)
    {
        var depth = 0;
        foreach (var character in Comments().Replace(css, ""))
        {
            depth += character switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth < 0)
            {
                return false;
            }
        }

        return depth == 0;
    }

    private static string WebFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Path.Exists(Path.Combine(directory.FullName, ".git")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException(), "src", "Tauchplaetze.Web");
    }

    [GeneratedRegex("""<link\s+rel="stylesheet"\s+href="(?:@Assets\[")?(?<href>[^"\]]+)""")]
    private static partial Regex StyleSheetLinks();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comments();
}
