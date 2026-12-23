using System.Security.Claims;
using BG.BegunOk.Logistic.Api.Dto.Picking;
using BG.BegunOk.Logistic.Bll.Services;
using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Controllers;

/// <summary>
/// Отдаёт заказы к сборке и фиксирует готовность к доставке.
/// </summary>
public static class PickingController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/logistic/picker").RequireAuthorization("logistic.picker");
        group.MapGet("", GetOrdersAsync);
        group.MapPut("/{customerId:guid}/{orderId:guid}/ready", MarkReadyAsync);
    }

    private static async Task<PickingOrderResponse[]> GetOrdersAsync(ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return (await service.GetPickingDeliveriesAsync(Guid.Parse(user.FindFirstValue("sub")!), ct)).Select(PickingOrderResponse.From).ToArray();
    }

    private static async Task<IResult> MarkReadyAsync(Guid customerId, Guid orderId, ClaimsPrincipal user,
        DeliveryService service, CancellationToken ct)
    {
        var pickerId = Guid.Parse(user.FindFirstValue("sub")!);
        return await service.ApplyAsync(customerId, orderId, pickerId, DispatchAction.Pick, ct)
            ? Results.NoContent()
            : Results.Conflict(new { message = "Заказ уже обработан. Обновите список сборки." });
    }
}
