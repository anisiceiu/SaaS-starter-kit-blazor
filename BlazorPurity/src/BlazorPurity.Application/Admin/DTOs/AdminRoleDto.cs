namespace BlazorPurity.Application.Admin.DTOs;

public sealed class AdminRoleDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int UserCount { get; set; }
    public bool IsSystemRole { get; set; }
}