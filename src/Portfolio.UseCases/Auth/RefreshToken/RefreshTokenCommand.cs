namespace Portfolio.UseCases.Auth.RefreshToken;

public record RefreshTokenCommand(string RefreshToken) : ICommand<Result<AuthResultDto>>
{
  // Redact sensitive token so logging behaviors never emit raw refresh tokens.
  public override string ToString()
    => "RefreshTokenCommand { RefreshToken = [REDACTED] }";
}
