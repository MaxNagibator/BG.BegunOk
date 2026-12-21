using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Dispatch;

/// <summary>
/// Изменение этапа доставки или состава ответственных.
/// </summary>
public sealed record DeliveryHistoryResponse(DateTimeOffset OccurredAt, string? PreviousStatus, string Status,
    Guid? ActorId, Guid? ManagerId, Guid? PickerId, Guid? CourierId, bool IsImported)
{
    public static DeliveryHistoryResponse From(DeliveryHistoryEntry entry)
    {
        return new(entry.OccurredAt, entry.PreviousStatus, entry.Status, entry.ActorId, entry.ManagerId,
            entry.PickerId, entry.CourierId, entry.IsImported);
    }
}
