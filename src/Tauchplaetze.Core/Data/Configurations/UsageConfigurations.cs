using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Core.Data.Configurations;

internal class UsageDayConfiguration : IEntityTypeConfiguration<UsageDay>
{
    public void Configure(EntityTypeBuilder<UsageDay> builder)
    {
        builder.ToTable("UsageDays");
        builder.HasKey(d => d.Date);
    }
}

internal class UsagePageConfiguration : IEntityTypeConfiguration<UsagePage>
{
    public void Configure(EntityTypeBuilder<UsagePage> builder)
    {
        builder.ToTable("UsagePages");
        builder.HasKey(p => new { p.Date, p.Kind, p.Key, p.Language });
        builder.Property(p => p.Kind).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(p => p.Key).HasMaxLength(AnalyticsRules.KeyLength).IsUnicode(false);
        builder.Property(p => p.Language).HasMaxLength(2).IsUnicode(false);
    }
}

internal class UsageSourceConfiguration : IEntityTypeConfiguration<UsageSource>
{
    public void Configure(EntityTypeBuilder<UsageSource> builder)
    {
        builder.ToTable("UsageSources");
        builder.HasKey(s => new { s.Date, s.Source });
        builder.Property(s => s.Source).HasMaxLength(AnalyticsRules.SourceLength).IsUnicode(false);
    }
}

internal class UsageDeviceConfiguration : IEntityTypeConfiguration<UsageDevice>
{
    public void Configure(EntityTypeBuilder<UsageDevice> builder)
    {
        builder.ToTable("UsageDevices");
        builder.HasKey(d => new { d.Date, d.Device });
        builder.Property(d => d.Device).HasConversion<string>().HasMaxLength(10).IsUnicode(false);
    }
}

internal class UsageBotConfiguration : IEntityTypeConfiguration<UsageBot>
{
    public void Configure(EntityTypeBuilder<UsageBot> builder)
    {
        builder.ToTable("UsageBots");
        builder.HasKey(b => new { b.Date, b.Bot });
        builder.Property(b => b.Bot).HasMaxLength(AnalyticsRules.BotLength).IsUnicode(false);
    }
}

internal class UsageNotFoundConfiguration : IEntityTypeConfiguration<UsageNotFound>
{
    public void Configure(EntityTypeBuilder<UsageNotFound> builder)
    {
        builder.ToTable("UsageNotFound");
        builder.HasKey(n => new { n.Date, n.Path });
        builder.Property(n => n.Path).HasMaxLength(AnalyticsRules.PathLength);
    }
}

internal class UsageMinuteConfiguration : IEntityTypeConfiguration<UsageMinute>
{
    public void Configure(EntityTypeBuilder<UsageMinute> builder)
    {
        builder.ToTable("UsageMinutes");
        builder.HasKey(m => m.Minute);
        builder.Property(m => m.Minute).HasColumnType("datetime2(0)");
    }
}

internal class UsageHourConfiguration : IEntityTypeConfiguration<UsageHour>
{
    public void Configure(EntityTypeBuilder<UsageHour> builder)
    {
        builder.ToTable("UsageHours");
        builder.HasKey(h => new { h.Date, h.Hour });
    }
}

internal class UsageHourSourceConfiguration : IEntityTypeConfiguration<UsageHourSource>
{
    public void Configure(EntityTypeBuilder<UsageHourSource> builder)
    {
        builder.ToTable("UsageHourSources");
        builder.HasKey(s => new { s.Date, s.Hour, s.Source });
        builder.Property(s => s.Source).HasMaxLength(AnalyticsRules.SourceLength).IsUnicode(false);
    }
}

internal class AppStartConfiguration : IEntityTypeConfiguration<AppStart>
{
    public void Configure(EntityTypeBuilder<AppStart> builder)
    {
        builder.ToTable("AppStarts");
        builder.Property(s => s.Commit).HasMaxLength(40).IsUnicode(false);
        builder.HasIndex(s => s.StartedAt);
    }
}
