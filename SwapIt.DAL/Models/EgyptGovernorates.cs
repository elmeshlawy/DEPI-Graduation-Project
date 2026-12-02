using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.DAL.Models
{
    /// <summary>
    /// Provides the authoritative list of Egypt's 27 official governorates and validation helper.
    /// Used by address forms, listing filters, and privacy profiles (BR-17).
    /// </summary>
    public static class EgyptGovernorates
    {
        /// <summary>Immutable list of all 27 standard Egyptian governorates.</summary>
        public static readonly IReadOnlyList<string> All = new List<string>
        {
            "Alexandria",
            "Aswan",
            "Asyut",
            "Beheira",
            "Beni Suef",
            "Cairo",
            "Dakahlia",
            "Damietta",
            "Faiyum",
            "Gharbia",
            "Giza",
            "Ismailia",
            "Kafr El Sheikh",
            "Luxor",
            "Matrouh",
            "Minya",
            "Monufia",
            "New Valley",
            "North Sinai",
            "Port Said",
            "Qalyubia",
            "Qena",
            "Red Sea",
            "Sharqia",
            "Sohag",
            "South Sinai",
            "Suez"
        };

        /// <summary>
        /// Validates whether an input governorate string matches one of Egypt's recognized governorates.
        /// </summary>
        public static bool IsValid(string? governorate) =>
            !string.IsNullOrWhiteSpace(governorate) &&
            All.Any(g => string.Equals(g, governorate.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
