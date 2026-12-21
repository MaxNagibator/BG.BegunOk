using System.Net;
using System.Net.Http.Json;

namespace BG.BegunOk.Logistic.Api.IntegrationTests;

/// <summary>
/// Подменяет справочник действующих курьеров для сценариев назначения.
/// </summary>
public sealed class CourierDirectoryHandler : HttpMessageHandler
{
    public static Guid CourierId { get; } = Guid.NewGuid();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.AbsolutePath != "/api/auth/logistics/couriers" || request.Headers.Authorization is null)
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden));

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new[] { new { Id = CourierId, Label = "courier" } })
        });
    }
}
