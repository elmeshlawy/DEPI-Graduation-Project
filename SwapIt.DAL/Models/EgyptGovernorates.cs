using System;
using System.Collections.Generic;
using System.Linq;

namespace SwapIt.DAL.Models
{
    public static class EgyptGovernorates
    {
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

        public static bool IsValid(string? governorate) =>
            !string.IsNullOrWhiteSpace(governorate) &&
            All.Any(g => string.Equals(g, governorate.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
