namespace Portfolio.Core.UserAggregate.Specifications;

public sealed class UsersPagedSpec : Specification<User>
{
  public UsersPagedSpec(int skip, int take)
  {
    Query
      .OrderBy(x => x.Id)
      .Skip(skip)
      .Take(take);
  }
}
