using System.Security.Cryptography;
using System.Text;

namespace BlazorPurity.Infrastructure.Billing.Paddle;

public sealed class PaddleWebhookVerifier
{
    public bool Verify(
        string rawBody,
        string signatureHeader,
        string secret)
    {
        if (string.IsNullOrWhiteSpace(rawBody) ||
            string.IsNullOrWhiteSpace(signatureHeader) ||
            string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        string? timestamp = null;
        var signatures = new List<string>();

        foreach (var part in signatureHeader.Split(';'))
        {
            var pair = part.Split('=', 2);

            if (pair.Length != 2)
                continue;

            if (pair[0] == "ts")
                timestamp = pair[1];

            if (pair[0] == "h1")
                signatures.Add(pair[1]);
        }

        if (!long.TryParse(timestamp, out var unixTimestamp) ||
            signatures.Count == 0)
        {
            return false;
        }

        var eventTime = DateTimeOffset.FromUnixTimeSeconds(unixTimestamp);
        var age = DateTimeOffset.UtcNow - eventTime;

        // Five-second tolerance, consistent with Paddle SDK defaults.
        if (age.Duration() > TimeSpan.FromSeconds(5))
            return false;

        var payload = $"{timestamp}:{rawBody}";

        var key = Encoding.UTF8.GetBytes(secret);
        var message = Encoding.UTF8.GetBytes(payload);

        var hash = HMACSHA256.HashData(key, message);
        var expected = Convert.ToHexString(hash).ToLowerInvariant();

        var expectedBytes = Encoding.ASCII.GetBytes(expected);

        return signatures.Any(signature =>
        {
            var received = Encoding.ASCII.GetBytes(signature.ToLowerInvariant());

            return received.Length == expectedBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(
                       expectedBytes, received);
        });
    }
}