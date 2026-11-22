using System.Collections.Generic;
using SwapIt.DAL.Models;

namespace SwapIt.PL.ViewModels
{
    public class HomeIndexViewModel
    {
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
        public IEnumerable<Listing> LatestListings { get; set; } = new List<Listing>();
        public IEnumerable<Listing> FeaturedSwaps { get; set; } = new List<Listing>();
        public int TotalListingsCount { get; set; }
        public int TotalUsersCount { get; set; }
        public int TotalSwapsCount { get; set; }
    }
}
