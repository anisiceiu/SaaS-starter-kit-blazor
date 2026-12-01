namespace BlazorPurity.Application.Admin.DTOs;

public sealed class UpdateUserRolesRequest
{
    public string UserId { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
}