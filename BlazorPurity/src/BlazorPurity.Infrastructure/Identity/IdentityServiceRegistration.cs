using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Infrastructure.Identity;
using BlazorPurity.Infrastructure.Persistence.PostgreSQL;
using BlazorPurity.Infrastructure.Persistence.SqlServer;
using global::BlazorPurity.Infrastructure.Persistence.SqlServer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace BlazorPurity.Infrastructure.Identity
{

 
    public static class IdentityServiceRegistration
    {
        public static IServiceCollection AddPurityIdentity(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var provider = configuration["Database:Provider"];

            if (string.IsNullOrWhiteSpace(provider))
                throw new InvalidOperationException(
                    "Database provider is not configured.");

            if (provider.Equals(
                "PostgreSQL",
                StringComparison.OrdinalIgnoreCase))
            {
                var connectionString =
                    configuration.GetConnectionString("PostgreSQL")
                    ?? throw new InvalidOperationException(
                        "PostgreSQL connection string is missing.");

                services.AddScoped<IAuditLogDbContext>(sp =>
                    sp.GetRequiredService<PostgresApplicationDbContext>());

                services.AddScoped<IBillingDbContext>(
                provider => provider.GetRequiredService<PostgresApplicationDbContext>());

                services.AddDbContext<PostgresApplicationDbContext>(
                    options => options.UseNpgsql(
                        connectionString,
                        sql => sql.MigrationsAssembly(
                            typeof(PostgresApplicationDbContext)
                                .Assembly.FullName)));

                services.AddIdentityCore<ApplicationUser>()
                        .AddRoles<IdentityRole>()
                        .AddSignInManager()
                        .AddEntityFrameworkStores<PostgresApplicationDbContext>()
                        .AddDefaultTokenProviders();


                services.ConfigureApplicationCookie(options =>
                {
                    options.LoginPath = "/authentication/login";
                    options.AccessDeniedPath = "/authentication/login?error=forbidden";
                    options.ReturnUrlParameter = "returnUrl";

                    // These defaults are fine — don't override Path/Domain unless needed
                    options.Cookie.Name = ".BlazorPurity.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    // Do NOT set Cookie.Path unless you know you need to
                });

            }
            else if (provider.Equals(
                "SqlServer",
                StringComparison.OrdinalIgnoreCase))
            {
                var connectionString =
                    configuration.GetConnectionString("SqlServer")
                    ?? throw new InvalidOperationException(
                        "SQL Server connection string is missing.");


                services.AddScoped<IAuditLogDbContext>(sp =>
                    sp.GetRequiredService<SqlServerApplicationDbContext>());

                services.AddScoped<IBillingDbContext>(
                provider => provider.GetRequiredService<SqlServerApplicationDbContext>());

                services.AddDbContext<SqlServerApplicationDbContext>(
                    options => options.UseSqlServer(
                        connectionString,
                        sql => sql.MigrationsAssembly(
                            typeof(SqlServerApplicationDbContext)
                                .Assembly.FullName)));

                services
                     .AddIdentityCore<ApplicationUser>()
                     .AddRoles<IdentityRole>()
                     .AddSignInManager()
                     .AddEntityFrameworkStores<SqlServerApplicationDbContext>()
                     .AddDefaultTokenProviders();

                services.ConfigureApplicationCookie(options =>
                {
                    options.LoginPath = "/authentication/login";
                    options.AccessDeniedPath = "/authentication/login?error=forbidden";
                    options.ReturnUrlParameter = "returnUrl";

                    // These defaults are fine — don't override Path/Domain unless needed
                    options.Cookie.Name = ".BlazorPurity.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    // Do NOT set Cookie.Path unless you know you need to
                });
            }
            else
            {
                throw new InvalidOperationException(
                    $"Unsupported database provider: {provider}");
            }

            services.Configure<IdentityOptions>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.SignIn.RequireConfirmedEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan =
                    TimeSpan.FromMinutes(15);

                options.Lockout.AllowedForNewUsers = true;
            });

            return services;
        }
    }

}
