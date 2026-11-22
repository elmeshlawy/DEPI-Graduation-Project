using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;

namespace SwapIt.BLL.Rules
{
    public static class ListingAvailabilityRules
    {
        public static bool CanBuy(Listing listing, Guid? buyerUserId)
        {
            if (listing == null || listing.IsDeleted) return false;
            if (listing.Status != ListingStatus.Active) return false;
            if (listing.Type != ListingType.Sale && listing.Type != ListingType.Both) return false;
            if (buyerUserId.HasValue && listing.OwnerId == buyerUserId.Value) return false;
            return true;
        }

        public static bool CanProposeSwap(Listing listing, Guid? proposerUserId)
        {
            if (listing == null || listing.IsDeleted) return false;
            if (listing.Status != ListingStatus.Active) return false;
            if (listing.Type != ListingType.Swap && listing.Type != ListingType.Both) return false;
            if (proposerUserId.HasValue && listing.OwnerId == proposerUserId.Value) return false;
            return true;
        }

        public static bool CanEdit(Listing listing, Guid userId)
        {
            if (listing == null || listing.IsDeleted) return false;
            if (listing.OwnerId != userId) return false;
            if (listing.Status == ListingStatus.Reserved ||
                listing.Status == ListingStatus.Sold ||
                listing.Status == ListingStatus.Swapped)
            {
                return false;
            }
            return true;
        }

        public static bool CanDelete(Listing listing, Guid userId, bool hasActiveOrder = false)
        {
            if (listing == null || listing.IsDeleted) return false;
            if (listing.OwnerId != userId) return false;
            if (hasActiveOrder || listing.Status == ListingStatus.Reserved) return false;
            return true;
        }
    }
}
