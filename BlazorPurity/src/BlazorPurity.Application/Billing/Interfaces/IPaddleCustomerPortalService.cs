
namespace BlazorPurity.Application.Billing;

public interface IPaddleCustomerPortalService
{
    Task<string> CreateSessionAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
