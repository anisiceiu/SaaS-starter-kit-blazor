
using BlazorPurity.Application.Billing;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Infrastructure.Billing.Paddle;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class PaddleCustomerPortalService
    : IPaddleCustomerPortalService
{
    private readonly HttpClient _httpClient;
    private readonly IBillingDbContext _db;
    private readonly PaddleOptions _options;

    public PaddleCustomerPortalService(
        HttpClient httpClient,
        IBillingDbContext db,
        IOptions<PaddleOptions> options)
    {
        _httpClient = httpClient;
        _db = db;
        _options = options.Value;

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "Paddle API key is not configured.");

        if (!Uri.TryCreate(
            _options.ApiBaseUrl,
            UriKind.Absolute,
            out var baseAddress))
        {
            throw new InvalidOperationException(
                "Paddle API base URL is invalid.");
        }

        _httpClient.BaseAddress = new Uri(
            baseAddress.ToString().TrimEnd('/') + "/");

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.ApiKey);

        _httpClient.DefaultRequestHeaders.Remove(
            "Paddle-Version");

        _httpClient.DefaultRequestHeaders.Add(
            "Paddle-Version",
            "1");
    }

    public async Task<string> CreateSessionAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var subscriptions = await _db.Subscriptions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync(cancellationToken);

        var customerId = subscriptions
            .Select(x => x.PaddleCustomerId)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new InvalidOperationException(
                "No Paddle customer is associated with this account.");
        }

        // All subscriptions passed to Paddle must belong
        // to the same Paddle customer.
        if (subscriptions.Any(x =>
            !string.IsNullOrWhiteSpace(x.PaddleCustomerId) &&
            x.PaddleCustomerId != customerId))
        {
            throw new InvalidOperationException(
                "Multiple Paddle customers found for this account.");
        }

        var subscriptionIds = subscriptions
            .Where(x => !string.IsNullOrWhiteSpace(
                x.PaddleSubscriptionId))
            .Select(x => x.PaddleSubscriptionId)
            .Distinct()
            .ToArray();

        var request = new PortalSessionRequest
        {
            SubscriptionIds = subscriptionIds
        };

        var response = await _httpClient.PostAsJsonAsync(
            $"customers/{Uri.EscapeDataString(customerId)}/portal-sessions",
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
                $"Paddle Customer Portal API failed. " +
                $"Status: {(int)response.StatusCode}. " +
                $"Response: {errorBody}",
                null,
                response.StatusCode);
        }

        var result = await response.Content
            .ReadFromJsonAsync<PortalSessionResponse>(
                cancellationToken: cancellationToken);

        var url = result?.Data?.Urls?.General?.Overview;

        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException(
                "Paddle did not return a customer portal URL.");
        }

        return url;
    }

    private sealed class PortalSessionRequest
    {
        [JsonPropertyName("subscription_ids")]
        public string[] SubscriptionIds { get; set; }
            = Array.Empty<string>();
    }

    private sealed class PortalSessionResponse
    {
        [JsonPropertyName("data")]
        public PortalSessionData? Data { get; set; }
    }

    private sealed class PortalSessionData
    {
        [JsonPropertyName("urls")]
        public PortalUrls? Urls { get; set; }
    }

    private sealed class PortalUrls
    {
        [JsonPropertyName("general")]
        public PortalGeneralUrls? General { get; set; }
    }

    private sealed class PortalGeneralUrls
    {
        [JsonPropertyName("overview")]
        public string? Overview { get; set; }
    }
}
