namespace BG.BegunOk.Auth.Api.Dto.Auth;

public sealed record LoginRequest(string? Login, string? Email, string? Password);
