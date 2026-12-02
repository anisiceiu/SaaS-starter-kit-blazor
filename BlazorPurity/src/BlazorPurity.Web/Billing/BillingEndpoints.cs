using BlazorPurity.Application.Billing;
using BlazorPurity.Infrastructure.Identity;

using Microsoft.AspNetCore.Identity;

namespace BlazorPurity.Web.Endpoints;

public static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBillingEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            "/api/billing/checkout",
            async (
                CheckoutRequest request,
                HttpContext httpContext,
                UserManager<ApplicationUser> userManager,
                IPaddleCheckoutService checkoutService,
                CancellationToken cancellationToken) =>
            {
                var user = await userManager.GetUserAsync(
                    httpContext.User);

                if (user is null)
                {
                    return Results.Unauthorized();
                }

                if (!user.IsActive)
                {
                    return Results.Forbid();
                }

                if (!user.EmailConfirmed)
                {
                    return Results.BadRequest(new
                    {
                        message = "Please confirm your email before subscribing."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.PlanCode) ||
                    string.IsNullOrWhiteSpace(request.BillingInterval))
                {
                    return Results.BadRequest(new
                    {
                        message = "Plan and billing interval are required."
                    });
                }

                try
                {
                    var transactionId =
                        await checkoutService.CreateTransactionAsync(
                            user.Id,
                            request.PlanCode,
                            request.BillingInterval,
                            cancellationToken);

                    return Results.Ok(new CheckoutResponse(
                        transactionId));
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(new
                    {
                        message = ex.Message
                    });
                }
            })
            .RequireAuthorization();

        return endpoints;
    }

    public sealed record CheckoutRequest(
        string PlanCode,
        string BillingInterval);

    public sealed record CheckoutResponse(
        string TransactionId);
}