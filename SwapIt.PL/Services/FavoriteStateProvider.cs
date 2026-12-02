using Microsoft.AspNetCore.Http;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SwapIt.PL.Services
{
    /// <summary>Tells views whether a listing is saved in the current user's favorites (one query per request).</summary>
    public interface IFavoriteStateProvider
    {
        Task<bool> IsFavoriteAsync(Guid listingId);
    }

    public class FavoriteStateProvider : IFavoriteStateProvider
    {
        private readonly IFavoriteService _favoriteService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private HashSet<Guid>? _favoriteIds;

        public FavoriteStateProvider(IFavoriteService favoriteService, IHttpContextAccessor httpContextAccessor)
        {
            _favoriteService = favoriteService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> IsFavoriteAsync(Guid listingId)
        {
            if (_favoriteIds == null)
            {
                _favoriteIds = new HashSet<Guid>();

                var user = _httpContextAccessor.HttpContext?.User;
                if (user?.Identity?.IsAuthenticated == true)
                {
                    var res = await _favoriteService.GetFavoriteIdsAsync(user.GetUserId());
                    if (res.IsSuccess && res.Data != null)
                    {
                        _favoriteIds = new HashSet<Guid>(res.Data);
                    }
                }
            }

            return _favoriteIds.Contains(listingId);
        }
    }
}
