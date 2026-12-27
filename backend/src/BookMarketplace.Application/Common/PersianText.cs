using System.Text;

namespace BookMarketplace.Application.Common;

// Persian text typed on different keyboards uses different code points.
// The same function is applied when saving and when searching.
public static class PersianText
{
    public static string Normalize(string value)
    {
        var builder = new StringBuilder(value.Length);
        var pendingSpace = false;

        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(c switch
            {
                '\u064A' or '\u0649' => '\u06CC', // Arabic yeh -> Persian yeh
                '\u0643' => '\u06A9',             // Arabic kaf -> Persian kaf
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                _ => c
            });
        }

        return builder.ToString();
    }

    public static string? NormalizeIsbn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var cleaned = Normalize(value)
            .Replace("-", string.Empty)
            .Replace(" ", string.Empty)
            .ToUpperInvariant();

        return cleaned.Length == 0 ? null : cleaned;
    }

    // Makes user input literal inside a LIKE pattern (escape char: \).
    public static string EscapeLike(string value) => value
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_");
}