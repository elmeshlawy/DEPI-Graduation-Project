using System;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Represents an uploaded photo associated with a listing (BR-15).
    /// Each listing contains 1 to 6 images; one image serves as the designated cover photo.
    /// </summary>
    public class ListingImage
    {
        public Guid Id { get; set; }
        /// <summary>Relative web path to the stored photo file under uploads/listings/.</summary>
        public string ImagePath { get; set; } = string.Empty;
        /// <summary>Indicates if this image is the primary thumbnail shown in search cards.</summary>
        public bool IsCover { get; set; } = false;
        /// <summary>Display ordering sequence for the listing image gallery.</summary>
        public int SortOrder { get; set; }

        // Navigation Properties
        public Guid ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
