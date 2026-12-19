using Portfolio.Core.AuditLogAggregate;

namespace Portfolio.Infrastructure.Data.Config;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
  public void Configure(EntityTypeBuilder<AuditLog> builder)
  {
    builder.ToTable("AuditLogs");

    builder.Property(x => x.Id)
      .ValueGeneratedOnAdd()
      .HasVogenConversion()
      .IsRequired();

    builder.Property(x => x.Action)
      .HasMaxLength(AuditLog.MaxActionLength)
      .IsRequired();

    builder.Property(x => x.UserEmail)
      .HasMaxLength(AuditLog.MaxEmailLength);

    builder.Property(x => x.UserRole)
      .HasMaxLength(AuditLog.MaxRoleLength);

    builder.Property(x => x.EntityName)
      .HasMaxLength(AuditLog.MaxEntityNameLength);

    builder.Property(x => x.EntityId)
      .HasMaxLength(AuditLog.MaxEntityIdLength);

    builder.Property(x => x.HttpMethod)
      .HasMaxLength(AuditLog.MaxHttpMethodLength);

    builder.Property(x => x.Path)
      .HasMaxLength(AuditLog.MaxPathLength);

    builder.Property(x => x.IpAddress)
      .HasMaxLength(AuditLog.MaxIpAddressLength);

    builder.Property(x => x.UserAgent)
      .HasMaxLength(AuditLog.MaxUserAgentLength);

    builder.Property(x => x.TraceId)
      .HasMaxLength(AuditLog.MaxTraceIdLength);

    builder.Property(x => x.Details)
      .HasMaxLength(AuditLog.MaxDetailsLength);

    builder.Property(x => x.IsSuccess)
      .IsRequired();

    builder.Property(x => x.CreatedAtUtc)
      .IsRequired();

    builder.HasIndex(x => x.CreatedAtUtc);
    builder.HasIndex(x => x.UserId);
    builder.HasIndex(x => x.Action);
    builder.HasIndex(x => x.TraceId);
  }
}
