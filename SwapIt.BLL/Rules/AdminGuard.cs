using SwapIt.BLL.Common;
using SwapIt.BLL.Services.Interfaces;
using System;
using System.Threading.Tasks;

namespace SwapIt.BLL.Rules
{
    public static class AdminGuard
    {
        public static async Task<Result> EnsureAdminAsync(IIdentityBridge identityBridge, Guid adminId)
        {
            if (adminId == Guid.Empty)
            {
                return Result.Fail(ErrorCode.Unauthorized, "Authentication is required.");
            }

            var isAdmin = await identityBridge.IsAdminAsync(adminId);
            if (!isAdmin)
            {
                return Result.Fail(ErrorCode.Forbidden, "Access denied. Administrator privileges required.");
            }

            return Result.Ok();
        }

        public static async Task<Result<T>> EnsureAdminAsync<T>(IIdentityBridge identityBridge, Guid adminId)
        {
            if (adminId == Guid.Empty)
            {
                return Result.Fail<T>(ErrorCode.Unauthorized, "Authentication is required.");
            }

            var isAdmin = await identityBridge.IsAdminAsync(adminId);
            if (!isAdmin)
            {
                return Result.Fail<T>(ErrorCode.Forbidden, "Access denied. Administrator privileges required.");
            }

            return Result.Ok(default(T)!);
        }
    }
}
