namespace Portfolio.UseCases.Auth.Login;

public record LoginCommand(string Email, string Password) : ICommand<Result<AuthResultDto>>
{
  // Redact sensitive fields so logging behaviors never emit plaintext passwords.
  public override string ToString()
    => $"LoginCommand {{ Email = {Email}, Password = [REDACTED] }}";
}
