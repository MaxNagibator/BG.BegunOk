namespace BG.BegunOk.Auth.Business.Models;

public sealed record AccountIdentity(string Email, string? Login, string? LastName, string? FirstName, string? MiddleName);
