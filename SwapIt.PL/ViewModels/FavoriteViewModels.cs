using System.Collections.Generic;
using SwapIt.DAL.Models;

namespace SwapIt.PL.ViewModels
{
    public class FavoritesIndexViewModel
    {
        public IEnumerable<Listing> FavoriteListings { get; set; } = new List<Listing>();
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }
}
