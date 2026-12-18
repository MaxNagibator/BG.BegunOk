namespace BG.BegunOk.Logistic.Repo.Models;

public sealed record DeliveryOrder(string Address, DeliveryItem[] Items, DateTimeOffset CreatedAt);
