using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SwapIt.BLL.Rules
{
    public static class CsvWriter
    {
        private static readonly char[] InjectionTriggers = { '=', '+', '-', '@', '\t', '\r' };

        public static string EscapeCell(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var cell = value;

            // Neutralize CSV injection (CWE-1236)
            if (cell.Length > 0 && Array.IndexOf(InjectionTriggers, cell[0]) >= 0)
            {
                cell = "'" + cell;
            }

            // If contains comma, quote, or newline, escape with quotes and double-quotes
            var mustQuote = cell.Contains(',') || cell.Contains('"') || cell.Contains('\r') || cell.Contains('\n');

            if (mustQuote)
            {
                cell = cell.Replace("\"", "\"\"");
                return $"\"{cell}\"";
            }

            return cell;
        }

        public static byte[] WriteCsv(IEnumerable<string> headers, IEnumerable<IEnumerable<string?>> rows)
        {
            using var ms = new MemoryStream();
            using var writer = new StreamWriter(ms, new UTF8Encoding(true)); // Include UTF-8 BOM for Excel compatibility

            // Write header row
            var headerCells = new List<string>();
            foreach (var header in headers)
            {
                headerCells.Add(EscapeCell(header));
            }
            writer.WriteLine(string.Join(",", headerCells));

            // Write data rows
            foreach (var row in rows)
            {
                var rowCells = new List<string>();
                foreach (var cell in row)
                {
                    rowCells.Add(EscapeCell(cell));
                }
                writer.WriteLine(string.Join(",", rowCells));
            }

            writer.Flush();
            return ms.ToArray();
        }
    }
}
