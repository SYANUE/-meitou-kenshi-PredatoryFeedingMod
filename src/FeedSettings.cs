using Meitou.Modding;

namespace PredatoryFeeding;

/// <summary>
/// The mod's rows on the Settings screen's Mods page. Every value is read by the simulation as it runs, so a change applies to the next
/// tick, ongoing feeding sessions included.
/// </summary>
public sealed class FeedSettings
{
    const string GroupName = "Predatory feeding";

    bool _enabled = true;
    bool _feedCorpses = true;
    bool _feedIncapacitated = true;
    bool _useWhitelist;
    float _speed = 1f;
    float _efficiency = 1f;
    bool _bloodspatter = true;
    float _bloodBuildup = 1f;
    float _bloodDecay = 1f;
    bool _logFeeding;
    string _races = "";

    /// <summary>
    /// On: a listed race's player characters get the <c>Feed</c> row. Off: no row, and every feeding stops at its next tick.
    /// </summary>
    [Setting("Enable predatory feeding",
        Hint = "Off: no Feed row anywhere and every feeding stops. On: characters may feed. Applies at once, midgame.",
        SubGroup = GroupName, Header = true)]
    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    /// <summary>
    /// On: a character may hold right-click an eligible non-robot corpse to eat it.
    /// </summary>
    [Setting("Feed on corpses",
        Hint = "On: hold right-click a non-robot corpse to eat it, degrading its parts to restore hunger. Applies live.",
        SubGroup = GroupName)]
    public bool FeedCorpses
    {
        get => _feedCorpses;
        set => _feedCorpses = value;
    }

    /// <summary>
    /// On: a character may hold right-click an unconscious, restrained or caged non-robot victim to eat them.
    /// </summary>
    [Setting("Feed on the downed",
        Hint = "On: hold right-click an unconscious, restrained or caged non-robot victim to eat them for real limb damage. Applies live.",
        SubGroup = GroupName)]
    public bool FeedIncapacitated
    {
        get => _feedIncapacitated;
        set => _feedIncapacitated = value;
    }

    /// <summary>
    /// On: only the races in the list below may feed. Off (default): every character that eats at all may feed.
    /// </summary>
    [Setting("Only the listed races may feed",
        Hint = "Off (default): every character that starves may feed, whatever its race. On: only the races in the list below may feed. Applies live.",
        SubGroup = GroupName)]
    public bool UseWhitelist
    {
        get => _useWhitelist;
        set
        {
            _useWhitelist = value;
            RaceGate.Apply(_races, _useWhitelist);
            Log.Info($"races: {RaceGate.Describe()}");
        }
    }

    /// <summary>
    /// The races allowed to feed when <see cref="UseWhitelist"/> is on: a name, part of a name or a record id, matched against the shown name,
    /// the record's own name and its id.
    /// </summary>
    [Setting("Races that may feed (; separated)",
        Hint = "Used only with the switch above: name, part of a name or record id, separated by ; , | or ， ； ｜. Empty: nobody can feed. "
               + "Fogmen and Cannibals are filled in on a fresh install; Fill restores them.",
        MaxLength = 4096, SubGroup = GroupName, VisibleWhen = nameof(UseWhitelist))]
    public string Races
    {
        get => _races;
        set
        {
            var text = value ?? "";
            _races = text;
            RaceGate.Apply(text, _useWhitelist);
            Log.Info($"races: {RaceGate.Describe()}");
        }
    }

    /// <summary>
    /// Puts the lore default (Fogmen and Cannibals, as this language names them) back into the list.
    /// </summary>
    [Setting("Fill the Fogman and Cannibal races", Button = "Fill",
        Hint = "Replaces the list with the two words the game names Fogmen (Deadhive included) and Cannibals with.",
        SubGroup = GroupName, VisibleWhen = nameof(UseWhitelist))]
    public Action FillDefaultRaces => () =>
    {
        Races = RaceCatalog.DefaultRaceText(_language);
        Log.Info($"races: filled the default list ({NameList.Parse(_races).Count} entries)");
    };

    /// <summary>
    /// How fast flesh and limbs are eaten; 0.15 is about the vanilla pole speed.
    /// </summary>
    [Setting("Feeding speed (x)",
        Hint = "0.05-3.0x, default 1.0x; about 0.15x matches the vanilla eating pole. How fast flesh and limbs are consumed, not how filling.",
        Min = 0.05, Max = 3.0, Step = 0.05, SubGroup = GroupName)]
    public float Speed
    {
        get => _speed;
        set => _speed = value;
    }

