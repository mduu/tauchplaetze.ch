using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Data.Configurations;

internal class FillingStationConfiguration : IEntityTypeConfiguration<FillingStation>
{
    private static readonly ValueConverter<OpeningHours?, string?> PlanConverter = new(
        plan => plan == null ? null : OpeningHoursRules.ToJson(plan),
        json => json == null ? null : OpeningHoursRules.FromJson(json));

    private static readonly ValueComparer<OpeningHours> PlanComparer = new(
        (a, b) => (a == null ? null : OpeningHoursRules.ToJson(a)) == (b == null ? null : OpeningHoursRules.ToJson(b)),
        plan => OpeningHoursRules.ToJson(plan).GetHashCode());

    public void Configure(EntityTypeBuilder<FillingStation> builder)
    {
        builder.ToTable("FillingStations");
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasIndex(s => s.Slug).IsUnique();
        builder.HasIndex(s => s.SusvId).IsUnique().HasFilter("[SusvId] IS NOT NULL");
        builder.Property(s => s.Slug).HasMaxLength(FillingStationRules.NameLength);
        builder.Property(s => s.Name).HasMaxLength(FillingStationRules.NameLength);
        builder.Property(s => s.OsmId).HasMaxLength(30);
        builder.Property(s => s.SusvName).HasMaxLength(FillingStationRules.NameLength);
        builder.Property(s => s.PostalCode).HasMaxLength(FillingStationRules.PostalCodeLength);
        builder.Property(s => s.SusvPostalCode).HasMaxLength(10);
        builder.Property(s => s.Locality).HasMaxLength(FillingStationRules.LocalityLength);
        builder.Property(s => s.SusvLocality).HasMaxLength(100);
        builder.Property(s => s.Canton).HasMaxLength(2).IsFixedLength();
        builder.Property(s => s.WebsiteUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(s => s.SusvWebsiteUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(s => s.PriceListUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(s => s.MembershipUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(s => s.ContactUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(s => s.Email).HasMaxLength(FillingStationRules.EmailLength);
        builder.Property(s => s.Phone).HasMaxLength(FillingStationRules.PhoneLength);
        builder.Property(s => s.SusvPhone).HasMaxLength(30);
        builder.Property(s => s.FillingPlan).HasConversion(PlanConverter, PlanComparer);
        builder.Property(s => s.ShopPlan).HasConversion(PlanConverter, PlanComparer);
        builder.Property(s => s.RowVersion).IsRowVersion();
        builder.HasMany(s => s.Gases).WithOne().HasForeignKey(g => g.StationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(s => s.Translations).WithOne().HasForeignKey(t => t.StationId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal class FillingStationGasConfiguration : IEntityTypeConfiguration<FillingStationGas>
{
    public void Configure(EntityTypeBuilder<FillingStationGas> builder)
    {
        builder.ToTable("FillingStationGases");
        builder.HasKey(g => new { g.StationId, g.Gas });
        builder.Property(g => g.Price).HasMaxLength(FillingStationRules.PriceLength);
        builder.Property(g => g.PriceEn).HasMaxLength(FillingStationRules.PriceLength);
        builder.Property(g => g.PriceFr).HasMaxLength(FillingStationRules.PriceLength);
        builder.Property(g => g.PriceIt).HasMaxLength(FillingStationRules.PriceLength);
    }
}

internal class FillingStationTranslationConfiguration : IEntityTypeConfiguration<FillingStationTranslation>
{
    public void Configure(EntityTypeBuilder<FillingStationTranslation> builder)
    {
        builder.ToTable("FillingStationTranslations");
        builder.HasKey(t => new { t.StationId, t.Culture });
        builder.Property(t => t.Culture).HasMaxLength(2).IsFixedLength();
        builder.Property(t => t.SusvDescription).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.SusvDetailUrl).HasMaxLength(FillingStationRules.UrlLength);
        builder.Property(t => t.FillingHours).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.ShopHours).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.AccessDetails).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.Requirements).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.Instructions).HasMaxLength(FillingStationRules.TextLength);
        builder.Property(t => t.Directions).HasMaxLength(FillingStationRules.TextLength);
    }
}
