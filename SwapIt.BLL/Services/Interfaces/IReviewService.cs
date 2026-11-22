using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Trust;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IReviewService
    {
        Task<Result<ReviewContextDto>> GetReviewContextAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
        Task<Result> CreateReviewAsync(CreateReviewDto dto, Guid reviewerId, CancellationToken ct = default);
        Task<Result<bool>> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default);
    }
}
