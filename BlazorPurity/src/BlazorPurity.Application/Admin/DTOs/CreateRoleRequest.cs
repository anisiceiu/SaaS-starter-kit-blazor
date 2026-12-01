using System.ComponentModel.DataAnnotations;

namespace BlazorPurity.Application.Admin.DTOs;

public sealed class CreateRoleRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    [RegularExpression(
        @"^[a-zA-Z][a-zA-Z0-9_-]*$",
        ErrorMessage = "Use letters, numbers, hyphens or underscores. Start with a letter.")]
    public string Name { get; set; } = string.Empty;
}