using System;
using System.Collections.Generic;
using System.Text;

namespace BlazorPurity.Application.Admin.DTOs
{
 
    public sealed class AdminUserDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool EmailConfirmed { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }
        public IList<string> Roles { get; set; } = [];
    }
}
