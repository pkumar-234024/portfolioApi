using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Photos;

public sealed record UploadBioDataPhotoCommand(
  UserId UserId,
  string Gender,
  string Slot,
  Stream Content,
  string FileName,
  string ContentType,
  long Length) : ICommand<Result<BioDataPhotoResultDto>>;

public sealed class UploadBioDataPhotoHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<UploadBioDataPhotoCommand, Result<BioDataPhotoResultDto>>
{
  public async ValueTask<Result<BioDataPhotoResultDto>> Handle(
    UploadBioDataPhotoCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedGender = Core.BioDataAggregate.BioData.NormalizeGender(command.Gender);
    var normalizedSlot = Core.BioDataAggregate.BioData.NormalizePhotoSlot(command.Slot);

    if (!Core.BioDataAggregate.BioData.IsValidGender(normalizedGender))
    {
      return Result.Invalid(new ValidationError(nameof(command.Gender), "Gender must be 'male' or 'female'."));
    }

    if (!Core.BioDataAggregate.BioData.IsValidPhotoSlot(normalizedSlot))
    {
      return Result.Invalid(new ValidationError(nameof(command.Slot), "Slot must be 'passport' or 'full-length'."));
    }

    string newUrl;
    try
    {
      newUrl = await photoService.SaveImageAsync(
        command.Content,
        command.FileName,
        command.ContentType,
        command.Length,
        command.UserId.Value,
        normalizedGender,
        normalizedSlot,
        cancellationToken);
    }
    catch (InvalidOperationException ex)
    {
      return Result.Invalid(new ValidationError("File", ex.Message));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(command.UserId, normalizedGender),
      cancellationToken);

    var isNew = entity is null;
    if (isNew)
    {
      entity = new Core.BioDataAggregate.BioData(command.UserId, normalizedGender);
    }

    var oldUrl = entity!.SetPhoto(normalizedSlot, newUrl);

    if (isNew)
    {
      entity = await repository.AddAsync(entity, cancellationToken);
    }
    else
    {
      await repository.UpdateAsync(entity, cancellationToken);
    }

    await photoService.DeleteIfExistsAsync(oldUrl, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.BioDataPhotoUploaded,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Uploaded {normalizedSlot} photo for {normalizedGender} bio-data."),
      cancellationToken);

    return new BioDataPhotoResultDto(normalizedSlot, newUrl);
  }
}

public sealed record DeleteBioDataPhotoCommand(
  UserId UserId,
  string Gender,
  string Slot) : ICommand<Result>;

public sealed class DeleteBioDataPhotoHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<DeleteBioDataPhotoCommand, Result>
{
  public async ValueTask<Result> Handle(
    DeleteBioDataPhotoCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedGender = Core.BioDataAggregate.BioData.NormalizeGender(command.Gender);
    var normalizedSlot = Core.BioDataAggregate.BioData.NormalizePhotoSlot(command.Slot);

    if (!Core.BioDataAggregate.BioData.IsValidGender(normalizedGender))
    {
      return Result.Invalid(new ValidationError(nameof(command.Gender), "Gender must be 'male' or 'female'."));
    }

    if (!Core.BioDataAggregate.BioData.IsValidPhotoSlot(normalizedSlot))
    {
      return Result.Invalid(new ValidationError(nameof(command.Slot), "Slot must be 'passport' or 'full-length'."));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(command.UserId, normalizedGender),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    var oldUrl = entity.ClearPhoto(normalizedSlot);
    await repository.UpdateAsync(entity, cancellationToken);
    await photoService.DeleteIfExistsAsync(oldUrl, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.BioDataPhotoDeleted,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 204,
      Details: $"Deleted {normalizedSlot} photo for {normalizedGender} bio-data."),
      cancellationToken);

    return Result.Success();
  }
}
