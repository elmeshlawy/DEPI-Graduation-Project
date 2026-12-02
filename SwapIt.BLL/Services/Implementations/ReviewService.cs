using Microsoft.EntityFrameworkCore;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Trust;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private readonly IUnitOfWork _uow;
        private readonly INotificationService _notificationService;
        private readonly TimeProvider _timeProvider;

        public ReviewService(
            IUnitOfWork uow,
            INotificationService notificationService,
            TimeProvider timeProvider)
        {
            _uow = uow;
            _notificationService = notificationService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<ReviewContextDto>> GetReviewContextAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default)
        {
            var order = await _uow.Orders.Query()
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Listing)
                        .ThenInclude(l => l!.ListingImages)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

            if (order == null)
            {
                return Result.Fail<ReviewContextDto>(ErrorCode.NotFound, "Order not found.");
            }

            var isParty = order.OrderParties.Any(p => p.UserId == reviewerId);
            if (!isParty)
            {
                return Result.Fail<ReviewContextDto>(ErrorCode.NotFound, "Order not found.");
            }

            if (order.Status != OrderStatus.Completed)
            {
                return Result.Fail<ReviewContextDto>(ErrorCode.InvalidOperation, "You can only review completed orders.");
            }

            var alreadyReviewed = await _uow.Reviews.HasUserReviewedOrderAsync(orderId, reviewerId, ct);
            if (alreadyReviewed)
            {
                return Result.Fail<ReviewContextDto>(ErrorCode.Conflict, "You have already submitted a review for this order.");
            }

            var opposingParty = order.OrderParties.FirstOrDefault(p => p.UserId != reviewerId);
            if (opposingParty == null || opposingParty.User == null)
            {
                return Result.Fail<ReviewContextDto>(ErrorCode.InvalidOperation, "Opposing party could not be identified.");
            }

            var item = order.OrderItems.FirstOrDefault(i => i.ToUserId == reviewerId) ?? order.OrderItems.FirstOrDefault();
            var coverImage = item?.Listing?.ListingImages?.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault();

            var dto = new ReviewContextDto
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                ItemTitle = item?.TitleSnapshot ?? "Order Item",
                CoverImagePath = coverImage,
                ReviewedUserId = opposingParty.UserId,
                ReviewedUserName = opposingParty.User.FullName
            };

            return Result.Ok(dto);
        }

        public async Task<Result> CreateReviewAsync(CreateReviewDto dto, Guid reviewerId, CancellationToken ct = default)
        {
            if (dto.Rating < 1 || dto.Rating > 5)
            {
                return Result.Fail(ErrorCode.ValidationError, "Rating must be between 1 and 5 stars.");
            }

            var order = await _uow.Orders.Query()
                .Include(o => o.OrderParties)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(o => o.Id == dto.OrderId, ct);

            if (order == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            var isParty = order.OrderParties.Any(p => p.UserId == reviewerId);
            if (!isParty)
            {
                return Result.Fail(ErrorCode.NotFound, "Order not found.");
            }

            if (order.Status != OrderStatus.Completed)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Reviews can only be submitted for completed orders.");
            }

            var alreadyReviewed = await _uow.Reviews.HasUserReviewedOrderAsync(dto.OrderId, reviewerId, ct);
            if (alreadyReviewed)
            {
                return Result.Fail(ErrorCode.Conflict, "You have already reviewed this order.");
            }

            var opposingParty = order.OrderParties.FirstOrDefault(p => p.UserId != reviewerId);
            if (opposingParty == null || opposingParty.User == null)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Reviewed user could not be identified.");
            }

            var reviewedUser = opposingParty.User;
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var review = new Review
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ReviewerId = reviewerId,
                ReviewedUserId = reviewedUser.Id,
                Rating = dto.Rating,
                Comment = dto.Comment?.Trim(),
                CreatedAt = nowUtc
            };

            await _uow.Reviews.AddAsync(review, ct);

            // Notify reviewed user
            _notificationService.Create(
                reviewedUser.Id,
                NotificationType.ReviewReceived,
                "New Review Received",
                $"You received a {dto.Rating}-star review for order #{order.OrderNumber}.",
                NotificationLinks.ResolveUrl(NotificationType.ReviewReceived, "User", reviewedUser.Id),
                reviewedUser.Id,
                "User");

            await _uow.SaveChangesAsync(ct);
            return Result.Ok();
        }

        public async Task<Result<bool>> HasUserReviewedOrderAsync(Guid orderId, Guid reviewerId, CancellationToken ct = default)
        {
            var hasReviewed = await _uow.Reviews.HasUserReviewedOrderAsync(orderId, reviewerId, ct);
            return Result.Ok(hasReviewed);
        }
    }
}
