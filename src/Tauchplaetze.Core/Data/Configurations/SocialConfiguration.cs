using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Data.Configurations;

internal class SocialPostConfiguration : IEntityTypeConfiguration<SocialPost>
{
    public void Configure(EntityTypeBuilder<SocialPost> builder)
    {
        builder.ToTable("SocialPosts");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Kind).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(p => p.DiveSiteSlugs).HasMaxLength(400).IsUnicode(false);
        builder.Property(p => p.ExternalId).HasMaxLength(100).IsUnicode(false);
        builder.HasIndex(p => new { p.Date, p.Kind }).IsUnique();
    }
}

internal class SocialTokenConfiguration : IEntityTypeConfiguration<SocialToken>
{
    public void Configure(EntityTypeBuilder<SocialToken> builder)
    {
        builder.ToTable("SocialTokens");
        builder.HasKey(t => t.Channel);
        builder.Property(t => t.Channel).HasMaxLength(20).IsUnicode(false);
        builder.Property(t => t.ProtectedToken).HasMaxLength(2000).IsUnicode(false);
    }
}
