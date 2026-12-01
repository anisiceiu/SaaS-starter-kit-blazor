using BlazorPurity.Application.Admin.DTOs;
using BlazorPurity.Application.Admin.Interfaces;
using BlazorPurity.Application.Auditing.DTOs;
using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Infrastructure.Auditing;
// Replace with your actual ApplicationUser namespace
using BlazorPurity.Infrastructure.Identity;
using global::BlazorPurity.Application.Admin.DTOs;
using global::BlazorPurity.Application.Admin.Interfaces;
using global::BlazorPurity.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;


namespace BlazorPurity.Infrastructure.Admin
{
    

    public sealed class AdminUserService(
        UserManager<ApplicationUser> userManager,IAuditLogService auditLogService)
        : IAdminUserService
    {

        public async Task<PagedResult<AdminUserDto>> GetUsersAsync(
            UserListRequest request,
            CancellationToken cancellationToken = default)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = userManager.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();

                query = query.Where(x =>
                    (x.FullName != null && x.FullName.Contains(search)) ||
                    (x.Email != null && x.Email.Contains(search)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderByDescending(x => x.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = new List<AdminUserDto>();

            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);

                items.Add(new AdminUserDto
                {
                    Id = user.Id,
                    FullName = user.FullName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    IsActive = user.IsActive,
                    EmailConfirmed = user.EmailConfirmed,
                    CreatedAtUtc = user.CreatedAtUtc,
                    LastLoginAtUtc = user.LastLoginAtUtc,
                    Roles = roles
                });
            }

            return new PagedResult<AdminUserDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<bool> SetUserActiveAsync(
            string userId,
            bool isActive,
            string currentAdminUserId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            // Prevent an admin from deactivating their own account.
            if (userId == currentAdminUserId && !isActive)
                return false;

            var user = await userManager.FindByIdAsync(userId);

            if (user is null)
                return false;

            // Protect SuperAdmin accounts from deactivation here.
            var roles = await userManager.GetRolesAsync(user);

            if (!isActive &&
                roles.Contains("SuperAdmin", StringComparer.OrdinalIgnoreCase))
            {
                return false;
            }

            user.IsActive = isActive;

            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return false;

            var actor = await userManager.FindByIdAsync(currentAdminUserId);

            await auditLogService.WriteAsync(new CreateAuditLogRequest
            {
                ActorUserId = currentAdminUserId,
                ActorEmail = actor?.Email,
                Action = isActive ? "UserActivated" : "UserDeactivated",
                EntityType = "User",
                EntityId = user.Id,
                Description = isActive
                    ? $"User '{user.Email}' was activated."
                    : $"User '{user.Email}' was deactivated.",
                Outcome = "Success"
            });

            return true;
        }
    }
}
