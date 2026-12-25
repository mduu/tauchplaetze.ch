using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.CrossCutting.Modules;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.Susv;

namespace Tauchplaetze.Core.Tests.Rules;

/// <remarks>
/// Drei Schichten (architecture.md, Testing): Der Compiler hält `internal` fest. Mono.Cecil liest die
/// Assembly-Referenzen und die Methodenrümpfe, auch die vom Compiler erzeugten Typen eines `async`-Handlers.
/// Roslyn prüft die Dateien. Jede Regel hat ein Gegenbeispiel, das anschlagen muss.
/// </remarks>
public partial class ArchitectureTests
{
    private static readonly string[] InfrastructureAssemblies =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Data.SqlClient",
        "Azure.",
        "NetTopologySuite",
    ];

    private static readonly string[] WritingMethods = ["SaveChanges", "SaveChangesAsync", "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync"];

    private const int MaxDocCommentLines = 6;

    private const string Features = "Tauchplaetze.Core.Features.";

    private static readonly HashSet<string> FillerWords =
        ["der", "die", "das", "ein", "eine", "einer", "eines", "mit", "als", "von", "des", "dem", "den", "fuer", "und", "oder", "im", "in", "zu", "the", "a", "an", "of", "for", "and"];

    private static readonly string[] SummaryWithReference = ["<see", "<c>", "<inheritdoc", "`", "«"];

    /// <summary>Längere XML-Kommentare: «Pfad ab `src` Member» und Grund in einer Zeile.</summary>
    private static readonly Dictionary<string, string> LongDocCommentExceptions = [];

    /// <summary>
    /// Erlaubte Abhängigkeiten zwischen den Slices im Core (architecture.md, Slices). Eine neue Kante braucht einen Entscheid.
    /// `FillingStations` nutzt `Susv` nicht. Nur `Susv` nutzt `FillingStations`.
    /// </summary>
    private static readonly Dictionary<string, string[]> AllowedSliceDependencies = new()
    {
        ["Accounts"] = ["Editorial", "Media", "Reports"],
        ["Analytics"] = ["Accounts", "DiveSites"],
        ["Contact"] = [],
        ["Content"] = ["Accounts", "DiveSites", "Editorial", "Media", "WaterBodies"],
        ["DiveSites"] = ["Editorial", "FillingStations", "Forecasts", "Media", "Susv", "WaterBodies"],
        ["Echolot"] = ["DiveSites", "FillingStations", "Forecasts", "Susv", "WaterBodies"],
        ["Editorial"] = ["Accounts", "DiveSites", "FillingStations", "Forecasts", "IndexNow", "Media", "Translations"],
        ["FillingStations"] = ["DiveSites", "WaterBodies"],
        ["Forecasts"] = ["Accounts", "DiveSites", "Susv", "WaterBodies"],
        ["IndexNow"] = [],
        ["Jobs"] = ["Accounts", "Forecasts", "IndexNow", "Social", "Terrain"],
        ["Mail"] = ["Accounts", "Contact"],
        ["Media"] = ["Accounts", "DiveSites", "Editorial"],
        ["Operations"] = ["Forecasts"],
        ["Reports"] = ["Accounts", "DiveSites"],
        ["Shipping"] = ["DiveSites"],
        ["Social"] = ["DiveSites", "Echolot", "FillingStations", "Forecasts", "Media", "Susv", "WaterBodies"],
        ["Susv"] = ["Accounts", "DiveSites", "Editorial", "FillingStations", "Forecasts", "IndexNow", "Translations", "WaterBodies"],
        ["Terrain"] = ["Accounts", "DiveSites", "Forecasts", "WaterBodies"],
        ["Translations"] = ["Accounts", "Editorial"],
        ["WaterBodies"] = ["Accounts", "DiveSites"],
    };

    private static Assembly CoreAssembly => typeof(CoreRegistration).Assembly;

    [Fact]
    public void Die_Fassade_Web_referenziert_keine_Infrastruktur()
    {
        // Arrange
        using var web = ModuleDefinition.ReadModule(typeof(Program).Assembly.Location);

        // Act
        var findings = InfrastructureReferences(web).ToList();

        // Assert
        Assert.True(findings.Count == 0,
            "Web greift auf Infrastruktur zu. Nur der Core darf das (architecture.md, Prinzipien):\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Der_Core_referenziert_Infrastruktur_und_die_Regel_sieht_das()
    {
        // Arrange
        using var core = ModuleDefinition.ReadModule(CoreAssembly.Location);

        // Act
        var findings = InfrastructureReferences(core).ToList();

        // Assert
        Assert.Contains(findings, f => f.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Die_Daten_des_Core_sind_nicht_oeffentlich()
    {
        // Act
        var findings = CoreAssembly.GetTypes()
            .Where(t => t.Namespace?.StartsWith("Tauchplaetze.Core.Data", StringComparison.Ordinal) == true)
            .Where(t => t.IsPublic || t.IsNestedPublic)
            .Where(t => !IsMigration(t))
            .Select(t => t.FullName)
            .ToList();

        // Assert
        Assert.True(findings.Count == 0, "Öffentliche Typen in Tauchplaetze.Core.Data:\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Handler_sind_internal_und_liegen_in_Commands_oder_Queries()
    {
        // Act
        var findings = Handlers(CoreAssembly).SelectMany(HandlerViolations).ToList();

        // Assert
        Assert.True(findings.Count == 0, "Regeln für Handler verletzt (architecture.md, Ein Use Case):\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Ein_oeffentlicher_Handler_ausserhalb_von_Queries_faellt_auf()
    {
        // Act
        var findings = HandlerViolations(typeof(Probes.PublicHandlerInWrongPlace)).ToList();

        // Assert
        Assert.Equal(2, findings.Count);
    }

    [Fact]
    public void Query_Handler_schreiben_nichts()
    {
        // Arrange
        using var core = ModuleDefinition.ReadModule(CoreAssembly.Location);

        // Act
        var findings = WritingQueryHandlers(core).ToList();

        // Assert
        Assert.True(findings.Count == 0, "Query-Handler mit Seiteneffekt (ADR-002, CQS):\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Ein_Query_Handler_mit_SaveChanges_im_async_Body_faellt_auf()
    {
        // Arrange
        using var tests = ModuleDefinition.ReadModule(typeof(ArchitectureTests).Assembly.Location);

        // Act
        var findings = WritingQueryHandlers(tests).ToList();

        // Assert
        Assert.Equal([$"{typeof(Probes.WritingQueryHandler).FullName} ruft SaveChangesAsync"], findings);
    }

    [Fact]
    public void Rechtlich_wirksame_Flags_haben_einen_Test()
    {
        // Arrange
        var tests = Path.Combine(RepositorySources.Root(), "src", "Tauchplaetze.Core.Tests", "Features");
        var sources = Directory.EnumerateFiles(tests, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText);

        // Act
        var untested = UntestedFlags(sources, ConsentFlags);

        // Assert
        Assert.True(untested.Count == 0, "Flag ohne Test (architecture.md, Testing): Ein Test muss es in einem Assert prüfen oder als benanntes Argument setzen, Seed und Namen von Hilfsmethoden zählen nicht:\n  " + string.Join("\n  ", untested));
    }

    [Fact]
    public void Ein_Flag_nur_im_Seed_oder_als_Name_einer_Hilfsmethode_gilt_als_ungetestet()
    {
        // Arrange
        const string seedAndHelper = "var item = new MediaItem { ChannelsAllowed = true }; var allowed = await ChannelsAllowed(anna); Assert.True(allowed);";
        const string asserted = "Assert.True(item.RightsConfirmed);";
        const string namedArgument = "await Command(new UpdateMediaCommand(anna, photo, ShowChannels: false));";

        // Act
        var untested = UntestedFlags([seedAndHelper, asserted, namedArgument], ["ChannelsAllowed", "RightsConfirmed", "ShowChannels"]);

        // Assert
        Assert.Equal(["ChannelsAllowed"], untested);
    }

    [Fact]
    public void Jede_Datei_in_Commands_und_Queries_enthaelt_genau_einen_passenden_Handler()
    {
        // Arrange
        var features = Path.Combine(RepositorySources.Root(), "src", "Tauchplaetze.Core", "Features");

        // Act
        var findings = Directory.EnumerateFiles(features, "*.cs", SearchOption.AllDirectories)
            .Where(f => FolderOf(f) is "Commands" or "Queries")
            .Select(f => HandlerFileViolation(f, File.ReadAllText(f)))
            .OfType<string>()
            .ToList();

        // Assert
        Assert.True(findings.Count == 0, "Use-Case-Dateien verletzt (architecture.md, Ein Use Case):\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Eine_Query_Datei_mit_zwei_Handlern_faellt_auf()
    {
        // Arrange
        const string source = """
            internal class FirstHandler : IQueryHandler<A, int> { }
            internal class SecondHandler : IQueryHandler<B, int> { }
            """;

        // Act
        var finding = HandlerFileViolation(Path.Combine("Features", "X", "Queries", "Two.cs"), source);

        // Assert
        Assert.NotNull(finding);
    }

    [Fact]
    public void Ein_XML_Kommentar_hat_hoechstens_sechs_Zeilen()
    {
        // Arrange
        var src = Path.Combine(RepositorySources.Root(), "src");

        // Act
        var comments = RepositorySources.CSharpFiles()
            .Where(IsProductionSource)
            .Select(f => Path.GetRelativePath(src, f).Replace('\\', '/'))
            .SelectMany(f => LongDocComments(f, File.ReadAllText(Path.Combine(src, f))))
            .ToList();
        var findings = comments.Where(c => !LongDocCommentExceptions.ContainsKey(c.Key)).Select(c => c.Finding).ToList();
        var staleExceptions = LongDocCommentExceptions.Keys.Except(comments.Select(c => c.Key)).ToList();

        // Assert
        Assert.True(findings.Count == 0,
            $"XML-Kommentar mit mehr als {MaxDocCommentLines} Zeilen (architecture.md, Code-Dokumentation: kürzen, Design in die Spec):\n  "
            + string.Join("\n  ", findings));
        Assert.True(staleExceptions.Count == 0, "Ausnahme ohne langen Kommentar, bitte entfernen:\n  " + string.Join("\n  ", staleExceptions));
    }

    [Fact]
    public void Ein_XML_Kommentar_mit_sieben_Zeilen_faellt_auf_einer_mit_sechs_nicht()
    {
        // Arrange
        const string source = """
            /// <summary>
            /// 1
            /// 2
            /// 3
            /// 4
            /// </summary>
            public class Six { }

            /// <summary>
            /// 1
            /// 2
            /// 3
            /// 4
            /// 5
            /// </summary>
            public class Seven { }
            """;

        // Act
        var findings = LongDocComments("Probe.cs", source).Select(c => c.Finding).ToList();

        // Assert
        Assert.Equal(["Probe.cs:9 Seven (7 Zeilen)"], findings);
    }

    [Fact]
    public void Ein_XML_Kommentar_wiederholt_nicht_nur_den_Namen()
    {
        // Arrange
        var src = Path.Combine(RepositorySources.Root(), "src");

        // Act
        var findings = RepositorySources.CSharpFiles()
            .Where(IsProductionSource)
            .Select(f => Path.GetRelativePath(src, f).Replace('\\', '/'))
            .SelectMany(f => NameOnlyDocComments(f, File.ReadAllText(Path.Combine(src, f))))
            .ToList();

        // Assert
        Assert.True(findings.Count == 0,
            "XML-Kommentar, der nur den Namen wiederholt (architecture.md, Code-Dokumentation: löschen oder einen Mehrwert schreiben):\n  "
            + string.Join("\n  ", findings));
    }

    [Fact]
    public void Ein_XML_Kommentar_aus_dem_Namen_faellt_auf_einer_mit_Mehrwert_nicht()
    {
        // Arrange
        const string source = """
            public class Station
            {
                /// <summary>The water temperature.</summary>
                public double WaterTemperature { get; }

                /// <summary>Oberflächentemperatur, nicht das Mittel über die Tiefe.</summary>
                public double SurfaceTemperature { get; }
            }
            """;

        // Act
        var findings = NameOnlyDocComments("Probe.cs", source).ToList();

        // Assert
        Assert.Equal(["Probe.cs:3 WaterTemperature: The water temperature."], findings);
    }

    [Fact]
    public void Ein_Slice_meldet_in_seinem_Modul_nur_eigene_Typen_an()
    {
        // Arrange
        var modules = CoreAssembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && typeof(ICoreModule).IsAssignableFrom(t))
            .Where(t => t.Namespace!.StartsWith(Features, StringComparison.Ordinal));

        // Act
        var findings = modules.SelectMany(module => ForeignRegistrations(module.Namespace!, Registrations((ICoreModule)Activator.CreateInstance(module)!))).ToList();

        // Assert
        Assert.True(findings.Count == 0,
            "Ein Modul meldet Typen eines anderen Slice an. Sie gehören in dessen `{Slice}Module.cs` (architecture.md, Ein Use Case):\n  " + string.Join("\n  ", findings));
    }

    [Fact]
    public void Ein_Modul_mit_dem_Typ_eines_anderen_Slice_faellt_auf()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IEcholotNews, EmbeddedEcholotNews>();

        // Act
        var findings = ForeignRegistrations("Tauchplaetze.Core.Features.Social", services).ToList();

        // Assert
        Assert.Equal(2, findings.Count);
    }

    [Fact]
    public void CoreRegistration_meldet_keine_Typen_eines_Slice_an()
    {
        // Arrange
        var file = Path.Combine(RepositorySources.Root(), "src", "Tauchplaetze.Core", "CoreRegistration.cs");

        // Act
        var findings = SliceReferences(File.ReadAllText(file)).ToList();

        // Assert
        Assert.True(findings.Count == 0,
            "CoreRegistration nennt Typen eines Slice. Sie gehören in `{Slice}Module.cs` (architecture.md, Ein Use Case):\n  " + string.Join("\n  ", findings));
    }

    [Theory]
    [InlineData("""
        using Tauchplaetze.Core.Features.Media;
        public static class CoreRegistration
        {
            public static void Add(IServiceCollection services) => services.AddSingleton<MediaPublisher>();
        }
        """)]
    [InlineData("""
        namespace Tauchplaetze.Core;
        public static class CoreRegistration
        {
            public static void Add(IServiceCollection services) => services.AddSingleton<Features.Media.MediaPublisher>();
        }
        """)]
    [InlineData("""
        public static class CoreRegistration
        {
            public static void Add(IServiceCollection services, IConfiguration configuration) =>
                services.Configure<global::Tauchplaetze.Core.Features.Media.MediaOptions>(configuration.GetSection("Media"));
        }
        """)]
    [InlineData("""
        namespace Tauchplaetze.Core;
        public static class CoreRegistration
        {
            public static void Add(IServiceCollection services, IConfiguration configuration) =>
                services.Configure<MailOptions>(configuration.GetSection(Features.Media.MediaOptions.Section));
        }
        """)]
    [InlineData("""
        using Tauchplaetze.Core.Features;
        public static class CoreRegistration
        {
            public static void Add(IServiceCollection services) => services.AddSingleton<Media.MediaPublisher>();
        }
        """)]
    public void Eine_zentrale_Anmeldung_eines_Slice_Typs_faellt_auf(string source)
    {
        // Act
        var findings = SliceReferences(source).ToList();

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public void Der_Scan_nach_Handlern_und_Modulen_bleibt_zentral_erlaubt()
    {
        // Arrange
        const string source = """
            using Tauchplaetze.Core.CrossCutting.Mail;
            using Tauchplaetze.Core.CrossCutting.Modules;
            namespace Tauchplaetze.Core;
            public static class CoreRegistration
            {
                public static void Add(IServiceCollection services, IConfiguration configuration)
                {
                    services.Configure<MailOptions>(configuration.GetSection(MailOptions.Section));
                    services.AddHandlers(typeof(CoreRegistration).Assembly);
                    services.AddCoreModules(typeof(CoreRegistration).Assembly);
                }
            }
            """;

        // Act
        var findings = SliceReferences(source).ToList();

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public void Slices_nutzen_nur_erlaubte_andere_Slices()
    {
        // Arrange
        using var core = ModuleDefinition.ReadModule(CoreAssembly.Location);

        // Act
        var findings = ForbiddenSliceDependencies(SliceTypes(core)).ToList();

        // Assert
        Assert.True(findings.Count == 0,
            "Abhängigkeit zwischen Slices ohne Eintrag in AllowedSliceDependencies (architecture.md, Slices). Eine neue Kante braucht einen Entscheid:\n  "
            + string.Join("\n  ", findings));
    }

    [Fact]
    public void FillingStations_mit_einem_Aufruf_von_Susv_im_async_Body_faellt_auf()
    {
        // Arrange
        using var tests = ModuleDefinition.ReadModule(typeof(ArchitectureTests).Assembly.Location);
        var probe = tests.GetType(typeof(Probes.FillingStationsUsingSusv).FullName);

        // Act
        var findings = ForbiddenSliceDependencies([("FillingStations", probe)]).ToList();

        // Assert
        Assert.Equal([$"FillingStations -> Susv ({typeof(Probes.FillingStationsUsingSusv).FullName} nutzt {typeof(SusvRules).FullName})"], findings);
    }

    private static IEnumerable<string> InfrastructureReferences(ModuleDefinition module) =>
        module.AssemblyReferences
            .Select(r => r.Name)
            .Where(name => InfrastructureAssemblies.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));

    private static bool IsMigration(Type type) =>
        type.Namespace?.EndsWith(".Migrations", StringComparison.Ordinal) == true;

    private static IEnumerable<Type> Handlers(Assembly assembly) =>
        assembly.GetTypes().Where(HandlerRegistration.IsUseCase);

    private static IEnumerable<string> HandlerViolations(Type handler)
    {
        if (handler.IsPublic || handler.IsNestedPublic)
        {
            yield return $"{handler.FullName} ist öffentlich";
        }

        var expected = IsQueryHandler(handler) ? ".Queries" : ".Commands";
        if (handler.Namespace?.EndsWith(expected, StringComparison.Ordinal) != true)
        {
            yield return $"{handler.FullName} liegt nicht in {expected}";
        }
    }

    private static bool IsQueryHandler(Type handler) =>
        handler.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>));

    private static IEnumerable<string> WritingQueryHandlers(ModuleDefinition module) =>
        module.Types
            .Where(t => t.Interfaces.Any(i => i.InterfaceType.Name.StartsWith("IQueryHandler", StringComparison.Ordinal)))
            .SelectMany(handler => WritingCalls(handler).Distinct().Select(call => $"{handler.FullName.Replace('/', '+')} ruft {call}"));

    private static IEnumerable<string> WritingCalls(TypeDefinition type) =>
        type.Methods
            .Where(m => m.HasBody)
            .SelectMany(m => m.Body.Instructions)
            .Where(i => i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt)
            .Select(i => ((MethodReference)i.Operand).Name)
            .Where(WritingMethods.Contains)
            .Concat(type.NestedTypes.SelectMany(WritingCalls));

    private static IServiceCollection Registrations(ICoreModule module)
    {
        var services = new ServiceCollection();
        module.Register(services);
        return services;
    }

    /// <summary>
    /// Typen aus einem anderen Slice. Querschnitt (<c>CrossCutting</c>) und fremde Assemblies zählen nicht.
    /// Querschnitt-Module wie Mail dürfen die Typen der Slices per Scan anmelden, darum prüft die Regel nur Module der Slices.
    /// </summary>
    private static IEnumerable<string> ForeignRegistrations(string slice, IServiceCollection services) =>
        services
            .SelectMany(d => new[] { d.ServiceType, d.ImplementationType })
            .OfType<Type>()
            .Where(t => t.Assembly == CoreAssembly && t.Namespace?.StartsWith(Features, StringComparison.Ordinal) == true)
            .Where(t => t.Namespace != slice && !t.Namespace!.StartsWith(slice + ".", StringComparison.Ordinal))
            .Select(t => $"{slice}: {t.FullName}")
            .Distinct();

    /// <summary>Ohne Semantik: Ein Typ eines Slice erscheint nur über `using` oder einen qualifizierten Namen.</summary>
    private static IEnumerable<string> SliceReferences(string source)
    {
        var nodes = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().ToList();
        var usings = nodes.OfType<UsingDirectiveSyntax>()
            .Where(u => IsSliceName(u.NamespaceOrType.ToString()))
            .Select(u => u.ToString());
        var names = nodes
            .Where(n => n is QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax)
            .Where(n => n.FirstAncestorOrSelf<UsingDirectiveSyntax>() is null)
            .Where(n => IsSliceName(n.ToString()) && !IsPartOfSliceName(n.Parent))
            .Select(n => n.ToString());

        return usings.Concat(names);
    }

    private static bool IsPartOfSliceName(SyntaxNode? parent) =>
        parent is QualifiedNameSyntax or MemberAccessExpressionSyntax && IsSliceName(parent.ToString());

    private static bool IsSliceName(string name)
    {
        var path = name.Replace("global::", "", StringComparison.Ordinal);
        return path is "Tauchplaetze.Core.Features" or "Features"
            || path.StartsWith("Tauchplaetze.Core.Features.", StringComparison.Ordinal)
            || path.StartsWith("Features.", StringComparison.Ordinal);
    }

    private static string FolderOf(string file) => Path.GetFileName(Path.GetDirectoryName(file)) ?? "";

    private static string? HandlerFileViolation(string file, string source)
    {
        var contract = FolderOf(file) == "Commands" ? "ICommandHandler" : "IQueryHandler";
        var handlers = CSharpSyntaxTree.ParseText(source).GetRoot()
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Count(c => c.BaseList?.Types.Any(t => t.ToString().StartsWith(contract + "<", StringComparison.Ordinal)) == true);

        return handlers == 1 ? null : $"{Path.GetFileName(file)}: {handlers} × {contract}";
    }

    private static bool IsProductionSource(string file)
    {
        var separator = Path.DirectorySeparatorChar;

        return (file.Contains($"{separator}Tauchplaetze.Core{separator}", StringComparison.Ordinal)
                || file.Contains($"{separator}Tauchplaetze.Web{separator}", StringComparison.Ordinal))
               && !file.EndsWith(".g.cs", StringComparison.Ordinal);
    }

    private static IEnumerable<(string Key, string Finding)> LongDocComments(string file, string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot()
            .DescendantTrivia(descendIntoTrivia: false)
            .Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
            .Select(t => (Trivia: t, Count: t.ToFullString().TrimEnd().Split('\n').Length))
            .Where(c => c.Count > MaxDocCommentLines)
            .Select(c => (Member: DocumentedMember(c.Trivia), Line: c.Trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1, c.Count))
            .Select(c => ($"{file} {c.Member}", $"{file}:{c.Line} {c.Member} ({c.Count} Zeilen)"));

    private static string DocumentedMember(SyntaxTrivia comment) =>
        comment.Token.Parent?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault() switch
        {
            BaseTypeDeclarationSyntax type => type.Identifier.Text,
            DelegateDeclarationSyntax @delegate => @delegate.Identifier.Text,
            MethodDeclarationSyntax method => method.Identifier.Text,
            PropertyDeclarationSyntax property => property.Identifier.Text,
            BaseFieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.Text,
            EnumMemberDeclarationSyntax enumMember => enumMember.Identifier.Text,
            { } other => other.Kind().ToString(),
            null => "?",
        };

    private static IEnumerable<string> NameOnlyDocComments(string file, string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot()
            .DescendantTrivia(descendIntoTrivia: false)
            .Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
            .Select(t => (Trivia: t, Summary: SummaryText(t), Member: t.Token.Parent?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault()))
            .Where(c => c.Summary is not null && c.Member is not null && RepeatsOnlyName(c.Summary, NameWords(c.Member)))
            .Select(c => $"{file}:{c.Trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1} {DocumentedMember(c.Trivia)}: {c.Summary}");

    private static string? SummaryText(SyntaxTrivia comment)
    {
        if (comment.GetStructure() is not DocumentationCommentTriviaSyntax doc || doc.ToFullString().Contains("<inheritdoc", StringComparison.Ordinal))
        {
            return null;
        }

        var summary = doc.Content.OfType<XmlElementSyntax>().FirstOrDefault(e => e.StartTag.Name.LocalName.Text == "summary");
        var raw = summary is null ? "" : string.Concat(summary.Content.Select(c => c.ToFullString()));
        if (raw.Length == 0 || SummaryWithReference.Any(r => raw.Contains(r, StringComparison.Ordinal)) || raw.Any(char.IsDigit))
        {
            return null;
        }

        return string.Join(' ', raw.Replace("///", " ", StringComparison.Ordinal).Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));
    }

    private static HashSet<string> NameWords(MemberDeclarationSyntax member)
    {
        var names = member.ChildTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)).Select(t => t.Text).ToList();
        if (member is BaseFieldDeclarationSyntax field)
        {
            names.AddRange(field.Declaration.Variables.Select(v => v.Identifier.Text));
        }

        var parameters = member.ChildNodes().OfType<BaseParameterListSyntax>().SelectMany(l => l.Parameters).Select(p => p.Identifier.Text);
        var typeParameters = member.ChildNodes().OfType<TypeParameterListSyntax>().SelectMany(l => l.Parameters).Select(p => p.Identifier.Text);

        return [.. names.Concat(parameters).Concat(typeParameters).SelectMany(n => IdentifierWords().Matches(n)).Select(m => Normalized(m.Value))];
    }

    private static bool RepeatsOnlyName(string summary, HashSet<string> nameWords)
    {
        var words = SummaryWords().Matches(summary).Select(m => Normalized(m.Value)).ToList();

        return words.Count > 0 && words.All(w => FillerWords.Contains(w) || nameWords.Contains(w) || nameWords.Any(n => SharesStem(w, n)));
    }

    private static bool SharesStem(string word, string name) =>
        word.Length >= 5 && name.Length >= 5 && string.CompareOrdinal(word, 0, name, 0, 5) == 0;

    private static string Normalized(string word) =>
        word.ToLowerInvariant().Replace("ä", "ae", StringComparison.Ordinal).Replace("ö", "oe", StringComparison.Ordinal)
            .Replace("ü", "ue", StringComparison.Ordinal).Replace("ß", "ss", StringComparison.Ordinal);

    [GeneratedRegex(@"[A-Z]?[a-z]+|[A-Z]+(?![a-z])")]
    private static partial Regex IdentifierWords();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex SummaryWords();

    private static readonly string[] ConsentFlags = ["RightsConfirmed", "ChannelsAllowed"];

    private static List<string> UntestedFlags(IEnumerable<string> sources, IReadOnlyList<string> flags)
    {
        var used = sources
            .SelectMany(source => CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>())
            .Where(id => id.Parent is NameColonSyntax || IsInAssert(id))
            .Select(id => id.Identifier.Text)
            .ToHashSet(StringComparer.Ordinal);
        return [.. flags.Where(flag => !used.Contains(flag))];
    }

    private static bool IsInAssert(IdentifierNameSyntax id) =>
        id.Parent is MemberAccessExpressionSyntax { Name: var name } && name == id
        && id.Ancestors().OfType<InvocationExpressionSyntax>().Any(call => call.Expression.ToString().StartsWith("Assert.", StringComparison.Ordinal));

    private static IEnumerable<(string Slice, TypeDefinition Type)> SliceTypes(ModuleDefinition module) =>
        module.Types
            .Select(t => (Slice: SliceOf(t), Type: t))
            .Where(t => t.Slice is not null)
            .Select(t => (t.Slice!, t.Type));

    private static string? SliceOf(TypeReference type)
    {
        while (type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type.Namespace.StartsWith(Features, StringComparison.Ordinal)
            ? type.Namespace[Features.Length..].Split('.')[0]
            : null;
    }

    private static IEnumerable<string> ForbiddenSliceDependencies(IEnumerable<(string Slice, TypeDefinition Type)> types) =>
        types
            .SelectMany(t => UsedTypes(t.Type)
                .Select(used => (From: t.Slice, To: SliceOf(used), Example: $"{t.Type.FullName.Replace('/', '+')} nutzt {used.FullName.Replace('/', '+')}")))
            .Where(e => e.To is not null && e.To != e.From && !AllowedSliceDependencies.GetValueOrDefault(e.From, []).Contains(e.To))
            .GroupBy(e => $"{e.From} -> {e.To}")
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => $"{g.Key} ({g.Select(e => e.Example).Order(StringComparer.Ordinal).First()})");

    private static IEnumerable<TypeReference> UsedTypes(TypeDefinition type) =>
        new[] { type.BaseType }
            .Concat(type.Interfaces.Select(i => i.InterfaceType))
            .Concat(type.Fields.Select(f => f.FieldType))
            .Concat(type.Properties.Select(p => p.PropertyType))
            .Concat(type.Events.Select(e => e.EventType))
            .Concat(type.Methods.SelectMany(MethodTypes))
            .OfType<TypeReference>()
            .SelectMany(Expand)
            .Concat(type.NestedTypes.SelectMany(UsedTypes));

    private static IEnumerable<TypeReference> MethodTypes(MethodDefinition method) =>
        new[] { method.ReturnType }
            .Concat(method.Parameters.Select(p => p.ParameterType))
            .Concat(method.HasBody ? method.Body.Variables.Select(v => v.VariableType) : [])
            .Concat(method.HasBody ? method.Body.ExceptionHandlers.Select(h => h.CatchType) : [])
            .Concat(method.HasBody ? method.Body.Instructions.SelectMany(i => OperandTypes(i.Operand)) : []);

    private static IEnumerable<TypeReference> OperandTypes(object? operand) =>
        operand switch
        {
            TypeReference type => [type],
            GenericInstanceMethod method => MethodReferenceTypes(method).Concat(method.GenericArguments),
            MethodReference method => MethodReferenceTypes(method),
            FieldReference field => [field.DeclaringType, field.FieldType],
            _ => [],
        };

    private static IEnumerable<TypeReference> MethodReferenceTypes(MethodReference method) =>
        new[] { method.DeclaringType, method.ReturnType }.Concat(method.Parameters.Select(p => p.ParameterType));

    private static IEnumerable<TypeReference> Expand(TypeReference type) =>
        type switch
        {
            GenericParameter => [],
            GenericInstanceType generic => Expand(generic.ElementType).Concat(generic.GenericArguments.SelectMany(Expand)),
            TypeSpecification specification => Expand(specification.ElementType),
            _ => [type],
        };
}
