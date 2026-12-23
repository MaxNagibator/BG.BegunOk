using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Deliveries;

/// <summary>
/// Заявка на доставку из сервиса заказов.
/// </summary>
/// <param name="Address">Адрес доставки.</param>
/// <param name="Items">Позиции заказа.</param>
/// <param name="CreatedAt">Время оформления заказа.</param>
public sealed record DeliveryRequest(string Address, DeliveryItem[] Items, DateTimeOffset CreatedAt);
