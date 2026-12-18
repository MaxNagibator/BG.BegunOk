using System.Net;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

/// <summary>
/// Подменяет ответы склада и логистики на уровне HTTP.
/// </summary>
public sealed class TestDependenciesHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        var status = (uri.Host, request.Method.Method, uri.AbsolutePath) switch
        {
            ("warehouse.test", "GET", "/healthz") => HttpStatusCode.OK,
            ("warehouse.test", "PUT", var path) when path.StartsWith("/stock/", StringComparison.Ordinal)
                => HttpStatusCode.NoContent,
            ("logistic.test", "PUT", var path) when path.StartsWith("/internal/deliveries/", StringComparison.Ordinal)
                => HttpStatusCode.NoContent,
            _ => HttpStatusCode.NotFound
        };
        return Task.FromResult(new HttpResponseMessage(status));
    }
}
