using Vogen;

namespace Portfolio.Core.BioDataAggregate;

[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct BioDataId
{
  private static Validation Validate(int value)
    => value > 0 ? Validation.Ok : Validation.Invalid("BioDataId must be positive.");
}
