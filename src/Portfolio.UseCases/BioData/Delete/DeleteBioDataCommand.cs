using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Delete;

public sealed record DeleteBioDataCommand(UserId UserId, string Gender) : ICommand<Result>;

public sealed class DeleteBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<DeleteBioDataCommand, Result>
{
  public async ValueTask<Result> Handle(DeleteBioDataCommand command, CancellationToken cancellationToken)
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

    var entityId = entity.Id.Value.ToString();
    var primaryPhoto = entity.PhotoUrl;
    var secondaryPhoto = entity.SecondaryPhotoUrl;

    await repository.DeleteAsync(entity, cancellationToken);
    await photoService.DeleteIfExistsAsync(primaryPhoto, cancellationToken);
    await photoService.DeleteIfExistsAsync(secondaryPhoto, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.BioDataDeleted,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entityId,
      StatusCode: 204,
      Details: $"Deleted {normalizedGender} bio-data profile and associated photos."),
      cancellationToken);

    return Result.Success();
  }
}
