namespace BlazorPurity.Application.Billing;

public interface IPaddleCheckoutService
{
    Task<string> CreateTransactionAsync(
        string userId,
        string planCode,
        string billingInterval,
        CancellationToken cancellationToken = default);
}