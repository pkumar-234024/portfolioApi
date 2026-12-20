using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.ContributorAggregate;
using Portfolio.Core.UserAggregate;
using Vogen;

namespace Portfolio.Infrastructure.Data.Config;

[EfCoreConverter<ContributorId>]
[EfCoreConverter<ContributorName>]
[EfCoreConverter<UserId>]
[EfCoreConverter<AuditLogId>]
[EfCoreConverter<BioDataId>]
[EfCoreConverter<EducationItemId>]
internal partial class VogenEfCoreConverters;
