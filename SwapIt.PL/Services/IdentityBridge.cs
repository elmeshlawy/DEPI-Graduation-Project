using Microsoft.AspNetCore.Identity;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using System;
using System.Threading.Tasks;

namespace SwapIt.PL.Services
{
    public class IdentityBridge : IIdentityBridge
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public IdentityBridge(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<bool> IsAdminAsync(Guid userId)
        {
            if (userId == Guid.Empty)
            {
                return false;
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return false;
            }

            return await _userManager.IsInRoleAsync(user, "Admin");
        }

        public async Task InvalidateSessionsAsync(Guid userId)
        {
            if (userId == Guid.Empty)
            {
                return;
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user != null)
            {
                await _userManager.UpdateSecurityStampAsync(user);
            }
        }
    }
}
