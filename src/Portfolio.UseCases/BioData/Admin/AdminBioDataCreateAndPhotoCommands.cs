using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Admin;

public sealed record AdminCreateBioDataCommand(
  UserId UserId,
  string Gender,
  BioDataUpsertDto Data) : ICommand<Result<AdminBioDataDto>>;

public sealed class AdminCreateBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> bioDataRepository,
  IReadRepository<User> userRepository,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminCreateBioDataCommand, Result<AdminBioDataDto>>
{
  public async ValueTask<Result<AdminBioDataDto>> Handle(
    AdminCreateBioDataCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedGender = Core.BioDataAggregate.BioData.NormalizeGender(command.Gender);
    if (!Core.BioDataAggregate.BioData.IsValidGender(normalizedGender))
    {
      return Result.Invalid(new ValidationError(nameof(command.Gender), "Gender must be 'male' or 'female'."));
    }

    var owner = await userRepository.FirstOrDefaultAsync(new UserByIdSpec(command.UserId), cancellationToken);
    if (owner is null)
    {
      return Result.NotFound($"User with ID {command.UserId.Value} was not found.");
    }

    var existing = await bioDataRepository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(command.UserId, normalizedGender),
      cancellationToken);

    if (existing is not null)
    {
      return Result.Conflict($"A '{normalizedGender}' bio-data profile already exists for user {command.UserId.Value}.");
    }

    var entity = new Core.BioDataAggregate.BioData(command.UserId, normalizedGender);
    entity.UpdateProfile(
      command.Data.ThemeKey,
      command.Data.PhotoUrl,
      command.Data.SecondaryPhotoUrl,
      command.Data.Personal,
      command.Data.Career,
      command.Data.Family,
      command.Data.Contact,
      command.Data.PartnerPreferences,
      BioDataMapper.ToEducationEntities(command.Data.Education));

    var created = await bioDataRepository.AddAsync(entity, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataCreated,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: created.Id.Value.ToString(),
      StatusCode: 201,
      Details: $"Admin created {normalizedGender} bio-data profile for UserId={created.UserId.Value}."),
      cancellationToken);

    return AdminBioDataMapper.ToDto(created);
  }
}

public sealed record AdminUploadBioDataPhotoCommand(
  BioDataId BioDataId,
  string Slot,
  Stream Content,
  string FileName,
  string ContentType,
  long Length) : ICommand<Result<BioDataPhotoResultDto>>;

public sealed class AdminUploadBioDataPhotoHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminUploadBioDataPhotoCommand, Result<BioDataPhotoResultDto>>
{
  public async ValueTask<Result<BioDataPhotoResultDto>> Handle(
    AdminUploadBioDataPhotoCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedSlot = Core.BioDataAggregate.BioData.NormalizePhotoSlot(command.Slot);
    if (!Core.BioDataAggregate.BioData.IsValidPhotoSlot(normalizedSlot))
    {
      return Result.Invalid(new ValidationError(nameof(command.Slot), "Slot must be 'passport' or 'full-length'."));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(command.BioDataId),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    string newUrl;
    try
    {
      newUrl = await photoService.SaveImageAsync(
        command.Content,
        command.FileName,
        command.ContentType,
        command.Length,
        entity.UserId.Value,
        entity.Gender,
        normalizedSlot,
        cancellationToken);
    }
    catch (InvalidOperationException ex)
    {
      return Result.Invalid(new ValidationError("File", ex.Message));
    }

    var oldUrl = entity.SetPhoto(normalizedSlot, newUrl);
    await repository.UpdateAsync(entity, cancellationToken);
    await photoService.DeleteIfExistsAsync(oldUrl, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataPhotoUpdated,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Admin uploaded {normalizedSlot} photo for bio-data {entity.Id.Value} (owner UserId={entity.UserId.Value})."),
      cancellationToken);

    return new BioDataPhotoResultDto(normalizedSlot, newUrl);
  }
}

public sealed record AdminDeleteBioDataPhotoCommand(
  BioDataId BioDataId,
  string Slot) : ICommand<Result>;

public sealed class AdminDeleteBioDataPhotoHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminDeleteBioDataPhotoCommand, Result>
{
  public async ValueTask<Result> Handle(
    AdminDeleteBioDataPhotoCommand command,
    CancellationToken cancellationToken)
  {
    var normalizedSlot = Core.BioDataAggregate.BioData.NormalizePhotoSlot(command.Slot);
    if (!Core.BioDataAggregate.BioData.IsValidPhotoSlot(normalizedSlot))
    {
      return Result.Invalid(new ValidationError(nameof(command.Slot), "Slot must be 'passport' or 'full-length'."));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(command.BioDataId),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    var oldUrl = entity.ClearPhoto(normalizedSlot);
    await repository.UpdateAsync(entity, cancellationToken);
    await photoService.DeleteIfExistsAsync(oldUrl, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataPhotoUpdated,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 204,
      Details: $"Admin deleted {normalizedSlot} photo for bio-data {entity.Id.Value} (owner UserId={entity.UserId.Value})."),
      cancellationToken);

    return Result.Success();
  }
}
