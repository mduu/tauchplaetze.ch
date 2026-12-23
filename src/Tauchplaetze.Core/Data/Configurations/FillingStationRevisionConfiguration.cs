using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Data.Configurations;

internal class FillingStationRevisionConfiguration : RevisionConfiguration<FillingStationRevision>
{
    public override void Configure(EntityTypeBuilder<FillingStationRevision> builder)
    {
        base.Configure(builder);
        builder.ToTable("FillingStationRevisions");
        builder.HasIndex(r => new { r.FillingStationId, r.Number }).IsUnique();
        builder.HasIndex(r => new { r.FillingStationId, r.Status });
        builder.HasOne<FillingStation>().WithMany().HasForeignKey(r => r.FillingStationId).OnDelete(DeleteBehavior.Restrict);
    }
}
