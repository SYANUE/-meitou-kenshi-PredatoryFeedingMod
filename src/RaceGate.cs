using Meitou.Data.Gameplay.Bodies;

namespace PredatoryFeeding;

/// <summary>
/// The races that may feed: with the whitelist switch on, only the races its text matches against every loaded RACE record (shown name,
/// record name, record id); with it off, every race that eats hunger at all.
/// </summary>
public static class RaceGate
{
    /// <summary>
    /// One applied state: whether everyone may feed, the race ids the list matched, and the folded entries kept for a race the catalog did not
    /// hold (a race made at run time).
    /// </summary>
    sealed class Gate
    {
        public required bool Everyone { get; init; }
        public required HashSet<string> Ids { get; init; }
        public required string[] Needles { get; init; }
    }

    /// <summary>
    /// The list in force; replaced whole whenever the settings change.
    /// </summary>
    static Gate s_gate = new() { Everyone = true, Ids = new HashSet<string>(StringComparer.Ordinal), Needles = [] };

    /// <summary>
    /// Whether the whitelist switch is on (only the listed races may feed).
    /// </summary>
    public static bool IsWhitelist => !s_gate.Everyone;

    /// <summary>
    /// Whether the whitelist is on and lists nobody, so no character can feed.
    /// </summary>
    public static bool IsEmpty => !s_gate.Everyone && s_gate.Needles.Length == 0;

    /// <summary>
    /// Whether the whitelist is on and matched at least one loaded race (false when everyone may feed).
    /// </summary>
    public static bool AnyAllowed => s_gate.Everyone || s_gate.Ids.Count > 0;

    /// <summary>
    /// Builds the state from <paramref name="text"/> and the whitelist switch against <see cref="RaceCatalog.Current"/>; reads safely while the
    /// simulation runs (the running state is swapped in whole).
    /// </summary>
    public static void Apply(string? text, bool whitelist)
    {
        var names = NameList.Parse(text);
        var needles = new List<string>(names.Count);
        foreach (var name in names)
        {
            var needle = TextKey.Of(name);
            if (needle.Length > 0) needles.Add(needle);
        }

        var folded = needles.ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (whitelist && RaceCatalog.Current is { } catalog)
        {
            foreach (var race in catalog.All)
            {
                if (Matches(race.SearchKey, folded))
                    ids.Add(race.Id);
            }
        }

        s_gate = new Gate { Everyone = !whitelist, Ids = ids, Needles = folded };
    }

    /// <summary>
    /// Whether <paramref name="raceId"/> (with <paramref name="raceName"/> as a fallback) may feed.
    /// </summary>
    public static bool AllowsRace(string? raceId, string? raceName)
    {
        var gate = s_gate;
        if (gate.Everyone) return true;
        if (gate.Needles.Length == 0) return false;

        if (!string.IsNullOrEmpty(raceId) && gate.Ids.Contains(raceId)) return true;

        var key = TextKey.Of(raceName);
        return key.Length > 0 && Matches(key, gate.Needles);
    }

    /// <summary>
    /// Whether <paramref name="race"/> may feed.
    /// </summary>
    public static bool Allows(RaceData? race) => race is not null && AllowsRace(race.StringId, race.Name);

    /// <summary>
    /// A one-line summary of the running list for the log: how many of the loaded races may feed.
    /// </summary>
    public static string Describe()
    {
        var catalog = RaceCatalog.Current;
        if (catalog is null)
            return "no race catalog";

        if (s_gate.Everyone)
            return $"whitelist off, all {catalog.All.Count} races may feed";

        int allowed = 0;
        foreach (var race in catalog.All)
        {
            if (AllowsRace(race.Id, race.Name))
                allowed++;
        }

        return $"whitelist on, {allowed} of {catalog.All.Count} races may feed";
    }

    static bool Matches(string searchKey, string[] needles)
    {
        foreach (var needle in needles)
        {
            if (searchKey.Contains(needle, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
