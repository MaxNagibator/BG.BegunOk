using BG.BegunOk.Orders.Api.Dto.Orders;

namespace BG.BegunOk.Orders.Api.Dto.StaffOrders;

public sealed record StaffOrderResponse(Guid CustomerId, OrderResponse Order);
