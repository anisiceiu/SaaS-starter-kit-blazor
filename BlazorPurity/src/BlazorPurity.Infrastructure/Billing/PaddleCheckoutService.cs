using BlazorPurity.Application.Billing;
using BlazorPurity.Infrastructure.Billing.Paddle;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class PaddleCheckoutService : IPaddleCheckoutService
{
    private readonly HttpClient _httpClient;
    private readonly PaddleOptions _options;

    public PaddleCheckoutService(
        HttpClient httpClient,
        IOptions<PaddleOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<string> CreateTransactionAsync(
        string userId,
        string planCode,
        string billingInterval,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "Paddle API key is not configured.");

        if (!_options.Plans.TryGetValue(planCode, out var plan))
            throw new InvalidOperationException(
                "Invalid subscription plan.");

        var priceId = billingInterval.ToLowerInvariant() switch
        {
            "monthly" => plan.MonthlyPriceId,
            "yearly" => plan.YearlyPriceId,
            _ => throw new InvalidOperationException(
                "Invalid billing interval.")
        };

        if (string.IsNullOrWhiteSpace(priceId) ||
            !priceId.StartsWith("pri_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The Paddle Price ID is not configured correctly.");
        }

        var requestBody = new
        {
            items = new[]
            {
                new
                {
                    price_id = priceId,
                    quantity = 1
                }
            },

            collection_mode = "automatic",

            custom_data = new
            {
                app_user_id = userId,
                plan_code = planCode,
                billing_interval = billingInterval
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "transactions");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.ApiKey);

        request.Headers.Add("Paddle-Version", "1");

        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Paddle transaction creation failed: {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);

        if (!document.RootElement.TryGetProperty(
                "data", out var data) ||
            !data.TryGetProperty("id", out var idElement))
        {
            throw new InvalidOperationException(
                "Paddle did not return a transaction ID.");
        }

        var transactionId = idElement.GetString();

        if (string.IsNullOrWhiteSpace(transactionId) ||
            !transactionId.StartsWith("txn_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Paddle returned an invalid transaction ID.");
        }

        return transactionId;
    }
}