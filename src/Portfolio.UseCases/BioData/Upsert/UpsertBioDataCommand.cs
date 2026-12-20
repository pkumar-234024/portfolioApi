using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Upsert;

public sealed record UpsertBioDataCommand(
  UserId UserId,
  string Gender,
  BioDataUpsertDto Data) : ICommand<Result<BioDataResponseDto>>;

public sealed class UpsertBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<UpsertBioDataCommand, Result<BioDataResponseDto>>
{
  public async ValueTask<Result<BioDataResponseDto>> Handle(
    UpsertBioDataCommand command,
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

    var isNew = entity is null;
    if (isNew)
    {
      entity = new Core.BioDataAggregate.BioData(command.UserId, normalizedGender);
    }

    entity!.UpdateProfile(
      command.Data.ThemeKey,
      command.Data.PhotoUrl,
      command.Data.SecondaryPhotoUrl,
      command.Data.Personal,
      command.Data.Career,
      command.Data.Family,
      command.Data.Contact,
      command.Data.PartnerPreferences,
      BioDataMapper.ToEducationEntities(command.Data.Education));

    if (isNew)
    {
      entity = await repository.AddAsync(entity, cancellationToken);
    }
    else
    {
      await repository.UpdateAsync(entity, cancellationToken);
    }

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.BioDataUpserted,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: isNew
        ? $"Created {normalizedGender} bio-data profile."
        : $"Updated {normalizedGender} bio-data profile."),
      cancellationToken);

    return BioDataMapper.ToDto(entity);
  }
}
