using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Share;

public sealed record ToggleBioDataShareCommand(
  UserId UserId,
  string Gender,
  bool IsPublic) : ICommand<Result<BioDataShareDto>>;

public sealed class ToggleBioDataShareHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<ToggleBioDataShareCommand, Result<BioDataShareDto>>
{
  public async ValueTask<Result<BioDataShareDto>> Handle(
    ToggleBioDataShareCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedGender = Core.BioDataAggregate.BioData.NormalizeGender(command.Gender);
    if (!Core.BioDataAggregate.BioData.IsValidGender(normalizedGender))
    {
      return Result.Invalid(new ValidationError(nameof(command.Gender), "Gender must be 'male' or 'female'."));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(command.UserId, normalizedGender),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    entity.SetShareVisibility(command.IsPublic);
    await repository.UpdateAsync(entity, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.BioDataShareToggled,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Set {normalizedGender} bio-data IsPublic={entity.IsPublic} (slug={entity.ShareSlug ?? "none"})."),
      cancellationToken);

    return new BioDataShareDto(entity.IsPublic, entity.ShareSlug);
  }
}
