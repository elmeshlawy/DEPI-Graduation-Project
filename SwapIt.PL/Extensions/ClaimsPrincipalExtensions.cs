using System;
using System.Security.Claims;

namespace SwapIt.PL.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal principal)
        {
            if (principal == null)
            {
                return Guid.Empty;
            }

            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var guid) ? guid : Guid.Empty;
        }
    }
}
