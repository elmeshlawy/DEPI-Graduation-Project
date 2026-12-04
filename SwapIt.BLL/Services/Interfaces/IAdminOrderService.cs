using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.DAL.Models.Enums;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IAdminOrderService
    {
        Task<Result<PagedResult<AdminOrderListItemDto>>> GetOrdersAsync(Guid adminId, AdminOrderFilterDto filter, CancellationToken ct = default);
        Task<Result<AdminOrderDetailsDto>> GetOrderDetailsAsync(Guid adminId, Guid orderId, CancellationToken ct = default);
        Task<Result> UpdateStatusAsync(Guid adminId, Guid orderId, OrderStatus targetStatus, string? note = null, string? courierName = null, string? trackingNumber = null, CancellationToken ct = default);
        Task<Result> CancelOrderAsync(Guid adminId, Guid orderId, string? reason, CancellationToken ct = default);
        Task<Result> UpdatePaymentStatusAsync(Guid adminId, Guid orderId, PaymentStatus newStatus, string? note = null, CancellationToken ct = default);
        Task<Result> UpdateCourierInfoAsync(Guid adminId, Guid orderId, string courierName, string trackingNumber, CancellationToken ct = default);
        Task<Result> DispatchOrderAsync(Guid adminId, Guid orderId, string courierName, string trackingNumber, string? note = null, CancellationToken ct = default);
        Task<Result> AddInternalNoteAsync(Guid adminId, Guid orderId, string text, CancellationToken ct = default);
        Task<Result<ExportCsvResultDto>> ExportOrdersCsvAsync(Guid adminId, AdminOrderFilterDto filter, CancellationToken ct = default);
    }
}
