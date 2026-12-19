namespace Portfolio.Core.UserAggregate.Specifications;

public class UserByEmailSpec : SingleResultSpecification<User>
{
  public UserByEmailSpec(string email)
  {
    var normalizedEmail = User.NormalizeEmail(email);
    Query.Where(user => user.Email == normalizedEmail);
  }
}
