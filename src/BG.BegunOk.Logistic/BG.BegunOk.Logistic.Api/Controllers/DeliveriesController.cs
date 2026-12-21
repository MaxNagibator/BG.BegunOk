using System.Security.Cryptography;
using System.Text;
using BG.BegunOk.Logistic.Api.Dto.Deliveries;
using BG.BegunOk.Logistic.Bll.Services;
using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Controllers;

public static class DeliveriesController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints, byte[] expectedKey)
    {
        endpoints.MapPut("/internal/deliveries/{customerId:guid}/{orderId:guid}", PutDelivery);
        var staff = endpoints.MapGroup("/api/staff/deliveries").RequireAuthorization("orders.manage");
        staff.MapGet("", GetDeliveries);
        staff.MapGet("/{customerId:guid}/{orderId:guid}", GetDelivery);

        async Task<IResult> PutDelivery(Guid customerId, Guid orderId, DeliveryRequest request, HttpContext context,
            DeliveryService deliveries, PickerDirectoryClient pickerDirectory, CancellationToken cancellationToken)
        {
            var suppliedKey = context.Request.Headers["X-Logistic-Key"].ToString();
            if (string.IsNullOrWhiteSpace(suppliedKey) ||
                !CryptographicOperations.FixedTimeEquals(expectedKey, SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey))))
                return Results.Unauthorized();

            if (customerId == Guid.Empty || orderId == Guid.Empty || request.Address?.Trim() is not { Length: >= 5 and <= 240 } ||
                request.CreatedAt == default || request.Items is not { Length: > 0 })
                return Results.BadRequest();

            foreach (var item in request.Items)
                if (item is null || string.IsNullOrWhiteSpace(item.ProductId) ||
                    string.IsNullOrWhiteSpace(item.Name) || item.Quantity is < 1 or > 20)
                    return Results.BadRequest();

            if (await deliveries.GetDeliveryAsync(customerId, orderId, cancellationToken) is not null)
                return Results.NoContent();

            var pickerId = await pickerDirectory.FindPickerAsync(cancellationToken);
            if (pickerId is null)
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

            await deliveries.AcceptAsync(customerId, orderId,
                new DeliveryOrder(request.Address, request.Items, request.CreatedAt), pickerId.Value, cancellationToken);
            return Results.NoContent();
        }
    }

    private static async Task<DeliveryResponse[]> GetDeliveries(DeliveryService deliveries, CancellationToken cancellationToken)
    {
        return (await deliveries.GetDeliveriesAsync(cancellationToken)).Select(DeliveryResponse.From).ToArray();
    }

    private static async Task<IResult> GetDelivery(Guid customerId, Guid orderId, DeliveryService deliveries,
        CancellationToken cancellationToken)
    {
        var delivery = await deliveries.GetDeliveryAsync(customerId, orderId, cancellationToken);
        return delivery is null ? Results.NotFound() : Results.Ok(DeliveryResponse.From(delivery));
    }
}
