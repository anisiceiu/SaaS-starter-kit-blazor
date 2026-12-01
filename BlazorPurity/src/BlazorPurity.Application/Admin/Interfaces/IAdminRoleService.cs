using BlazorPurity.Application.Admin.DTOs;

namespace BlazorPurity.Application.Admin.Interfaces;

public interface IAdminRoleService
{
    Task<IReadOnlyList<AdminRoleDto>> GetRolesAsync(
        CancellationToken cancellationToken = default);

    Task<AdminOperationResult> CreateRoleAsync(
        string name,
        string actorUserId,
        CancellationToken cancellationToken = default);

    Task<AdminOperationResult> RenameRoleAsync(
        string roleId,
        string newName,
        string actorUserId,
        CancellationToken cancellationToken = default);

    Task<AdminOperationResult> DeleteRoleAsync(
        string roleId,
        string actorUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetUserRolesAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<AdminOperationResult> UpdateUserRolesAsync(
        UpdateUserRolesRequest request,
        string actorUserId,
        CancellationToken cancellationToken = default);
}