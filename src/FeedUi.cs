using Meitou.Game.Ui;
using Meitou.Simulation;

namespace PredatoryFeeding;

/// <summary>
/// Host-thread snapshot index updated from <c>ModContext.AddFrame</c> so the UI extension can offer feeding for the selected characters
/// without touching simulation state.
/// </summary>
sealed class FeedSnapshotCache
{
    readonly Dictionary<CharacterId, bool> _hungry = [];
    readonly Dictionary<CharacterId, bool> _full = [];
    int _playerFaction = -1;

    /// <summary>Cached player faction index from the most recent snapshot (<c>-1</c> if unknown).</summary>
    public int PlayerFaction => _playerFaction;

    /// <summary>Refreshes the cache of player characters that may feed, and of those already full.</summary>
    public void Update(WorldSnapshot? snapshot)
    {
        _hungry.Clear();
        _full.Clear();
        _playerFaction = -1;
        if (snapshot is null)
            return;

        foreach (var character in snapshot.Characters)
        {
            if (!character.IsPlayer)
                continue;

            if (_playerFaction < 0 && character.Faction >= 0)
                _playerFaction = character.Faction;

            float hungerRate = character.Hud is { } hud
                ? hud.RaceHungerRate
                : (character.Appearance?.Race?.GetFloat("hunger rate", 1f) ?? 1f);
            if (hungerRate <= 0f)
                continue;

            string raceId = character.Appearance?.Race?.StringId ?? "";
            string raceName = character.Appearance?.Race?.GetString("name") ?? "";
            if (!RaceGate.AllowsRace(raceId, raceName))
                continue;

            if (character.Body is not { Dead: false, Unconscious: false } body
                || character.Down
                || character.InCombat
                || !character.CarriedBy.IsNone
                || !character.Carrying.IsNone
                || character.Prison is not null)
            {
                continue;
            }

            float stomachFed = character.Hud?.Fed ?? 0f;
            if (FeedTypes.IsAlreadyFullToStart(body.Hunger, stomachFed))
                _full[character.Id] = true;
            else
                _hungry[character.Id] = true;
        }
    }

    /// <summary>
    /// The selected characters that may feed on this target now, in selection order, without duplicates.
    /// </summary>
    public IReadOnlyList<CharacterId> CollectEligibleFeeders(
        IReadOnlyList<CharacterId> selected,
        CharacterId targetId,
        FeedSettings settings,
        bool isDeadTarget) =>
        CollectFrom(_hungry, selected, targetId, settings, isDeadTarget);

    /// <summary>
    /// The selected characters that could feed on this target but are already full, so the UI can show a greyed-out <c>Feed</c> row instead of
    /// hiding it.
    /// </summary>
    public IReadOnlyList<CharacterId> CollectFullFeeders(
        IReadOnlyList<CharacterId> selected,
        CharacterId targetId,
        FeedSettings settings,
        bool isDeadTarget) =>
        CollectFrom(_full, selected, targetId, settings, isDeadTarget);

    static List<CharacterId> CollectFrom(
        Dictionary<CharacterId, bool> source,
        IReadOnlyList<CharacterId> selected,
        CharacterId targetId,
        FeedSettings settings,
        bool isDeadTarget)
    {
        List<CharacterId>? feeders = null;
        HashSet<CharacterId>? seen = null;

        foreach (var candidateId in selected)
        {
            if (candidateId == targetId || !source.ContainsKey(candidateId))
                continue;

            bool canFeed = isDeadTarget ? settings.FeedCorpses : settings.FeedIncapacitated;
            if (!canFeed)
                continue;

            seen ??= [];
            if (!seen.Add(candidateId))
                continue;

            feeders ??= [];
            feeders.Add(candidateId);
        }

        return feeders ?? [];
    }
}

/// <summary>
/// Exposes the hold-right-click <c>Feed</c> row when one or more selected player characters whose race is on the list target an eligible
/// non-robot corpse, unconscious victim or restrained captive.
/// </summary>
public sealed class FeedUi : IUiExtension
{
    readonly FeedSettings _settings;
    readonly FeedSnapshotCache _cache;

    internal FeedUi(FeedSettings settings, FeedSnapshotCache cache)
    {
        _settings = settings;
        _cache = cache;
    }

    /// <summary>Implements <see cref="IUiExtension.Id"/>.</summary>
    public string Id => "predatory-feeding";

    /// <summary>Implements <see cref="IUiExtension.Register"/>.</summary>
    public void Register(UiRegistration registration) => registration.AddCharacterMenuVerbs(Verbs);

    internal IEnumerable<UiMenuVerb> Verbs(UiMenuContext context)
    {
        if (!_settings.Enabled)
            return [];

        var target = context.Target;
        if (!TryClassifyEligibleTarget(target, _cache.PlayerFaction, out bool isDeadTarget))
            return [];

        var feeders = _cache.CollectEligibleFeeders(context.Selected, target.Id, _settings, isDeadTarget);
        if (feeders.Count > 0)
        {
            return
            [
                new UiMenuVerb(FeedTypes.FeedVerbCaption, () =>
                {
                    if (_settings.LogFeeding)
                        Log.Info(FormattableString.Invariant($"feed menu: feeders={feeders.Count} target={target.Id} tick={context.Tick}"));

                    foreach (var feederId in feeders)
                        context.Enqueue(new FeedCommand(feederId, target.Id) { Tick = context.Tick });
                }),
            ];
        }

        var fullFeeders = _cache.CollectFullFeeders(context.Selected, target.Id, _settings, isDeadTarget);
        if (fullFeeders.Count == 0)
            return [];

        return
        [
            new UiMenuVerb(FeedTypes.FeedVerbCaption, () =>
            {
                // Ignore Shift and emit at most one command so "Already full." is said once, not once per selected squadmate.
                if (context.Shift)
                    return;

                if (_settings.LogFeeding)
                    Log.Info(FormattableString.Invariant($"feed menu (full): feeders={fullFeeders.Count} target={target.Id} tick={context.Tick}"));

                context.Enqueue(new FeedCommand(fullFeeders[0], target.Id) { Tick = context.Tick });
            })
            {
                Unavailable = true,
            },
        ];
    }

    static bool TryClassifyEligibleTarget(CharacterSnapshot target, int playerFaction, out bool isDeadTarget)
    {
        isDeadTarget = false;
        if (!target.CarriedBy.IsNone)
            return false;

        bool isRobot = target.Hud?.Robot == true || target.Appearance?.Race?.GetBool("is robot") == true;
        if (isRobot)
            return false;

        if (target.Body is { Dead: true })
        {
            isDeadTarget = true;
            return true;
        }

        // Exclude living player-faction members from accidental feeding (mirrors FeedSystem).
        bool isPlayerMember = target.IsPlayer || (playerFaction >= 0 && target.Faction == playerFaction);
        if (isPlayerMember)
            return false;

        bool isUnconsciousOnGround = !target.InBed && target.Body is { Dead: false, Unconscious: true };
        bool isRestrained = target.Prison is not null;
        return isUnconsciousOnGround || isRestrained;
    }
}
