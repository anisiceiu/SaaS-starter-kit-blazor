using BlazorPurity.Application.Auditing.DTOs;
using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Infrastructure.Identity;
using BlazorPurity.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BlazorPurity.Web.Authentication;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapPurityAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            "/api/authentication/register",
            async (
                RegisterRequest request,
                UserManager<ApplicationUser> userManager,
                IIdentityEmailSender emailSender,
                IConfiguration configuration,
                ILoggerFactory loggerFactory) =>
            {
                var logger = loggerFactory.CreateLogger(
                    "RegistrationEndpoint");

                // Validate request
                var validationResults = new List<ValidationResult>();

                var isValid = Validator.TryValidateObject(
                    request,
                    new ValidationContext(request),
                    validationResults,
                    validateAllProperties: true);

                if (!isValid)
                {
                    return Results.ValidationProblem(
                        validationResults
                            .SelectMany(x => x.MemberNames.Select(
                                member => new
                                {
                                    member,
                                    error = x.ErrorMessage ?? "Invalid value."
                                }))
                            .GroupBy(x => x.member)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Select(v => v.error).ToArray()));
                }

                var email = request.Email.Trim();

                // Check existing email
                var existingUser = await userManager.FindByEmailAsync(email);

                if (existingUser is not null)
                {
                    return Results.Conflict(new
                    {
                        message = "An account with this email already exists."
                    });
                }

                // Create user
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = request.FullName.Trim(),
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(
                    user,
                    request.Password);

                if (!result.Succeeded)
                {
                    return Results.BadRequest(new
                    {
                        errors = result.Errors.Select(x => x.Description)
                    });
                }

                // Assign default role
                var roleResult = await userManager.AddToRoleAsync(
                    user,
                    "User");

                if (!roleResult.Succeeded)
                {
                    await userManager.DeleteAsync(user);

                    logger.LogError(
                        "Could not assign User role to {UserId}",
                        user.Id);

                    return Results.Problem(
                        "Could not complete account registration.");
                }

                // Generate email confirmation token
                var token = await userManager.GenerateEmailConfirmationTokenAsync(
                    user);

                var encodedToken = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(token));

                var publicBaseUrl = configuration["App:PublicBaseUrl"];

                if (string.IsNullOrWhiteSpace(publicBaseUrl))
                {
                    logger.LogError(
                        "App:PublicBaseUrl is not configured.");

                    return Results.Problem(
                        "Application URL is not configured.");
                }

                var confirmationUrl =
                        $"{publicBaseUrl.TrimEnd('/')}/api/authentication/confirm-email" +
                        $"?userId={Uri.EscapeDataString(user.Id)}" +
                        $"&token={Uri.EscapeDataString(encodedToken)}";

                await emailSender.SendConfirmationEmailAsync(
                    email,
                    confirmationUrl);

                return Results.Ok(new
                {
                    message = "Registration successful. Please check your email to confirm your account."
                });
            })
            .AllowAnonymous().DisableAntiforgery();



        endpoints.MapGet(
            "/api/authentication/confirm-email",
            async (
                string userId,
                string token,
                UserManager<ApplicationUser> userManager,
                ILoggerFactory loggerFactory) =>
            {
                var logger = loggerFactory.CreateLogger("EmailConfirmation");

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(token))
                {
                    return Results.BadRequest("Invalid confirmation link.");
                }

                var user = await userManager.FindByIdAsync(userId);

                if (user is null)
                {
                    return Results.BadRequest("Invalid confirmation link.");
                }

                if (await userManager.IsEmailConfirmedAsync(user))
                {
                    return Results.Redirect("/authentication/email-confirmed");
                }

                try
                {
                    var decodedToken = Encoding.UTF8.GetString(
                        WebEncoders.Base64UrlDecode(token));

                    var result = await userManager.ConfirmEmailAsync(
                        user,
                        decodedToken);

                    if (!result.Succeeded)
                    {
                        logger.LogWarning(
                            "Email confirmation failed for user {UserId}: {Errors}",
                            user.Id,
                            string.Join(", ", result.Errors.Select(e => e.Code)));

                        return Results.Redirect(
                            "/authentication/confirmation-failed");
                    }

                    return Results.Redirect(
                        "/authentication/email-confirmed");
                }
                catch (FormatException)
                {
                    return Results.BadRequest("Invalid confirmation token.");
                }
            })
            .AllowAnonymous();


        endpoints.MapPost(
            "/api/authentication/login",
            async (
                HttpContext context,
                IAntiforgery antiforgery,
                SignInManager<ApplicationUser> signInManager,
                UserManager<ApplicationUser> userManager,
                ILoggerFactory loggerFactory,
                IAuditLogService auditLogService) =>
            {
                // Validate anti-forgery token
                try
                {
                    await antiforgery.ValidateRequestAsync(context);
                }
                catch (AntiforgeryValidationException)
                {
                    return Results.BadRequest("Invalid security token. Refresh the page and try again.");
                }

                if (!context.Request.HasFormContentType)
                {
                    return Results.BadRequest("Invalid form submission.");
                }

                var form = await context.Request.ReadFormAsync();

                var email = form["Email"].ToString().Trim();
                var password = form["Password"].ToString();
                var rememberMe = string.Equals(
                    form["RememberMe"].ToString(),
                    "true",
                    StringComparison.OrdinalIgnoreCase);

                var returnUrl = form["ReturnUrl"].ToString();

                if (string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    return Results.Redirect("/authentication/login?error=invalid");
                }

                // Check account status
                var user = await userManager.FindByEmailAsync(email);

                if (user is not null && !user.IsActive)
                {
                    return Results.Redirect("/authentication/login?error=inactive");
                }

                // Authenticate using ASP.NET Core Identity
                var result = await signInManager.PasswordSignInAsync(
                    email,
                    password,
                    rememberMe,
                    lockoutOnFailure: true);


                var httpContext = context;

                await auditLogService.WriteAsync(new CreateAuditLogRequest
                {
                    ActorUserId = user.Id,
                    ActorEmail = user.Email,
                    Action = result.Succeeded
                        ? "LoginSucceeded"
                        : "LoginFailed",
                    EntityType = "Authentication",
                    EntityId = user.Id,
                    Description = result.Succeeded
                        ? "User signed in successfully."
                        : "User sign-in attempt failed.",
                    Outcome = result.Succeeded ? "Success" : "Failure",
                    IpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = httpContext.Request.Headers.UserAgent.ToString()
                });

                if (result.Succeeded)
                {
                    var isLocalReturnUrl =
                        !string.IsNullOrWhiteSpace(returnUrl) &&
                        returnUrl.StartsWith("/", StringComparison.Ordinal) &&
                        !returnUrl.StartsWith("//", StringComparison.Ordinal) &&
                        !returnUrl.StartsWith("/\\", StringComparison.Ordinal);

                    if (isLocalReturnUrl)
                    {
                        return Results.LocalRedirect(returnUrl);
                    }

                    return Results.Redirect("/admin");
                }

                if (result.IsLockedOut)
                {
                    return Results.Redirect("/authentication/login?error=locked");
                }

                if (result.IsNotAllowed)
                {
                    return Results.Redirect(
                        "/authentication/login?error=email-not-confirmed");
                }

                return Results.Redirect("/authentication/login?error=invalid");
            })
            .AllowAnonymous();


        endpoints.MapPost(
    "/api/authentication/logout",
    async (
        HttpContext context,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IAuditLogService auditLogService) =>
    {
        var user = await userManager.GetUserAsync(context.User);
        var wasAuthenticated = context.User.Identity?.IsAuthenticated == true;

        // Clears the Identity application cookie
        await signInManager.SignOutAsync();

        if (wasAuthenticated && user is not null)
        {
            await auditLogService.WriteAsync(new CreateAuditLogRequest
            {
                ActorUserId = user.Id,
                ActorEmail = user.Email,
                Action = "LogoutSucceeded",
                EntityType = "Authentication",
                EntityId = user.Id,
                Description = "User signed out.",
                Outcome = "Success",
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                UserAgent = context.Request.Headers.UserAgent.ToString()
            });
        }

        return Results.Ok(new { message = "Logged out successfully" });
    })
    .RequireAuthorization()
    .DisableAntiforgery();
        return endpoints;
    }
}