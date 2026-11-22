using System;
using System.Security.Cryptography;
using System.Text;

namespace SwapIt.BLL.Rules
{
    public static class OrderNumberGenerator
    {
        private const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Generate(TimeProvider timeProvider)
        {
            var datePart = timeProvider.GetUtcNow().ToString("yyyyMMdd");
            var randomPart = GetRandomString(5);
            return $"ORD-{datePart}-{randomPart}";
        }

        public static string Generate(DateTime utcNow)
        {
            var datePart = utcNow.ToString("yyyyMMdd");
            var randomPart = GetRandomString(5);
            return $"ORD-{datePart}-{randomPart}";
        }

        private static string GetRandomString(int length)
        {
            var bytes = new byte[length];
            RandomNumberGenerator.Fill(bytes);
            var sb = new StringBuilder(length);

            for (int i = 0; i < length; i++)
            {
                sb.Append(Chars[bytes[i] % Chars.Length]);
            }

            return sb.ToString();
        }
    }
}
