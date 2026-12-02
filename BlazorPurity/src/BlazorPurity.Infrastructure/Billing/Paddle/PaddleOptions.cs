namespace BlazorPurity.Infrastructure.Billing.Paddle;

public class PaddleOptions
{
    public const string SectionName = "Paddle";
    public string Environment { get; set; } = "Sandbox";
    public string ClientSideToken { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = string.Empty;

    public Dictionary<string, PaddlePlanOptions> Plans { get; set; }
        = new();
}

public class PaddlePlanOptions
{
    public string ProductId { get; set; } = string.Empty;
    public string MonthlyPriceId { get; set; } = string.Empty;
    public string YearlyPriceId { get; set; } = string.Empty;
}