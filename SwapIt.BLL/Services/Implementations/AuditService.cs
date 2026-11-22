using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class AuditService : IAuditService
    {
        private readonly IUnitOfWork _uow;
        private readonly TimeProvider _timeProvider;

        public AuditService(IUnitOfWork uow, TimeProvider timeProvider)
        {
            _uow = uow;
            _timeProvider = timeProvider;
        }

        public async Task LogActionAsync(CreateAuditLogDto dto, CancellationToken ct = default)
        {
            var log = new AuditLog
            {
                Id = Guid.NewGuid(),
                Action = dto.Action,
                EntityType = dto.EntityType,
                EntityId = dto.EntityId,
                OldValue = dto.OldValue,
                NewValue = dto.NewValue,
                Reason = dto.Reason,
                AdminUserId = dto.AdminUserId,
                CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
            };

            await _uow.AuditLogs.AddAsync(log, ct);
            // Stages log in UnitOfWork without SaveChanges so it participates in caller's unit of work / transaction.
        }
    }
}
