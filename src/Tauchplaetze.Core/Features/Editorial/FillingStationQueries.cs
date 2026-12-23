using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Editorial;

internal static class FillingStationQueries
{
    /// <summary>Mit allem, was eine Version enthält.</summary>
    public static IQueryable<FillingStation> WithContent(this IQueryable<FillingStation> stations) =>
        stations.Include(s => s.Translations).Include(s => s.Gases).AsSplitQuery();
}
