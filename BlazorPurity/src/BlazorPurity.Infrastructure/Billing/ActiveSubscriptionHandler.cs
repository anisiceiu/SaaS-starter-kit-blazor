using System.Security.Claims;
using BlazorPurity.Application.Billing;
using Microsoft.AspNetCore.Authorization;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class ActiveSubscriptionHandler
    : AuthorizationHandler<ActiveSubscriptionRequirement>
{
    private readonly ISubscriptionAccessService _accessService;

    public ActiveSubscriptionHandler(
        ISubscriptionAccessService accessService)
    {
        _accessService = accessService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ActiveSubscriptionRequirement requirement)
    {
        // Admin users bypass subscription requirement
        if (context.User.IsInRole("SuperAdmin") ||
            context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return;
        }

        var userId = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return;

        var hasAccess = await _accessService.HasAccessAsync(userId);

        if (hasAccess)
            context.Succeed(requirement);
    }
}