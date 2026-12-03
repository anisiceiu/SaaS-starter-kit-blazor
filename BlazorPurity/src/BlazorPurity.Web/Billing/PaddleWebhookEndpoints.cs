
using System.Text;
using System.Text.Json;
using BlazorPurity.Application.Billing.DTOs;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Infrastructure.Billing;

namespace BlazorPurity.Web.Endpoints;

public static class PaddleWebhookEndpoints
{

    public static IEndpointRouteBuilder MapPaddleWebhookEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            "/api/webhooks/paddle",
            HandlePaddleWebhookAsync)
            .AllowAnonymous()
            .DisableAntiforgery();

        return endpoints;
    }

    private static async Task<IResult> HandlePaddleWebhookAsync(
        HttpContext context,
        PaddleWebhookSignatureValidator signatureValidator,
        IPaddleWebhookService webhookService,
        CancellationToken cancellationToken)
    {
        try
        {
            using var reader = new StreamReader(
                context.Request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                leaveOpen: true);

            var rawBody = await reader.ReadToEndAsync(
                cancellationToken);

            var signatureHeader =
                context.Request.Headers["Paddle-Signature"]
                    .FirstOrDefault();

            if (!signatureValidator.IsValid(
                    rawBody,
                    signatureHeader))
            {
                

                return Results.Unauthorized();
            }

            var webhook =
                JsonSerializer.Deserialize<PaddleWebhookRequest>(
                    rawBody);

            if (webhook is null ||
                string.IsNullOrWhiteSpace(webhook.EventId) ||
                string.IsNullOrWhiteSpace(webhook.EventType) ||
                webhook.Data.ValueKind != JsonValueKind.Object)
            {
                return Results.BadRequest(new
                {
                    error = "Invalid Paddle webhook payload."
                });
            }

            var processed = await webhookService.ProcessAsync(
                webhook,
                cancellationToken);

            return Results.Ok(new
            {
                received = true,
                processed,
                eventId = webhook.EventId,
                eventType = webhook.EventType
            });
        }
        catch (JsonException exception)
        {
            

            return Results.BadRequest(new
            {
                error = "Invalid JSON payload."
            });
        }
        catch (Exception exception)
        {
            

            // Return 500 so Paddle can retry delivery.
            return Results.StatusCode(
                StatusCodes.Status500InternalServerError);
        }
    }
}
