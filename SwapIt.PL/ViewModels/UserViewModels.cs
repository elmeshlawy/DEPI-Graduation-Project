using System.Collections.Generic;
using SwapIt.DAL.Models;

namespace SwapIt.PL.ViewModels
{
    public class PublicUserProfileViewModel
    {
        public ApplicationUser User { get; set; } = new ApplicationUser();
        public decimal Rating { get; set; } = 5.0m;
        public int ReviewCount { get; set; }
        public IEnumerable<Listing> ActiveListings { get; set; } = new List<Listing>();
        public IEnumerable<Review> Reviews { get; set; } = new List<Review>();
        public string? Governorate { get; set; }
    }
}
