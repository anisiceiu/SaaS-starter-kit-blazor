
using BlazorPurity.Infrastructure.Billing.Paddle;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

// Add the using statement for your existing PaddleOptions namespace.

namespace BlazorPurity.Infrastructure.Billing;

public sealed class PaddleWebhookSignatureValidator
{
    private const int TimestampToleranceSeconds = 5;

    private readonly PaddleOptions _options;

    public PaddleWebhookSignatureValidator(
        IOptions<PaddleOptions> options)
    {
        _options = options.Value;
    }

    public bool IsValid(string rawBody, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookSecret))
        {
            throw new InvalidOperationException(
                "Paddle webhook secret is not configured.");
        }

        if (string.IsNullOrWhiteSpace(rawBody) ||
            string.IsNullOrWhiteSpace(signatureHeader))
        {
            return false;
        }

        string? timestamp = null;
        var signatures = new List<string>();

        // Parse ts and all h1 values.
        foreach (var part in signatureHeader.Split(';'))
        {
            var separatorIndex = part.IndexOf('=');

            if (separatorIndex <= 0)
                continue;

            var key = part[..separatorIndex].Trim();
            var value = part[(separatorIndex + 1)..].Trim();

            if (key == "ts")
                timestamp = value;

            if (key == "h1" && !string.IsNullOrWhiteSpace(value))
                signatures.Add(value);
        }

        if (string.IsNullOrWhiteSpace(timestamp) ||
            signatures.Count == 0)
        {
            return false;
        }

        if (!long.TryParse(
                timestamp,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var timestampValue))
        {
            return false;
        }

        var currentTimestamp =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (Math.Abs(currentTimestamp - timestampValue) >
            TimestampToleranceSeconds)
        {
            return false;
        }

        // Paddle signs: timestamp + ":" + original raw request body.
        var signedPayload = $"{timestamp}:{rawBody}";

        using var hmac = new HMACSHA256(
            Encoding.UTF8.GetBytes(_options.WebhookSecret));

        var computedHash = hmac.ComputeHash(
            Encoding.UTF8.GetBytes(signedPayload));

        // Compare every supplied h1 signature.
        foreach (var signature in signatures)
        {
            try
            {
                var suppliedHash = Convert.FromHexString(signature);

                if (CryptographicOperations.FixedTimeEquals(
                        computedHash,
                        suppliedHash))
                {
                    return true;
                }
            }
            catch (FormatException)
            {
                // Ignore malformed signature and check other h1 values.
            }
        }

        return false;
    }
}
