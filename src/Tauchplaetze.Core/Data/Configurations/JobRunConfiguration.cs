using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Jobs;

namespace Tauchplaetze.Core.Data.Configurations;

internal class JobRunConfiguration : IEntityTypeConfiguration<JobRun>
{
    public void Configure(EntityTypeBuilder<JobRun> builder)
    {
        builder.ToTable("JobRuns");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Job).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        builder.Property(r => r.Outcome).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(r => r.Counters).HasMaxLength(500).IsUnicode(false);
        builder.Property(r => r.Error).HasMaxLength(JobRunRules.ErrorLength);
        builder.HasIndex(r => new { r.Job, r.StartedAt });
    }
}
