
namespace BlazorPurity.Application.Billing;

public interface ISubscriptionAccessService
{
    Task<bool> HasAccessAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
