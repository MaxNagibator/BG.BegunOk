namespace BG.BegunOk.Logistic.Repo.Models;

public sealed record Delivery(Guid CustomerId, Guid OrderId, DeliveryOrder Order, DateTimeOffset ReceivedAt,
    string Status, Guid? ManagerId, Guid? CourierId, DateTimeOffset? DeliveredAt, Guid? PickerId, DateTimeOffset? PickedUpAt);
