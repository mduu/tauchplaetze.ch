using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Data.Configurations;

internal class DiveSiteRevisionConfiguration : RevisionConfiguration<DiveSiteRevision>
{
    public override void Configure(EntityTypeBuilder<DiveSiteRevision> builder)
    {
        base.Configure(builder);
        builder.ToTable("DiveSiteRevisions");
        builder.HasIndex(r => new { r.DiveSiteId, r.Number }).IsUnique();
        builder.HasIndex(r => new { r.DiveSiteId, r.Status });
        builder.HasOne<DiveSite>().WithMany().HasForeignKey(r => r.DiveSiteId).OnDelete(DeleteBehavior.Restrict);
    }
}
