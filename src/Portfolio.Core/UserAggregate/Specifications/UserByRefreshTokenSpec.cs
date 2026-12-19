namespace Portfolio.Core.UserAggregate.Specifications;

public class UserByRefreshTokenSpec : SingleResultSpecification<User>
{
  public UserByRefreshTokenSpec(string refreshToken) =>
    Query.Where(user => user.RefreshToken == refreshToken);
}
