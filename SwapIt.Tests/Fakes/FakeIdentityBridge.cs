using SwapIt.BLL.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SwapIt.Tests.Fakes
{
    public class FakeIdentityBridge : IIdentityBridge
    {
        private readonly HashSet<Guid> _adminUserIds = new();
        public List<Guid> InvalidatedUserIds { get; } = new();

        public void SetAdmin(Guid userId, bool isAdmin = true)
        {
            if (isAdmin)
                _adminUserIds.Add(userId);
            else
                _adminUserIds.Remove(userId);
        }

        public Task<bool> IsAdminAsync(Guid userId)
        {
            return Task.FromResult(_adminUserIds.Contains(userId));
        }

        public Task InvalidateSessionsAsync(Guid userId)
        {
            InvalidatedUserIds.Add(userId);
            return Task.CompletedTask;
        }
    }
}
