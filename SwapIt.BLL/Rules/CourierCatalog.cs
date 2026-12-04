using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.BLL.Rules
{
    /// <summary>
    /// Central catalog of supported platform courier partners.
    /// </summary>
    public static class CourierCatalog
    {
        public static readonly IReadOnlyList<string> ApprovedCouriers = new[]
        {
            "Bosta",
            "Aramex",
            "Mylerz"
        };

        public static bool IsValid(string? courierName)
            => TryNormalize(courierName, out _);

        public static bool TryNormalize(string? courierName, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(courierName))
            {
                return false;
            }

            var trimmed = courierName.Trim();
            var match = ApprovedCouriers.FirstOrDefault(c =>
                string.Equals(c, trimmed, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                return false;
            }

            normalized = match;
            return true;
        }
    }
}
