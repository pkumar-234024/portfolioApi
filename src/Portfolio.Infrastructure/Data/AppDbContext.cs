using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.ContributorAggregate;
using Portfolio.Core.UserAggregate;

namespace Portfolio.Infrastructure.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
  private static readonly ValueConverter<DateTimeOffset, string> UtcDateTimeOffsetToIsoConverter = new(
    v => v.ToUniversalTime().ToString("O"),
    v => DateTimeOffset.Parse(v).ToUniversalTime());

  private static readonly ValueConverter<DateTimeOffset?, string?> NullableUtcDateTimeOffsetToIsoConverter = new(
    v => v.HasValue ? v.Value.ToUniversalTime().ToString("O") : null,
    v => string.IsNullOrEmpty(v) ? null : DateTimeOffset.Parse(v).ToUniversalTime());

  public DbSet<Contributor> Contributors => Set<Contributor>();
  public DbSet<User> Users => Set<User>();
  public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
  public DbSet<BioData> BioDatas => Set<BioData>();
  public DbSet<EducationItem> EducationItems => Set<EducationItem>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

    // SQLite does not natively support ORDER BY or range comparisons on DateTimeOffset.
    if (Database.IsSqlite())
    {
      foreach (var entityType in modelBuilder.Model.GetEntityTypes())
      {
        foreach (var property in entityType.GetProperties())
        {
          if (property.ClrType == typeof(DateTimeOffset))
          {
            property.SetValueConverter(UtcDateTimeOffsetToIsoConverter);
          }
          else if (property.ClrType == typeof(DateTimeOffset?))
          {
            property.SetValueConverter(NullableUtcDateTimeOffsetToIsoConverter);
          }
        }
      }
    }
  }

  public override int SaveChanges() =>
        SaveChangesAsync().GetAwaiter().GetResult();
}
