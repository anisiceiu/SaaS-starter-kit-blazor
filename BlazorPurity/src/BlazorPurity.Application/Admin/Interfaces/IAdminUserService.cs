using System;
using System.Collections.Generic;
using System.Text;
using BlazorPurity.Application.Admin.DTOs;
using global::BlazorPurity.Application.Admin.DTOs;

namespace BlazorPurity.Application.Admin.Interfaces
{
   

    
    public interface IAdminUserService
    {

        Task<PagedResult<AdminUserDto>> GetUsersAsync(
            UserListRequest request,
            CancellationToken cancellationToken = default);

        Task<bool> SetUserActiveAsync(
            string userId,
            bool isActive,
            string currentAdminUserId,
            CancellationToken cancellationToken = default);
    }
}
