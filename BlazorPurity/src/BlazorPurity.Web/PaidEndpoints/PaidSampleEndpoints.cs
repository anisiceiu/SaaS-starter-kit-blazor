using Microsoft.AspNetCore.Authorization;

namespace BlazorPurity.Web.Endpoints;

public static class PaidSampleEndpoints
{
    public static IEndpointRouteBuilder MapPaidSampleEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/paid")
            .RequireAuthorization("RequireActiveSubscription");

        group.MapGet("/dashboard", () =>
        {
            return Results.Ok(new
            {
                Success = true,
                Message = "Paid API access granted.",
                Data = new
                {
                    TotalProjects = 25,
                    ActiveProjects = 18,
                    MonthlyRevenue = 12500.00,
                    Currency = "USD"
                }
            });
        });

        group.MapGet("/reports", () =>
        {
            return Results.Ok(new
            {
                Success = true,
                Message = "Premium reports loaded.",
                Reports = new[]
                {
                    new
                    {
                        Id = 1,
                        Name = "Monthly Revenue Report"
                    },
                    new
                    {
                        Id = 2,
                        Name = "Subscription Analytics"
                    }
                }
            });
        });

        return app;
    }
}