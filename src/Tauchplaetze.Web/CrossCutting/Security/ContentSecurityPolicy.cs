using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Tauchplaetze.Web.CrossCutting.Security;

/// <summary>
/// CSP für jede Antwort (architecture.md, «Security-Header»). Skripte nur aus eigenen Dateien.
/// Einzige Ausnahme ist die Import Map von Blazor: Sie steht inline und ist pro Build gleich, darum genügt ihr Hash, auch für Seiten aus dem Output Cache.
/// </summary>
internal class ContentSecurityPolicy(EndpointDataSource endpoints)
{
    private readonly Lazy<string> header = new(() => Build(endpoints));

    public string Header => header.Value;

    private static string Build(EndpointDataSource endpoints)
    {
        var importMaps = endpoints.Endpoints
            .Select(e => e.Metadata.GetMetadata<ImportMapDefinition>())
            .OfType<ImportMapDefinition>()
            .Select(map => HashSource(map.ToString()))
            .Distinct();
        return $"script-src {string.Join(' ', importMaps.Prepend("'self'"))}; frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    }

    private static string HashSource(string script) => $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)))}'";
}
