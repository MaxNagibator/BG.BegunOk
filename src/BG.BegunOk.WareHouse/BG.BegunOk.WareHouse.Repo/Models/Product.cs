namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record Product(Guid Id, string Article, string? Name, int Available, bool IsDeleted);
