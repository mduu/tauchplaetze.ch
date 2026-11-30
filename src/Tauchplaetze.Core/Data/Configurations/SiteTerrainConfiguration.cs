using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Data.Configurations;

internal class SiteTerrainConfiguration : IEntityTypeConfiguration<SiteTerrain>
{
    public void Configure(EntityTypeBuilder<SiteTerrain> builder)
    {
        builder.ToTable("SiteTerrains");
        builder.HasKey(t => t.DiveSiteId);
        builder.HasOne<DiveSite>().WithOne().HasForeignKey<SiteTerrain>(t => t.DiveSiteId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(t => t.Lake).HasMaxLength(40).IsUnicode(false);
        builder.Property(t => t.File).HasMaxLength(80).IsUnicode(false);
    }
}
