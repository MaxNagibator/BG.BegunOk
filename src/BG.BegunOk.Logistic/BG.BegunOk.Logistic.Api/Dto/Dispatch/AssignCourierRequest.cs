namespace BG.BegunOk.Logistic.Api.Dto.Dispatch;

/// <summary>
/// Курьер для готовой доставки.
/// </summary>
/// <param name="CourierId">Идентификатор действующего курьера.</param>
public sealed record AssignCourierRequest(Guid CourierId);
