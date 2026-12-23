namespace BG.BegunOk.Logistic.Api.Dto.Dispatch;

/// <summary>
/// Действующий курьер из справочника сотрудников.
/// </summary>
public sealed record CourierResponse(Guid Id, string Label);
