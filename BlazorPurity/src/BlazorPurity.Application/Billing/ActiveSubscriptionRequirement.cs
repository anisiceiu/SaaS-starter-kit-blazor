using Microsoft.AspNetCore.Authorization;

namespace BlazorPurity.Application.Billing;

public sealed class ActiveSubscriptionRequirement
    : IAuthorizationRequirement
{
}