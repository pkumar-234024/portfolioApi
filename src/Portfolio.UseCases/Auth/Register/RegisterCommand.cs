namespace Portfolio.UseCases.Auth.Register;

public record RegisterCommand(string FullName, string Email, string Password) : ICommand<Result<AuthResultDto>>
{
  // Redact sensitive fields so logging behaviors never emit plaintext passwords.
  public override string ToString()
    => $"RegisterCommand {{ FullName = {FullName}, Email = {Email}, Password = [REDACTED] }}";
}
