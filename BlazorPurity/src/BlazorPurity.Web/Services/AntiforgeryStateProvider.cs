using Microsoft.AspNetCore.Antiforgery;

namespace BlazorPurity.Web.Services;

/// <summary>
/// Provides antiforgery tokens for Blazor components in public (non-authenticated) pages.
/// </summary>
public class CustomAntiforgeryStateProvider
{
    private readonly IAntiforgery _antiforgery;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private AntiforgeryTokenSet? _tokenSet;

    public CustomAntiforgeryStateProvider(IAntiforgery antiforgery, IHttpContextAccessor httpContextAccessor)
    {
        _antiforgery = antiforgery;
        _httpContextAccessor = httpContextAccessor;
    }

    public AntiforgeryTokenSet GetAntiforgeryToken()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            throw new InvalidOperationException("HttpContext is not available.");
        }

        // Cache the token set to avoid generating multiple tokens for the same request
        _tokenSet ??= _antiforgery.GetAndStoreTokens(httpContext);

        return _tokenSet;
    }
}
