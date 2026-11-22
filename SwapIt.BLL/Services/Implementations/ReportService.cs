using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Trust;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class ReportService : IReportService
    {
        private readonly IUnitOfWork _uow;
        private readonly TimeProvider _timeProvider;

        public ReportService(IUnitOfWork uow, TimeProvider timeProvider)
        {
            _uow = uow;
            _timeProvider = timeProvider;
        }

        public async Task<Result> CreateReportAsync(CreateReportDto dto, Guid reporterId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please select or provide a reason for the report.");
            }

            if (string.IsNullOrWhiteSpace(dto.Description) || dto.Description.Trim().Length < 10)
            {
                return Result.Fail(ErrorCode.ValidationError, "Please provide a detailed explanation of at least 10 characters.");
            }

            // Target existence check
            var targetExists = dto.TargetType switch
            {
                ReportTargetType.Listing => await _uow.Listings.Query().AnyAsync(l => l.Id == dto.TargetId && !l.IsDeleted, ct),
                ReportTargetType.User => await _uow.Repository<ApplicationUser>().Query().AnyAsync(u => u.Id == dto.TargetId, ct),
                ReportTargetType.Order => await _uow.Orders.Query().AnyAsync(o => o.Id == dto.TargetId, ct),
                _ => false
            };

            if (!targetExists)
            {
                return Result.Fail(ErrorCode.NotFound, "The reported target was not found.");
            }

            // Duplicate report check
            var duplicateExists = await _uow.Reports.Query()
                .AnyAsync(r => r.ReporterId == reporterId &&
                               r.TargetType == dto.TargetType &&
                               r.TargetId == dto.TargetId &&
                               r.Status == ReportStatus.Open, ct);

            if (duplicateExists)
            {
                return Result.Fail(ErrorCode.Conflict, "You have already submitted a pending report for this item.");
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var report = new Report
            {
                Id = Guid.NewGuid(),
                TargetType = dto.TargetType,
                TargetId = dto.TargetId,
                Reason = dto.Reason.Trim(),
                Description = dto.Description.Trim(),
                Status = ReportStatus.Open,
                ReporterId = reporterId,
                CreatedAt = nowUtc
            };

            await _uow.Reports.AddAsync(report, ct);
            await _uow.SaveChangesAsync(ct);

            return Result.Ok();
        }
    }
}
