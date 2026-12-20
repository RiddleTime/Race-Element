using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace RaceElement.HUD.Common.Overlays.Pitwall;

/// <summary>
/// Formats a data section as indented JSON with the display cleanups the local data overlays use:
/// brace/indent noise removed and a header prepended. Applies the same operations as the original
/// per-overlay Replace/Remove chains, without the intermediate string allocations.
/// </summary>
internal static partial class DataSectionFormatter
{
    [GeneratedRegex(@",\s*$", RegexOptions.Multiline)]
    private static partial Regex TrailingComma();

    /// <param name="obj">Section to serialize.</param>
    /// <param name="header">Label prepended as "header:".</param>
    /// <param name="fullRules">Whether to apply the extra cleanups the ship and plane overlays use.</param>
    /// <returns>The formatted text, or empty when the section serializes to nothing usable.</returns>
    internal static string Format(object obj, string header, bool fullRules)
    {
        string json = JsonConvert.SerializeObject(obj, Formatting.Indented);
        // Indented JSON is at least "{\r\n}" (4 chars); anything shorter has no displayable body.
        if (json.Length < 4) return string.Empty;

        // Drop the leading "{\r" and trailing "}" and prepend the header in one pass.
        var buffer = new StringBuilder(header.Length + json.Length - 2);
        buffer.Append(header).Append(':').Append('\n').Append(json, 3, json.Length - 4);
        string text = buffer.ToString();

        text = RemoveAll(text, "  },\r\n");
        text = RemoveAll(text, " {");

        if (fullRules)
        {
            text = Replace(text, ":\n \r\n", ":\n");
            text = TrailingComma().Replace(text, string.Empty);
        }

        return text;
    }

    private static string RemoveAll(string text, string value)
    {
        if (!text.Contains(value, StringComparison.Ordinal)) return text;

        var builder = new StringBuilder(text.Length);
        int index = 0;
        while (true)
        {
            int match = text.IndexOf(value, index, StringComparison.Ordinal);
            if (match < 0)
            {
                builder.Append(text, index, text.Length - index);
                break;
            }

            builder.Append(text, index, match - index);
            index = match + value.Length;
        }

        return builder.ToString();
    }

    private static string Replace(string text, string oldValue, string newValue)
    {
        if (!text.Contains(oldValue, StringComparison.Ordinal)) return text;

        var builder = new StringBuilder(text.Length);
        int index = 0;
        while (true)
        {
            int match = text.IndexOf(oldValue, index, StringComparison.Ordinal);
            if (match < 0)
            {
                builder.Append(text, index, text.Length - index);
                break;
            }

            builder.Append(text, index, match - index).Append(newValue);
            index = match + oldValue.Length;
        }

        return builder.ToString();
    }
}