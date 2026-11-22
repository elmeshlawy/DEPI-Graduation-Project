using SwapIt.BLL.Common;
using SwapIt.DAL.Models.Enums;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IOrderLifecycleService
    {
        Task<Result> TransitionStatusAsync(
            Guid orderId,
            OrderStatus targetStatus,
            Guid actorUserId,
            string actorRole,
            string? note = null,
            string? cancelReason = null,
            string? courierName = null,
            string? trackingNumber = null,
            CancellationToken ct = default);

        Task<Result> UpdatePaymentStatusAsync(
            Guid orderId,
            PaymentStatus newPaymentStatus,
            Guid adminUserId,
            string? note = null,
            CancellationToken ct = default);

        Task<Result> UpdateCourierInfoAsync(
            Guid orderId,
            string courierName,
            string trackingNumber,
            Guid adminUserId,
            CancellationToken ct = default);

        Task<Result> AddInternalNoteAsync(
            Guid orderId,
            string note,
            Guid adminUserId,
            CancellationToken ct = default);
    }
}
