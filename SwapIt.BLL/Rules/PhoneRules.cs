using System.Text.RegularExpressions;

namespace SwapIt.BLL.Rules
{
    public static class PhoneRules
    {
        private static readonly Regex EgyptianPhoneRegex = new(
            @"^(\+201|00201|01)[0125][0-9]{8}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static bool IsValidEgyptianPhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            return EgyptianPhoneRegex.IsMatch(phone.Trim());
        }

        public static string NormalizeEgyptianPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return string.Empty;

            var trimmed = phone.Trim().Replace(" ", "").Replace("-", "");
            if (trimmed.StartsWith("+20"))
                return "0" + trimmed[3..];
            if (trimmed.StartsWith("0020"))
                return "0" + trimmed[4..];

            return trimmed;
        }
    }
}
