
using BlazorPurity.Application.Billing.DTOs;

namespace BlazorPurity.Application.Billing.Interfaces;

public interface IPaddleWebhookService
{
    Task<bool> ProcessAsync(
        PaddleWebhookRequest webhook,
        CancellationToken cancellationToken = default);
}
