using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.UserAggregate;

namespace Portfolio.Infrastructure.Data.Config;

public sealed class BioDataConfiguration : IEntityTypeConfiguration<BioData>
{
  public void Configure(EntityTypeBuilder<BioData> builder)
  {
    builder.ToTable("BioDatas");

    builder.Property(b => b.Id)
      .ValueGeneratedOnAdd()
      .HasVogenConversion()
      .IsRequired();

    builder.Property(b => b.UserId)
      .HasVogenConversion()
      .IsRequired();

    builder.HasOne<User>()
      .WithMany()
      .HasForeignKey(b => b.UserId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.Property(b => b.Gender)
      .HasMaxLength(BioData.MaxGenderLength)
      .IsRequired();

    builder.Property(b => b.ThemeKey)
      .HasMaxLength(BioData.MaxThemeKeyLength)
      .IsRequired();

    builder.Property(b => b.PhotoUrl)
      .HasMaxLength(BioData.MaxPhotoUrlLength)
      .IsRequired();

    builder.Property(b => b.SecondaryPhotoUrl)
      .HasMaxLength(BioData.MaxPhotoUrlLength)
      .IsRequired();

    builder.Property(b => b.PartnerPreferences)
      .HasMaxLength(BioData.MaxPartnerPreferencesLength)
      .IsRequired();

    builder.Property(b => b.ShareSlug)
      .HasMaxLength(BioData.MaxShareSlugLength);

    builder.Property(b => b.IsPublic)
      .IsRequired();

    builder.Property(b => b.CreatedAtUtc)
      .IsRequired();

    builder.Property(b => b.UpdatedAtUtc)
      .IsRequired();

    builder.HasIndex(b => new { b.UserId, b.Gender })
      .IsUnique();

    builder.HasIndex(b => b.ShareSlug)
      .IsUnique();

    builder.OwnsOne(b => b.Personal, owned => owned.ToJson());
    builder.OwnsOne(b => b.Career, owned => owned.ToJson());
    builder.OwnsOne(b => b.Family, owned => owned.ToJson());
    builder.OwnsOne(b => b.Contact, owned => owned.ToJson());

    builder.HasMany(b => b.Education)
      .WithOne(e => e.BioData)
      .HasForeignKey(e => e.BioDataId)
      .OnDelete(DeleteBehavior.Cascade);

    builder.Navigation(b => b.Education)
      .UsePropertyAccessMode(PropertyAccessMode.Field);
  }
}

public sealed class EducationItemConfiguration : IEntityTypeConfiguration<EducationItem>
{
  public void Configure(EntityTypeBuilder<EducationItem> builder)
  {
    builder.ToTable("EducationItems");

    builder.Property(e => e.Id)
      .ValueGeneratedOnAdd()
      .HasVogenConversion()
      .IsRequired();

    builder.Property(e => e.BioDataId)
      .HasVogenConversion()
      .IsRequired();

    builder.Property(e => e.SortOrder)
      .IsRequired();

    builder.Property(e => e.Degree)
      .HasMaxLength(EducationItem.MaxDegreeLength)
      .IsRequired();

    builder.Property(e => e.Institution)
      .HasMaxLength(EducationItem.MaxInstitutionLength)
      .IsRequired();

    builder.Property(e => e.Year)
      .HasMaxLength(EducationItem.MaxYearLength)
      .IsRequired();

    builder.Property(e => e.Score)
      .HasMaxLength(EducationItem.MaxScoreLength)
      .IsRequired();

    builder.HasIndex(e => new { e.BioDataId, e.SortOrder });
  }
}
