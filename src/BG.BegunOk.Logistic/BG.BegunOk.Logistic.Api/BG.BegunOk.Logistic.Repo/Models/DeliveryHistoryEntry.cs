namespace BG.BegunOk.Logistic.Repo.Models;

/// <summary>
/// Запись о состоянии заявки и её участниках в момент изменения.
/// </summary>
public sealed record DeliveryHistoryEntry(DateTimeOffset OccurredAt, string? PreviousStatus, string Status,
    Guid? ActorId, Guid? ManagerId, Guid? PickerId, Guid? CourierId, bool IsImported);
