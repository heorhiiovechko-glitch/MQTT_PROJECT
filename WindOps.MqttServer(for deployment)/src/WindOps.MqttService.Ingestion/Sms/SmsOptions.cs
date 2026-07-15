namespace WindOps.MqttService.Ingestion.Sms;

public enum SmsProvider
{
    /// <summary>Writes alerts to the log instead of sending — the zero-setup default.</summary>
    Logging,
    /// <summary>Sends via an HTTP gateway configured under Sms:Http.</summary>
    Http,
}

/// <summary>SMS settings (bound from "Sms").</summary>
public sealed class SmsOptions
{
    public const string Section = "Sms";

    public SmsProvider Provider { get; set; } = SmsProvider.Logging;

    public HttpSmsOptions Http { get; set; } = new();
}

/// <summary>
/// Generic HTTP SMS gateway settings. Most providers expose a simple GET/POST endpoint; the
/// client fills these in without any code change. Placeholders {phone} and {message} are
/// URL-encoded and substituted into the URL and/or body.
/// </summary>
public sealed class HttpSmsOptions
{
    /// <summary>e.g. https://api.provider.com/send?to={phone}&amp;text={message}&amp;key=SECRET</summary>
    public string UrlTemplate { get; set; } = "";

    /// <summary>GET or POST.</summary>
    public string Method { get; set; } = "GET";

    /// <summary>Optional request body template (for POST), e.g. {"to":"{phone}","text":"{message}"}.</summary>
    public string? BodyTemplate { get; set; }

    /// <summary>Content-Type for the body (when BodyTemplate is set).</summary>
    public string ContentType { get; set; } = "application/json";

    /// <summary>Optional Authorization header value, e.g. "Bearer XXXX".</summary>
    public string? AuthorizationHeader { get; set; }

    public int TimeoutSeconds { get; set; } = 15;
}
