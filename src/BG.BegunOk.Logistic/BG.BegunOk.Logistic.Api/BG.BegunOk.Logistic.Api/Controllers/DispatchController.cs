using System.Net.Http.Headers;
using System.Security.Claims;
using BG.BegunOk.Logistic.Api.Dto.Deliveries;
using BG.BegunOk.Logistic.Api.Dto.Dispatch;
using BG.BegunOk.Logistic.Bll.Services;
using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Controllers;

/// <summary>
/// Управляет очередью диспетчера и доставками курьера.
/// </summary>
public static class DispatchController
{
    public static void MapRoutes(IEndpointRouteBuilder routes)
    {
        const string delivery = "/{customerId:guid}/{orderId:guid}";
        var manager = routes.MapGroup("/api/logistic/dispatch").RequireAuthorization("logistic.manage");
        manager.MapGet("", GetDispatchAsync);
        manager.MapGet(delivery + "/history", GetHistoryAsync);
        manager.MapPut(delivery + "/start", StartAsync);
        manager.MapPut(delivery + "/ready", ReadyAsync);
        manager.MapPut(delivery + "/courier", AssignAsync);
        var courier = routes.MapGroup("/api/logistic/courier").RequireAuthorization("logistic.courier");
        courier.MapGet("", GetCourierAsync);
        courier.MapPut(delivery + "/claim", ClaimAsync);
        courier.MapPut(delivery + "/complete", CompleteAsync);
    }

    private static async Task<DeliveryResponse[]> GetDispatchAsync(DeliveryService service, CancellationToken ct)
    {
        return (await service.GetDeliveriesAsync(ct)).Select(DeliveryResponse.From).ToArray();
    }

    private static async Task<IResult> GetHistoryAsync(Guid customerId, Guid orderId, DeliveryService service, CancellationToken ct)
    {
        var history = await service.GetHistoryAsync(customerId, orderId, ct);
        return history.Count == 0 ? Results.NotFound() : Results.Ok(history.Select(DeliveryHistoryResponse.From));
    }

    private static async Task<DeliveryResponse[]> GetCourierAsync(ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return (await service.GetCourierDeliveriesAsync(Actor(user), ct)).Select(DeliveryResponse.From).ToArray();
    }

    private static Task<IResult> StartAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return ApplyAsync(service, customerId, orderId, Actor(user), DispatchAction.Start, ct);
    }

    private static Task<IResult> ReadyAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return ApplyAsync(service, customerId, orderId, Actor(user), DispatchAction.Ready, ct);
    }

    private static Task<IResult> ClaimAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return ApplyAsync(service, customerId, orderId, Actor(user), DispatchAction.Claim, ct);
    }

    private static Task<IResult> CompleteAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, DeliveryService service, CancellationToken ct)
    {
        return ApplyAsync(service, customerId, orderId, Actor(user), DispatchAction.Complete, ct);
    }

    private static async Task<IResult> AssignAsync(Guid customerId, Guid orderId, AssignCourierRequest request,
        HttpContext context, IHttpClientFactory clients, DeliveryService service, CancellationToken ct)
    {
        try
        {
            using var client = clients.CreateClient("auth");
            using var lookup = new HttpRequestMessage(HttpMethod.Get, "/api/auth/logistics/couriers");
            lookup.Headers.Authorization = AuthenticationHeaderValue.Parse(context.Request.Headers.Authorization.ToString());
            using var response = await client.SendAsync(lookup, ct);
            if (!response.IsSuccessStatusCode)
                return Results.StatusCode(503);

            var couriers = await response.Content.ReadFromJsonAsync<CourierResponse[]>(ct);
            if (couriers is null || !couriers.Any(courier => courier.Id == request.CourierId))
                return Results.BadRequest(new { message = "Выберите действующего курьера." });
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            return Results.StatusCode(503);
        }

        return await ApplyAsync(service, customerId, orderId, request.CourierId, DispatchAction.Assign, ct, Actor(context.User));
    }

    private static async Task<IResult> ApplyAsync(DeliveryService service, Guid customerId, Guid orderId,
        Guid actor, DispatchAction action, CancellationToken ct, Guid? performedBy = null)
    {
        return await service.ApplyAsync(customerId, orderId, actor, action, ct, performedBy)
            ? Results.NoContent()
            : Results.Conflict(new { message = "Доставка уже изменилась или недоступна для этой операции. Обновите список." });
    }

    private static Guid Actor(ClaimsPrincipal user)
    {
        return Guid.Parse(user.FindFirstValue("sub")!);
    }
}
