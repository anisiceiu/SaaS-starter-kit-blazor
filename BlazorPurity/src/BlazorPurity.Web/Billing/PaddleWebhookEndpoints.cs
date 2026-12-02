
using BlazorPurity.Application.Billing.DTOs;
using BlazorPurity.Infrastructure.Billing;
using Microsoft.Build.Utilities;
using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;

namespace BlazorPurity.Web.Endpoints;

public static class PaddleWebhookEndpoints
{
    public static IEndpointRouteBuilder MapPaddleWebhookEndpoints(
        this IEndpointRouteBuilder endpoints)
    {

        endpoints.MapPost(
            "/api/webhooks/paddle",
            async (
                HttpContext context,
                ILoggerFactory loggerFactory,
                PaddleWebhookSignatureValidator signatureValidator) =>
            {
                var logger = loggerFactory.CreateLogger("PaddleWebhook");
                logger.LogInformation(
                "Webhook received. Method: {Method}, ContentType: {ContentType}, Path: {Path}",
                context.Request.Method,
                context.Request.ContentType,
                context.Request.Path);

                using var reader = new StreamReader(context.Request.Body);
                var rawBody = await reader.ReadToEndAsync();

                var signature = context.Request.Headers["Paddle-Signature"]
                    .FirstOrDefault();

                logger.LogInformation(
    "Webhook body length: {Length}",
    rawBody.Length);

                logger.LogInformation(
                    "Signature header present: {Present}",
                    !string.IsNullOrWhiteSpace(signature));

                var isValid = signatureValidator.IsValid(
                    rawBody,
                    signature);

                logger.LogInformation(
                    "Signature validation result: {IsValid}",
                    isValid);

                if (!signatureValidator.IsValid(rawBody, signature))
                {
                    return Results.Unauthorized();
                }

                var webhook =
                    JsonSerializer.Deserialize<PaddleWebhookRequest>(
                        rawBody);

                if (webhook is null ||
                    string.IsNullOrWhiteSpace(webhook.EventId) ||
                    string.IsNullOrWhiteSpace(webhook.EventType))
                {
                    return Results.BadRequest(new
                    {
                        error = "Invalid webhook payload"
                    });
                }

                return Results.Ok(new
                {
                    received = true,
                    eventId = webhook.EventId,
                    eventType = webhook.EventType
                });
            })
            .AllowAnonymous()
            .DisableAntiforgery();


        return endpoints;
    }

    private static async Task<IResult> HandlePaddleWebhookAsync(
        HttpContext context,
        PaddleWebhookSignatureValidator signatureValidator,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("PaddleWebhook");

        try
        {
            logger.LogInformation(
                "Paddle webhook endpoint reached. ContentType: {ContentType}",
                context.Request.ContentType);

            if (!context.Request.HasJsonContentType())
            {
                return Results.BadRequest(new
                {
                    error = "Expected application/json",
                    receivedContentType = context.Request.ContentType
                });
            }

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
                logger.LogWarning(
                    "Paddle webhook signature verification failed.");

                return Results.Unauthorized();
            }

            var webhook =
                JsonSerializer.Deserialize<PaddleWebhookRequest>(
                    rawBody);

            if (webhook is null ||
                string.IsNullOrWhiteSpace(webhook.EventId) ||
                string.IsNullOrWhiteSpace(webhook.EventType))
            {
                return Results.BadRequest(new
                {
                    error = "Invalid webhook payload"
                });
            }

            logger.LogInformation(
                "Paddle webhook received. EventId: {EventId}, EventType: {EventType}",
                webhook.EventId,
                webhook.EventType);

            return Results.Ok(new
            {
                received = true,
                eventId = webhook.EventId,
                eventType = webhook.EventType
            });
        }
        catch (JsonException exception)
        {
            logger.LogWarning(
                exception,
                "Invalid Paddle webhook JSON.");

            return Results.BadRequest(new
            {
                error = "Invalid JSON payload"
            });
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Unexpected Paddle webhook error.");

            return Results.StatusCode(
                StatusCodes.Status500InternalServerError);
        }
    }
}