    /// <summary>
    /// How much hunger each point of eaten flesh restores.
    /// </summary>
    [Setting("Hunger per flesh (x)",
        Hint = "0.25-3.0x, default 1.0x. Hunger restored per point of flesh eaten, independent of how fast it is eaten.",
        Min = 0.25, Max = 3.0, Step = 0.25, SubGroup = GroupName)]
    public float Efficiency
    {
        get => _efficiency;
        set => _efficiency = value;
    }

    /// <summary>
    /// On: the feeder picks up the victim's blood on head, chest and arms while eating.
    /// </summary>
    [Setting("Feeder picks up blood",
        Hint = "On: the feeder collects the victim's blood on head, chest and arms while eating; it dries, fades, and washes off in rain or water.",
        SubGroup = GroupName)]
    public bool Bloodspatter
    {
        get => _bloodspatter;
        set => _bloodspatter = value;
    }

    /// <summary>
    /// How fast the victim's blood builds up on the feeder.
    /// </summary>
    [Setting("Blood buildup (x)",
        Hint = "0.25-5.0x, default 1.0x. Higher coats the feeder faster per bite.",
        Min = 0.25, Max = 5.0, Step = 0.25, SubGroup = GroupName, VisibleWhen = nameof(Bloodspatter))]
    public float BloodBuildup
    {
        get => _bloodBuildup;
        set => _bloodBuildup = value;
    }

    /// <summary>
    /// How fast the blood dries, fades, and washes off.
    /// </summary>
    [Setting("Blood dries away (x)",
        Hint = "0.25-5.0x, default 1.0x. Lower keeps the blood longer; higher clears it faster.",
        Min = 0.25, Max = 5.0, Step = 0.25, SubGroup = GroupName, VisibleWhen = nameof(Bloodspatter))]
    public float BloodDecay
    {
        get => _bloodDecay;
        set => _bloodDecay = value;
    }

    /// <summary>
    /// Writes every loaded race with its record id and whether the list allows it, so a name that matches nothing can be traced.
    /// </summary>
    [Setting("Write the race list to the log", Button = "Write",
        Hint = "Lists every race the game loaded, its record id, and whether it may feed.",
        SubGroup = GroupName)]
    public Action WriteRaceReport => () =>
    {
        var catalog = RaceCatalog.Current;
        if (catalog is null)
        {
            Log.Info("races: no catalog");
            return;
        }

        int allowed = 0;
        foreach (var race in catalog.All)
        {
            bool canFeed = RaceGate.AllowsRace(race.Id, race.Name);
            if (canFeed) allowed++;
            Log.Info($"race {(canFeed ? "allowed" : "excluded")}: {race.Name} [{race.Id}] ({race.BaseName})");
        }

        Log.Info($"races: {allowed} of {catalog.All.Count} may feed; whitelist {(_useWhitelist ? "on" : "off")}; "
                 + $"list has {NameList.Parse(_races).Count} entries");
    };

    /// <summary>
    /// Writes one line per feeding start and end, with ids and amounts.
    /// </summary>
    [Setting("Log feeding", Hint = "One log line per feeding start and end, with ids, flesh eaten and the reason it ended.",
        SubGroup = GroupName)]
    public bool LogFeeding
    {
        get => _logFeeding;
        set => _logFeeding = value;
    }

    /// <summary>
    /// The language the game runs in, so the lore default list is written in the names the player sees (set before registration).
    /// </summary>
    string _language = "";

    /// <summary>
    /// The list as the player typed it, for the settings page and the log.
    /// </summary>
    public string RaceText => _races;

    /// <summary>
    /// Sets the language the default list is written in; call before the game registers the object.
    /// </summary>
    public void SeedLanguage(string? language) => _language = language ?? "";

    /// <summary>
    /// Sets the starting list without going through the settings page, before the game registers the object so this value becomes the default a
    /// fresh install and a Reset get.
    /// </summary>
    public void SeedRaces(string text)
    {
        _races = text ?? "";
        RaceGate.Apply(_races, _useWhitelist);
    }
}
