using System.Text;

namespace PredatoryFeeding;

/// <summary>
/// The form names and list entries are compared in: full-width letters, digits and punctuation folded to ASCII, ideographic spaces to
/// spaces, runs of spaces collapsed, ends trimmed. So <c>Ｃａｎｎｉｂａｌ</c> finds <c>Cannibal</c>.
/// </summary>
public static class TextKey
{
    /// <summary>
    /// <paramref name="text"/> in the comparison form, lower-cased so one <c>Contains</c> covers both cases.
    /// </summary>
    public static string Of(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        var builder = new StringBuilder(text.Length);
        bool space = false;
        foreach (var raw in text)
        {
            var ch = raw switch
            {
                '\u3000' => ' ',
                >= '\uFF01' and <= '\uFF5E' => (char)(raw - 0xFEE0),
                _ => raw,
            };

            if (ch is ' ' or '\t' or '\r' or '\n')
            {
                space = builder.Length > 0;
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(char.ToLowerInvariant(ch));
        }

        return builder.ToString();
    }
}

/// <summary>
/// Reads a player-typed list: one entry per name, separated by <c>;</c> <c>,</c> <c>|</c> or their full-width forms.
/// </summary>
public static class NameList
{
    /// <summary>
    /// The separators a list entry may be split on.
    /// </summary>
    public static readonly char[] Separators = [';', ',', '|', '；', '，', '｜', '\n', '\r'];

    /// <summary>
    /// <paramref name="text"/> split into trimmed, non-empty, distinct entries in the order typed.
    /// </summary>
    public static List<string> Parse(string? text)
    {
        var names = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return names;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var name = part.Trim();
            if (name.Length == 0 || !seen.Add(name)) continue;

            names.Add(name);
        }

        return names;
    }
}
