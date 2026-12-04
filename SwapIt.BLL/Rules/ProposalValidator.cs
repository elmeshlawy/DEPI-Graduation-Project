using SwapIt.BLL.Common;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    public static class ProposalValidator
    {
        public static Result Validate(
            Listing targetListing,
            Listing offeredListing,
            Guid proposerId,
            decimal cashTopUpOffered,
            IReadOnlyCollection<Guid>? targetAcceptedCategoryIds = null)
        {
            return Validate(targetListing, offeredListing, proposerId, cashTopUpOffered, direction: null, targetAcceptedCategoryIds);
        }

        public static Result Validate(
            Listing targetListing,
            Listing offeredListing,
            Guid proposerId,
            decimal cashTopUpOffered,
            PriceDifferenceDirection? direction,
            IReadOnlyCollection<Guid>? targetAcceptedCategoryIds = null)
        {
            if (targetListing == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Target listing not found.");
            }

            if (offeredListing == null)
            {
                return Result.Fail(ErrorCode.NotFound, "Offered listing not found.");
            }

            if (targetListing.Id == offeredListing.Id)
            {
                return Result.Fail(ErrorCode.ValidationError, "Cannot propose a listing to swap with itself.");
            }

            // BR-05: Cannot swap own item
            if (targetListing.OwnerId == proposerId)
            {
                return Result.Fail(ErrorCode.ValidationError, "You cannot propose a swap on your own listing.");
            }

            if (offeredListing.OwnerId != proposerId)
            {
                return Result.Fail(ErrorCode.ValidationError, "You can only offer items that you own.");
            }

            if (targetListing.Status != ListingStatus.Active || targetListing.IsDeleted)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "The target item is not currently active for swaps.");
            }

            if (offeredListing.Status != ListingStatus.Active || offeredListing.IsDeleted)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Your offered item is not currently active.");
            }

            if (targetListing.Type != ListingType.Swap && targetListing.Type != ListingType.Both)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "The target listing does not accept swap deals.");
            }

            if (offeredListing.Type != ListingType.Swap && offeredListing.Type != ListingType.Both)
            {
                return Result.Fail(ErrorCode.InvalidOperation, "Your offered item is configured for sale only.");
            }

            if (cashTopUpOffered < 0)
            {
                return Result.Fail(ErrorCode.ValidationError, "Price difference cannot be negative.");
            }

            if (direction.HasValue && !Enum.IsDefined(typeof(PriceDifferenceDirection), direction.Value))
            {
                return Result.Fail(ErrorCode.ValidationError, "Please select a valid price difference option.");
            }

            if (direction is PriceDifferenceDirection.OwnerPays or PriceDifferenceDirection.OwnerReceives && cashTopUpOffered <= 0)
            {
                return Result.Fail(ErrorCode.ValidationError, "Please enter a positive price difference amount greater than EGP 0.");
            }

            // BR-06: Category matching
            if (!targetListing.AcceptAnyCategory)
            {
                var acceptedIds = targetAcceptedCategoryIds ??
                    targetListing.ListingAcceptedCategories?.Select(c => c.CategoryId).ToList() ??
                    new List<Guid>();

                if (!acceptedIds.Contains(offeredListing.CategoryId))
                {
                    return Result.Fail(ErrorCode.ValidationError, "The category of your offered item is not accepted for this swap listing.");
                }
            }

            return Result.Ok();
        }

        public static (bool IsEligible, string? Reason) CheckOfferedListingEligibility(
            Listing targetListing,
            Listing offeredListing,
            IReadOnlyCollection<Guid>? targetAcceptedCategoryIds = null)
        {
            if (offeredListing.Status != ListingStatus.Active || offeredListing.IsDeleted)
            {
                return (false, "Item is not currently active.");
            }

            if (offeredListing.Type != ListingType.Swap && offeredListing.Type != ListingType.Both)
            {
                return (false, "Item is listed for Sale only.");
            }

            if (!targetListing.AcceptAnyCategory)
            {
                var acceptedIds = targetAcceptedCategoryIds ??
                    targetListing.ListingAcceptedCategories?.Select(c => c.CategoryId).ToList() ??
                    new List<Guid>();

                if (!acceptedIds.Contains(offeredListing.CategoryId))
                {
                    return (false, "Category is not in owner's accepted swap preferences.");
                }
            }

            return (true, null);
        }
    }
}
