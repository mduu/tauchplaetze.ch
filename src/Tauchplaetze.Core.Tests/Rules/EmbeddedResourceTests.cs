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
        var empty = EmptyPatterns(project, ["Features/**/Seed/*.json", "Features/Social/*.cs", "Features/Social/Fehlt/*.ttf", "Features/**/Fehlt/*.json"]);

        // Assert
        Assert.Equal(["Features/Social/Fehlt/*.ttf", "Features/**/Fehlt/*.json"], empty);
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

    /// <summary>Muster ohne Treffer. Unterstützt <c>*</c> im Dateinamen und <c>**</c> für beliebig viele Ordner, wie MSBuild.</summary>
    private static List<string> EmptyPatterns(string projectDirectory, IEnumerable<string> patterns) =>
        [.. patterns.Where(pattern => !Matches(projectDirectory, pattern.Replace('\\', '/')).Any())];

    private static IEnumerable<string> Matches(string projectDirectory, string pattern)
    {
        var parts = pattern.Split("/**/", 2);
        if (parts.Length == 1)
        {
            var path = Path.GetFullPath(Path.Combine(projectDirectory, pattern));
            var directory = Path.GetDirectoryName(path)!;
            return Directory.Exists(directory) ? Directory.EnumerateFiles(directory, Path.GetFileName(path)) : [];
        }

        var root = Path.GetFullPath(Path.Combine(projectDirectory, parts[0]));
        return Directory.Exists(root)
            ? Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).Prepend(root).SelectMany(d => Matches(d, parts[1]))
            : [];
    }
}
