using BlazorPurity.Application.Billing.DTOs;

public interface IBillingService
{
    Task<BillingOverviewDto> GetOverviewAsync(
         string userId,
         CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BillingTransactionDto>>
        GetBillingHistoryAsync(
            string userId,
            CancellationToken cancellationToken = default);

    Task<string> CreateCustomerPortalSessionAsync(
        string userId,
        CancellationToken cancellationToken = default);
}