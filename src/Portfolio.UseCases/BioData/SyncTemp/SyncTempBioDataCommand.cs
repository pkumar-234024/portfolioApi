using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.SyncTemp;

public sealed record SyncTempBioDataCommand(
  UserId UserId,
  BioDataUpsertDto? Male,
  BioDataUpsertDto? Female,
  bool OverwriteExisting) : ICommand<Result<List<BioDataResponseDto>>>;

public sealed class SyncTempBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<SyncTempBioDataCommand, Result<List<BioDataResponseDto>>>
{
  public async ValueTask<Result<List<BioDataResponseDto>>> Handle(
    SyncTempBioDataCommand command,
    CancellationToken cancellationToken)
  {
    var syncedGenders = new List<string>();

    if (command.Male is not null)
    {
      var synced = await SyncSingleAsync(command.UserId, Core.BioDataAggregate.BioData.GenderMale, command.Male, command.OverwriteExisting, cancellationToken);
      if (synced) syncedGenders.Add(Core.BioDataAggregate.BioData.GenderMale);
    }

    if (command.Female is not null)
    {
      var synced = await SyncSingleAsync(command.UserId, Core.BioDataAggregate.BioData.GenderFemale, command.Female, command.OverwriteExisting, cancellationToken);
      if (synced) syncedGenders.Add(Core.BioDataAggregate.BioData.GenderFemale);
    }

    if (syncedGenders.Count > 0)
    {
      await auditLogService.LogAsync(new AuditLogEntry(
        Action: AuditActions.BioDataTempSynced,
        IsSuccess: true,
        EntityName: nameof(Core.BioDataAggregate.BioData),
        StatusCode: 200,
        Details: $"Synced guest bio-data drafts ({string.Join(", ", syncedGenders)}); overwriteExisting={command.OverwriteExisting}."),
        cancellationToken);
    }

    var all = await repository.ListAsync(new BioDatasByUserSpec(command.UserId), cancellationToken);
    return all.Select(BioDataMapper.ToDto).ToList();
  }

  private async Task<bool> SyncSingleAsync(
    UserId userId,
    string gender,
    BioDataUpsertDto data,
    bool overwriteExisting,
    CancellationToken cancellationToken)
  {
    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(userId, gender),
      cancellationToken);

    if (entity is not null && !overwriteExisting)
    {
      return false;
    }

    var isNew = entity is null;
    if (isNew)
    {
      entity = new Core.BioDataAggregate.BioData(userId, gender);
    }

    entity!.UpdateProfile(
      data.ThemeKey,
      data.PhotoUrl,
      data.SecondaryPhotoUrl,
      data.Personal,
      data.Career,
      data.Family,
      data.Contact,
      data.PartnerPreferences,
      BioDataMapper.ToEducationEntities(data.Education));

    if (isNew)
    {
      await repository.AddAsync(entity, cancellationToken);
    }
    else
    {
      await repository.UpdateAsync(entity, cancellationToken);
    }

    return true;
  }
}
