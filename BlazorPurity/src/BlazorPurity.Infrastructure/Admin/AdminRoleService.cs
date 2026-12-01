using BlazorPurity.Application.Admin.DTOs;
using BlazorPurity.Application.Admin.Interfaces;
using BlazorPurity.Application.Auditing.DTOs;
using BlazorPurity.Application.Auditing.Interfaces;
// Replace with your actual ApplicationUser namespace
using BlazorPurity.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BlazorPurity.Infrastructure.Admin;

public sealed class AdminRoleService(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer normalizer,
     IAuditLogService auditLogService)
    : IAdminRoleService
{
    private static readonly HashSet<string> SystemRoles =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "SuperAdmin",
            "Admin",
            "User"
        };

    private async Task<bool> IsSuperAdminAsync(string actorUserId)
    {
        var actor = await userManager.FindByIdAsync(actorUserId);

        return actor is not null &&
               await userManager.IsInRoleAsync(actor, "SuperAdmin");
    }

    private async Task<bool> IsAdminAsync(string actorUserId)
    {
        var actor = await userManager.FindByIdAsync(actorUserId);

        return actor is not null &&
               (await userManager.IsInRoleAsync(actor, "SuperAdmin") ||
                await userManager.IsInRoleAsync(actor, "Admin"));
    }

    public async Task<IReadOnlyList<AdminRoleDto>> GetRolesAsync(
        CancellationToken cancellationToken = default)
    {
        var roles = await roleManager.Roles
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var result = new List<AdminRoleDto>();

        foreach (var role in roles)
        {
            var userCount = await userManager.GetUsersInRoleAsync(
                role.Name!);

            result.Add(new AdminRoleDto
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                UserCount = userCount.Count,
                IsSystemRole = SystemRoles.Contains(role.Name ?? string.Empty)
            });
        }

        return result;
    }

    public async Task<AdminOperationResult> CreateRoleAsync(
        string name,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsSuperAdminAsync(actorUserId))
            return AdminOperationResult.Failure("Only SuperAdmin can create roles.");

        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name) || name.Length > 50)
            return AdminOperationResult.Failure("Invalid role name.");

        if (!System.Text.RegularExpressions.Regex.IsMatch(
                name, @"^[a-zA-Z][a-zA-Z0-9_-]*$"))
            return AdminOperationResult.Failure("Invalid role name format.");

        if (SystemRoles.Contains(name))
            return AdminOperationResult.Failure("This is a reserved role name.");

        if (await roleManager.RoleExistsAsync(name))
            return AdminOperationResult.Failure("Role already exists.");

        var result = await roleManager.CreateAsync(
            new IdentityRole(name));

        if (result.Succeeded)

        {
            var createdRole = await roleManager.FindByNameAsync(name);

            if (createdRole is not null)
            {
                await WriteRoleAuditAsync(
                    actorUserId,
                    "RoleCreated",
                    createdRole.Id,
                    $"Role '{name}' was created.");
            }

            return AdminOperationResult.Success("Role created successfully.");
        }

        else
        {
           return AdminOperationResult.Failure(
                        string.Join(", ", result.Errors.Select(x => x.Description)));
        }
    }

    public async Task<AdminOperationResult> RenameRoleAsync(
        string roleId,
        string newName,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsSuperAdminAsync(actorUserId))
            return AdminOperationResult.Failure("Only SuperAdmin can rename roles.");

        newName = newName.Trim();

        if (string.IsNullOrWhiteSpace(newName) || newName.Length > 50 ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                newName, @"^[a-zA-Z][a-zA-Z0-9_-]*$"))
        {
            return AdminOperationResult.Failure("Invalid role name.");
        }

        var role = await roleManager.FindByIdAsync(roleId);

        if (role is null)
            return AdminOperationResult.Failure("Role not found.");

        if (SystemRoles.Contains(role.Name ?? string.Empty))
            return AdminOperationResult.Failure("System roles cannot be renamed.");

        if (SystemRoles.Contains(newName))
            return AdminOperationResult.Failure("Reserved role name.");

        if (await roleManager.RoleExistsAsync(newName))
            return AdminOperationResult.Failure("Role already exists.");

        role.Name = newName;
        role.NormalizedName = normalizer.NormalizeName(newName);

        var result = await roleManager.UpdateAsync(role);

        if(result.Succeeded)
        {
            await WriteRoleAuditAsync(
               actorUserId,
               "RoleRenamed",
               role.Id,
               $"Role renamed to '{newName}'.");

            return AdminOperationResult.Success("Role renamed successfully.");
        }
        else
        {
            return AdminOperationResult.Failure(
                string.Join(", ", result.Errors.Select(x => x.Description)));
        }
    }

    public async Task<AdminOperationResult> DeleteRoleAsync(
        string roleId,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsSuperAdminAsync(actorUserId))
            return AdminOperationResult.Failure("Only SuperAdmin can delete roles.");

        var role = await roleManager.FindByIdAsync(roleId);

        if (role is null)
            return AdminOperationResult.Failure("Role not found.");

        if (SystemRoles.Contains(role.Name ?? string.Empty))
            return AdminOperationResult.Failure("System roles cannot be deleted.");

        var users = await userManager.GetUsersInRoleAsync(role.Name!);

        if (users.Count > 0)
            return AdminOperationResult.Failure(
                "Remove all users from this role before deleting it.");

        var result = await roleManager.DeleteAsync(role);

        if (result.Succeeded)
        {
            await WriteRoleAuditAsync(
                actorUserId,
                "RoleDeleted",
                role.Id,
                $"Role '{role.Name}' was deleted.");
            return AdminOperationResult.Success("Role deleted successfully.");
        }
        else
        {
            return AdminOperationResult.Failure(
                string.Join(", ", result.Errors.Select(x => x.Description)));
        }
    }

    public async Task<IReadOnlyList<string>> GetUserRolesAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);

        if (user is null)
            return [];

        return (IReadOnlyList<string>)await userManager.GetRolesAsync(user);
    }

    public async Task<AdminOperationResult> UpdateUserRolesAsync(
        UpdateUserRolesRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAdminAsync(actorUserId))
            return AdminOperationResult.Failure("Access denied.");

        var actor = await userManager.FindByIdAsync(actorUserId);
        var target = await userManager.FindByIdAsync(request.UserId);

        if (actor is null || target is null)
            return AdminOperationResult.Failure("User not found.");

        var actorIsSuperAdmin =
            await userManager.IsInRoleAsync(actor, "SuperAdmin");

        var currentRoles = await userManager.GetRolesAsync(target);

        var requestedRoles = request.Roles
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!actorIsSuperAdmin)
        {
            // Admin can manage only the ordinary User role.
            if (requestedRoles.Any(x =>
                    !x.Equals("User", StringComparison.OrdinalIgnoreCase)))
            {
                return AdminOperationResult.Failure(
                    "Admin can assign only the User role.");
            }

            if (currentRoles.Any(x =>
                    !x.Equals("User", StringComparison.OrdinalIgnoreCase)))
            {
                return AdminOperationResult.Failure(
                    "Admin cannot modify privileged users.");
            }
        }

        // Never allow removal of the last SuperAdmin.
        var targetIsSuperAdmin = currentRoles.Contains(
            "SuperAdmin", StringComparer.OrdinalIgnoreCase);

        var removesSuperAdmin = targetIsSuperAdmin &&
            !requestedRoles.Contains(
                "SuperAdmin", StringComparer.OrdinalIgnoreCase);

        if (removesSuperAdmin)
        {
            var superAdminUsers =
                await userManager.GetUsersInRoleAsync("SuperAdmin");

            if (superAdminUsers.Count <= 1)
            {
                return AdminOperationResult.Failure(
                    "Cannot remove the last SuperAdmin.");
            }
        }

        foreach (var roleName in requestedRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                return AdminOperationResult.Failure(
                    $"Role '{roleName}' does not exist.");
        }

        var rolesToRemove = currentRoles
            .Where(x => !requestedRoles.Contains(
                x, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        var rolesToAdd = requestedRoles
            .Where(x => !currentRoles.Contains(
                x, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        if (rolesToRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(
                target, rolesToRemove);

            if (!removeResult.Succeeded)
                return AdminOperationResult.Failure(
                    string.Join(", ",
                        removeResult.Errors.Select(x => x.Description)));
        }

        if (rolesToAdd.Length > 0)
        {
            var addResult = await userManager.AddToRolesAsync(
                target, rolesToAdd);

            if (!addResult.Succeeded)
                return AdminOperationResult.Failure(
                    string.Join(", ",
                        addResult.Errors.Select(x => x.Description)));
        }


        await auditLogService.WriteAsync(new CreateAuditLogRequest
        {
            ActorUserId = actorUserId,
            ActorEmail = actor.Email,
            Action = "UserRolesUpdated",
            EntityType = "User",
            EntityId = target.Id,
            Description = "User roles were updated.",
            Outcome = "Success"
        });

        return AdminOperationResult.Success("User roles updated successfully.");
    }

    private async Task WriteRoleAuditAsync(
    string actorUserId,
    string action,
    string roleId,
    string description)
    {
        var actor = await userManager.FindByIdAsync(actorUserId);

        await auditLogService.WriteAsync(new CreateAuditLogRequest
        {
            ActorUserId = actorUserId,
            ActorEmail = actor?.Email,
            Action = action,
            EntityType = "Role",
            EntityId = roleId,
            Description = description,
            Outcome = "Success"
        });
    }
}