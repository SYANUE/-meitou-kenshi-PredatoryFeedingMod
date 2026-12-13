using Meitou.Data;
using Meitou.Data.Fcs;

namespace PredatoryFeeding;

/// <summary>
/// One RACE record as the game loads it: its record id, the name shown in the player's language, the record's own (untranslated) name.
/// </summary>
public sealed record RaceInfo(string Id, string Name, string BaseName)
{
    /// <summary>
    /// The three names as <see cref="TextKey"/> folds them, joined so one substring test covers all of them.
    /// </summary>
    public string SearchKey { get; init; } = "";
}

/// <summary>
/// Every RACE record of the merged game data (base game and every loaded mod), read once at startup. The names it holds are the ones the
/// settings page shows and the ones the feeding list matches, so a race a mod adds is listed like the game's own.
/// </summary>
public sealed class RaceCatalog
{
    /// <summary>
    /// The words that pick the lore default list: Fogmen and Cannibals, in the game's own names and in the English record names.
    /// </summary>
    public static readonly string[] DefaultKeywords =
    [
        "雾人", "迷雾", "食人", "僵尸蜂巢", "死蜂巢",
        "fog", "cannibal", "deadhive",
    ];

    /// <summary>
    /// The longest default list the settings text box can hold (the game refuses a longer saved text than <c>MaxTextLength</c>), leaving room for
    /// separators.
    /// </summary>
    public const int DefaultTextLimit = 3900;

    /// <summary>
    /// The catalog of the running session, set in <see cref="ModEntry.Initialize"/>.
    /// </summary>
    public static RaceCatalog? Current { get; set; }

    /// <summary>
    /// Every RACE record, in the game's record order.
    /// </summary>
    public IReadOnlyList<RaceInfo> All { get; }

    /// <summary>
    /// Builds the catalog over <paramref name="data"/>.
    /// </summary>
    public static RaceCatalog Build(GameDatabase data)
    {
        var all = new List<RaceInfo>();
        foreach (var record in data.OfType(FcsRecordType.Race))
        {
            all.Add(new RaceInfo(record.StringId, record.Name, record.BaseName)
            {
                SearchKey = $"{TextKey.Of(record.Name)}{TextKey.Of(record.BaseName)}{TextKey.Of(record.StringId)}",
            });
        }

        return new RaceCatalog(all);
    }

    RaceCatalog(List<RaceInfo> all) => All = all;

    /// <summary>
    /// The list a fresh install starts with: the two words that read as a Fogman (Deadhive included) and a Cannibal in the player's language.
    /// They match by substring, so they cover the vanilla races and any race a mod adds under the same name, and stay short enough to edit.
    /// </summary>
    public static string DefaultRaceText(string? language) =>
        IsChinese(language) ? "僵尸蜂巢族; 食人族" : "Deadhive; Cannibal";

    /// <summary>
    /// Whether <paramref name="language"/> is one of the Chinese catalogues (<c>zh_CN</c>, <c>zh_TW</c>).
    /// </summary>
    static bool IsChinese(string? language) =>
        language is not null && language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The races whose name or record name holds one of <see cref="DefaultKeywords"/>.
    /// </summary>
    public static bool MatchesDefaultKeywords(RaceInfo race)
    {
        foreach (var keyword in DefaultKeywords)
        {
            if (race.SearchKey.Contains(TextKey.Of(keyword), StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
