using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;



namespace BlazorPurity.Infrastructure.Identity
{



    public static class IdentitySeeder
    {
        private static readonly string[] Roles =
        [
            "SuperAdmin",
        "Admin",
        "User"
        ];

        public static async Task SeedAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in Roles)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role: {role}. " +
                        string.Join(", ",
                            result.Errors.Select(x => x.Description)));
                }
            }
        }
    }

}
