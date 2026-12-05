using Tauchplaetze.Core.Features.Echolot;

namespace Tauchplaetze.Core.Tests.Sql;

internal class TestEcholotNews : IEcholotNews
{
    public List<NewsItem> Items { get; } = [];

    public IReadOnlyList<NewsItem> All => Items;
}
