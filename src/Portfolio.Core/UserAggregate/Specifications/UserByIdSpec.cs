namespace Portfolio.Core.UserAggregate.Specifications;

public class UserByIdSpec : SingleResultSpecification<User>
{
  public UserByIdSpec(UserId userId) =>
    Query.Where(user => user.Id == userId);
}
