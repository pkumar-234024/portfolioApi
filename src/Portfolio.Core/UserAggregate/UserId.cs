using Vogen;

namespace Portfolio.Core.UserAggregate;

// Deserialization (values coming back from EF Core or other converters) skips Validate
// because EF Core assigns a temporary negative key before SaveChanges.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct UserId
{
  private static Validation Validate(int value)
    => value > 0 ? Validation.Ok : Validation.Invalid("UserId must be positive.");
}
