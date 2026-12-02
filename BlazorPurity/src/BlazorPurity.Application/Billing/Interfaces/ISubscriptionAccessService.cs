public interface ISubscriptionAccessService
{
    Task<bool> HasActiveSubscriptionAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAccessToFeatureAsync(
        string userId,
        string featureCode,
        CancellationToken cancellationToken = default);

    Task<string> GetCurrentPlanAsync(
        string userId,
        CancellationToken cancellationToken = default);
}