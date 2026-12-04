using System.Xml.Linq;
using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Tests.Rules;

/// <summary>Ein Glob für eingebettete Dateien ohne Treffer bettet still nichts ein. Die Laufzeit fällt dann auf Standardwerte zurück.</summary>
public class EmbeddedResourceTests
{
    [Fact]
    public void Jedes_Muster_fuer_eingebettete_Dateien_trifft_mindestens_eine_Datei()
    {
        // Arrange
        var project = Path.Combine(RepositorySources.Root(), "src", "Tauchplaetze.Core", "Tauchplaetze.Core.csproj");
        var patterns = XDocument.Load(project).Descendants("EmbeddedResource").Select(e => (string?)e.Attribute("Include")).OfType<string>().ToList();

        // Act
        var empty = EmptyPatterns(Path.GetDirectoryName(project)!, patterns);

        // Assert
        Assert.True(empty.Count == 0, "EmbeddedResource ohne Datei (fehlt die Datei im Repository?):\n  " + string.Join("\n  ", empty));
    }

    [Fact]
    public void Ein_Muster_ohne_Datei_faellt_auf()
    {
        // Arrange
        var project = Path.Combine(RepositorySources.Root(), "src", "Tauchplaetze.Core");

        // Act
        var empty = EmptyPatterns(project, ["Features/Social/*.cs", "Features/Social/Fehlt/*.ttf"]);

        // Assert
        Assert.Equal(["Features/Social/Fehlt/*.ttf"], empty);
    }

    [Fact]
    public void Die_Schriften_der_Bilder_fuer_Instagram_sind_eingebettet()
    {
        // Arrange
        var names = typeof(SocialFonts).Assembly.GetManifestResourceNames();

        // Act
        var missing = SocialFonts.Files.Where(file => !names.Contains(SocialFonts.ResourceName(file))).ToList();

        // Assert
        Assert.Empty(missing);
    }

    private static List<string> EmptyPatterns(string projectDirectory, IEnumerable<string> patterns) =>
        [.. patterns.Where(pattern =>
        {
            var path = Path.Combine(projectDirectory, pattern.Replace('\\', '/'));
            var directory = Path.GetDirectoryName(path)!;
            return !Directory.Exists(directory) || !Directory.EnumerateFiles(directory, Path.GetFileName(path)).Any();
        })];
}
