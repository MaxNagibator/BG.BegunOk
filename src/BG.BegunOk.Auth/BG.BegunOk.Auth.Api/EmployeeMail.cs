using System.Text;
using System.Text.Json;

namespace BG.BegunOk.Auth.Api;

internal sealed class EmployeeMail(HttpClient client, IConfiguration configuration, ILogger<EmployeeMail> logger)
{
    public async Task SendWelcomeAsync(string email)
    {
        if (configuration["Mail:DeliveryType"] != "Mock/File")
            return;

        try
        {
            var message = JsonSerializer.Serialize(new
            {
                to = email,
                subject = "Учётная запись Бегунка",
                body = "Для вас создана учётная запись сотрудника. Войдите с логином или email и паролем, полученным у администратора."
            });
            using var content = new StringContent(message, Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(
                configuration["Mail:InboxUrl"] ?? throw new InvalidOperationException("Set Mail:InboxUrl."),
                content);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(error, "Could not deliver employee welcome email to the local inbox.");
        }
    }
}
