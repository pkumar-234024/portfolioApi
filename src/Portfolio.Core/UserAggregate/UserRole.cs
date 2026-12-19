namespace Portfolio.Core.UserAggregate;

public class UserRole : SmartEnum<UserRole>
{
  public static readonly UserRole User = new(nameof(User), 1);
  public static readonly UserRole Admin = new(nameof(Admin), 2);

  protected UserRole(string name, int value) : base(name, value) { }
}
