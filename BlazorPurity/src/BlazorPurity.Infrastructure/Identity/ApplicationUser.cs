using System;
using System.Collections.Generic;
using System.Text;

namespace BlazorPurity.Infrastructure.Identity
{

    using Microsoft.AspNetCore.Identity;

    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } =
            DateTime.UtcNow;

        public DateTime? LastLoginAtUtc { get; set; }
    }

}
