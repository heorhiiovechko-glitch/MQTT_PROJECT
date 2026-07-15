using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.Ingestion.Sms;

/// <summary>
/// Sends SMS via a generic HTTP gateway described entirely by configuration, so the client can
/// point it at their provider (Twilio, a local aggregator, etc.) without any code change.
/// </summary>
public sealed class HttpSmsSender : ISmsSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly HttpSmsOptions _options;
    private readonly ILogger<HttpSmsSender> _logger;

    public HttpSmsSender(
        IHttpClientFactory httpClientFactory,
        IOptions<SmsOptions> options,
        ILogger<HttpSmsSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value.Http;
        _logger = logger;
    }

    public async Task SendAsync(string phoneNumber, string message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.UrlTemplate))
        {
            _logger.LogWarning("Sms:Http:UrlTemplate is not configured — cannot send SMS to {Phone}.", phoneNumber);
            return;
        }

        string url = Fill(_options.UrlTemplate, phoneNumber, message);
        using var request = new HttpRequestMessage(new HttpMethod(_options.Method.ToUpperInvariant()), url);

        if (!string.IsNullOrEmpty(_options.BodyTemplate))
            request.Content = new StringContent(Fill(_options.BodyTemplate, phoneNumber, message), Encoding.UTF8, _options.ContentType);

        if (!string.IsNullOrEmpty(_options.AuthorizationHeader))
            request.Headers.TryAddWithoutValidation("Authorization", _options.AuthorizationHeader);

        var client = _httpClientFactory.CreateClient(nameof(HttpSmsSender));
        client.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);

        using var response = await client.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            _logger.LogInformation("SMS sent to {Phone} ({Status}).", phoneNumber, (int)response.StatusCode);
        else
            _logger.LogError("SMS gateway returned {Status} for {Phone}.", (int)response.StatusCode, phoneNumber);
    }

    private static string Fill(string template, string phone, string message) =>
        template
            .Replace("{phone}", Uri.EscapeDataString(phone))
            .Replace("{message}", Uri.EscapeDataString(message));
}
