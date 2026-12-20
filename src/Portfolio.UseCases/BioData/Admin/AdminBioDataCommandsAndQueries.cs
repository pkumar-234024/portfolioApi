using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.BioData.Admin;

public sealed record AdminBioDataDto(
  int Id,
  int UserId,
  string Gender,
  string ThemeKey,
  string PhotoUrl,
  string SecondaryPhotoUrl,
  PersonalInfo Personal,
  CareerInfo Career,
  List<EducationItemDto> Education,
  FamilyInfo Family,
  ContactInfo Contact,
  string PartnerPreferences,
  bool IsPublic,
  string? ShareSlug,
  DateTimeOffset UpdatedAtUtc);

internal static class AdminBioDataMapper
{
  public static AdminBioDataDto ToDto(Core.BioDataAggregate.BioData entity)
    => new(
      entity.Id.Value,
      entity.UserId.Value,
      entity.Gender,
      entity.ThemeKey,
      entity.PhotoUrl,
      entity.SecondaryPhotoUrl,
      entity.Personal,
      entity.Career,
      entity.Education
        .OrderBy(e => e.SortOrder)
        .Select(e => new EducationItemDto(e.Degree, e.Institution, e.Year, e.Score))
        .ToList(),
      entity.Family,
      entity.Contact,
      entity.PartnerPreferences,
      entity.IsPublic,
      entity.ShareSlug,
      entity.UpdatedAtUtc);
}

public sealed record AdminListBioDatasQuery(
  int Page = 1,
  int PerPage = Constants.DEFAULT_PAGE_SIZE,
  string? Gender = null,
  UserId? UserId = null,
  bool? IsPublic = null) : IQuery<Result<PagedResult<AdminBioDataDto>>>;

public sealed class AdminListBioDatasHandler(IReadRepository<Core.BioDataAggregate.BioData> repository)
  : IQueryHandler<AdminListBioDatasQuery, Result<PagedResult<AdminBioDataDto>>>
{
  public async ValueTask<Result<PagedResult<AdminBioDataDto>>> Handle(
    AdminListBioDatasQuery query,
    CancellationToken cancellationToken)
  {
    var page = Math.Max(1, query.Page);
    var perPage = Math.Clamp(query.PerPage, 1, Constants.MAX_PAGE_SIZE);
    var skip = (page - 1) * perPage;

    var totalCount = await repository.CountAsync(
      new BioDatasAdminCountSpec(query.Gender, query.UserId, query.IsPublic),
      cancellationToken);

    var items = await repository.ListAsync(
      new BioDatasAdminFilterSpec(skip, perPage, query.Gender, query.UserId, query.IsPublic),
      cancellationToken);

    var dtos = items.Select(AdminBioDataMapper.ToDto).ToList();
    var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)perPage);
    return new PagedResult<AdminBioDataDto>(dtos, page, perPage, totalCount, totalPages);
  }
}

public sealed record AdminGetBioDataByIdQuery(BioDataId BioDataId) : IQuery<Result<AdminBioDataDto>>;

public sealed class AdminGetBioDataByIdHandler(IReadRepository<Core.BioDataAggregate.BioData> repository)
  : IQueryHandler<AdminGetBioDataByIdQuery, Result<AdminBioDataDto>>
{
  public async ValueTask<Result<AdminBioDataDto>> Handle(
    AdminGetBioDataByIdQuery query,
    CancellationToken cancellationToken)
  {
    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(query.BioDataId),
      cancellationToken);

    return entity is null ? Result.NotFound() : AdminBioDataMapper.ToDto(entity);
  }
}

public sealed record AdminUpdateBioDataCommand(
  BioDataId BioDataId,
  BioDataUpsertDto Data) : ICommand<Result<AdminBioDataDto>>;

public sealed class AdminUpdateBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminUpdateBioDataCommand, Result<AdminBioDataDto>>
{
  public async ValueTask<Result<AdminBioDataDto>> Handle(
    AdminUpdateBioDataCommand command,
    CancellationToken cancellationToken)
  {
    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(command.BioDataId),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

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

    await repository.UpdateAsync(entity, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataUpdated,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Admin updated {entity.Gender} bio-data profile owned by UserId={entity.UserId.Value}."),
      cancellationToken);

    return AdminBioDataMapper.ToDto(entity);
  }
}

public sealed record AdminToggleBioDataShareCommand(
  BioDataId BioDataId,
  bool IsPublic) : ICommand<Result<BioDataShareDto>>;

public sealed class AdminToggleBioDataShareHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminToggleBioDataShareCommand, Result<BioDataShareDto>>
{
  public async ValueTask<Result<BioDataShareDto>> Handle(
    AdminToggleBioDataShareCommand command,
    CancellationToken cancellationToken)
  {
    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(command.BioDataId),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    entity.SetShareVisibility(command.IsPublic);
    await repository.UpdateAsync(entity, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataShareToggled,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entity.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Admin set IsPublic={entity.IsPublic} for bio-data {entity.Id.Value} (owner UserId={entity.UserId.Value})."),
      cancellationToken);

    return new BioDataShareDto(entity.IsPublic, entity.ShareSlug);
  }
}

public sealed record AdminDeleteBioDataCommand(BioDataId BioDataId) : ICommand<Result>;

public sealed class AdminDeleteBioDataHandler(
  IRepository<Core.BioDataAggregate.BioData> repository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminDeleteBioDataCommand, Result>
{
  public async ValueTask<Result> Handle(
    AdminDeleteBioDataCommand command,
    CancellationToken cancellationToken)
  {
    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByIdWithEducationSpec(command.BioDataId),
      cancellationToken);

    if (entity is null)
    {
      return Result.NotFound();
    }

    var entityId = entity.Id.Value.ToString();
    var ownerId = entity.UserId.Value;
    var gender = entity.Gender;
    var primaryPhoto = entity.PhotoUrl;
    var secondaryPhoto = entity.SecondaryPhotoUrl;

    await repository.DeleteAsync(entity, cancellationToken);
    await photoService.DeleteIfExistsAsync(primaryPhoto, cancellationToken);
    await photoService.DeleteIfExistsAsync(secondaryPhoto, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminBioDataDeleted,
      IsSuccess: true,
      EntityName: nameof(Core.BioDataAggregate.BioData),
      EntityId: entityId,
      StatusCode: 204,
      Details: $"Admin deleted {gender} bio-data profile owned by UserId={ownerId}."),
      cancellationToken);

    return Result.Success();
  }
}
