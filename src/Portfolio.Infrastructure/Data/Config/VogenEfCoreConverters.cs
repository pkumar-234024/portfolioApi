using Portfolio.Core.ContributorAggregate;
using Vogen;

namespace Portfolio.Infrastructure.Data.Config;

[EfCoreConverter<ContributorId>]
[EfCoreConverter<ContributorName>]
internal partial class VogenEfCoreConverters;
