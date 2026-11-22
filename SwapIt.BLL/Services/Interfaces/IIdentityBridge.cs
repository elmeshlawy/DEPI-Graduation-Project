using System;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IIdentityBridge
    {
        Task<bool> IsAdminAsync(Guid userId);
        Task InvalidateSessionsAsync(Guid userId);
    }
}
