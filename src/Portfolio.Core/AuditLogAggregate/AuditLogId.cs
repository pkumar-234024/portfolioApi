using Vogen;

namespace Portfolio.Core.AuditLogAggregate;

[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct AuditLogId
{
  private static Validation Validate(int value)
    => value > 0 ? Validation.Ok : Validation.Invalid("AuditLogId must be positive.");
}
