using Portfolio.Core.UserAggregate;

namespace Portfolio.Infrastructure.Data.Config;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
  public void Configure(EntityTypeBuilder<User> builder)
  {
    builder.ToTable("Users");

    builder.Property(entity => entity.Id)
      .ValueGeneratedOnAdd()
      .HasVogenConversion()
      .IsRequired();

    builder.Property(entity => entity.FullName)
      .HasMaxLength(User.MaxFullNameLength)
      .IsRequired();

    builder.Property(entity => entity.Email)
      .HasMaxLength(User.MaxEmailLength)
      .IsRequired();

    builder.HasIndex(entity => entity.Email)
      .IsUnique();

    builder.Property(entity => entity.PasswordHash)
      .HasMaxLength(User.MaxPasswordHashLength)
      .IsRequired();

    builder.Property(entity => entity.Role)
      .HasConversion(
        role => role.Value,
        value => UserRole.FromValue(value))
      .IsRequired();

    builder.Property(entity => entity.RefreshToken)
      .HasMaxLength(User.MaxRefreshTokenLength);

    builder.HasIndex(entity => entity.RefreshToken);

    builder.Property(entity => entity.IsActive)
      .IsRequired();

    builder.Property(entity => entity.CreatedAtUtc)
      .IsRequired();
  }
}
