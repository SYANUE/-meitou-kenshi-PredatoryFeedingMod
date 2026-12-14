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

    /// <summary>
    /// What the snapshot can say about a target: a person's corpse or unconscious/restrained body, or an animal that is down. An animal has no
    /// <see cref="CharacterSnapshot.Body"/>, so the snapshot cannot tell its corpse from an out-cold body; <see cref="FeedTargetKind.AnimalDown"/>
    /// lets the two target switches both count and leaves that call to <see cref="FeedSystem"/>.
    /// </summary>
    public enum FeedTargetKind
    {
        Dead,
        Incapacitated,
        AnimalDown,
    }

    /// <summary>Cached player faction index from the most recent snapshot (<c>-1</c> if unknown).</summary>
    public int PlayerFaction => _playerFaction;

    /// <summary>Refreshes the cache of player characters and player-squad animals that may feed, and of those already full.</summary>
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

            if (character.Animal)
            {
                // A player animal eats through its own skeleton's clip and needs no Body. The snapshot carries no hunger for it, so it is
                // offered as available and FeedSystem posts "Already full." itself when the order arrives.
                if (character.Down
                    || !character.Conscious
                    || !character.Standing
                    || character.InCombat
                    || !character.CarriedBy.IsNone
                    || !character.Carrying.IsNone
                    || character.Prison is not null)
                {
                    continue;
                }

                _hungry[character.Id] = true;
                continue;
            }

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
        FeedTargetKind targetKind) =>
        CollectFrom(_hungry, selected, targetId, settings, targetKind);

    /// <summary>
    /// The selected characters that could feed on this target but are already full, so the UI can show a greyed-out <c>Feed</c> row instead of
    /// hiding it.
    /// </summary>
    public IReadOnlyList<CharacterId> CollectFullFeeders(
        IReadOnlyList<CharacterId> selected,
        CharacterId targetId,
        FeedSettings settings,
        FeedTargetKind targetKind) =>
        CollectFrom(_full, selected, targetId, settings, targetKind);

    static List<CharacterId> CollectFrom(
        Dictionary<CharacterId, bool> source,
        IReadOnlyList<CharacterId> selected,
        CharacterId targetId,
        FeedSettings settings,
        FeedTargetKind targetKind)
    {
        List<CharacterId>? feeders = null;
        HashSet<CharacterId>? seen = null;

        foreach (var candidateId in selected)
        {
            if (candidateId == targetId || !source.ContainsKey(candidateId))
                continue;

            bool canFeed = targetKind switch
            {
                FeedTargetKind.Dead => settings.FeedCorpses,
                FeedTargetKind.Incapacitated => settings.FeedIncapacitated,
                FeedTargetKind.AnimalDown => settings.FeedCorpses || settings.FeedIncapacitated,
                _ => false,
            };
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
/// Exposes the hold-right-click <c>Feed</c> row when one or more selected player characters or player-squad animals whose race is on the list
/// target an eligible non-robot corpse, unconscious victim, restrained captive or downed animal.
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
        if (!TryClassifyEligibleTarget(target, _cache.PlayerFaction, out var targetKind))
            return [];

        var feeders = _cache.CollectEligibleFeeders(context.Selected, target.Id, _settings, targetKind);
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

        var fullFeeders = _cache.CollectFullFeeders(context.Selected, target.Id, _settings, targetKind);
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

    static bool TryClassifyEligibleTarget(CharacterSnapshot target, int playerFaction, out FeedSnapshotCache.FeedTargetKind targetKind)
    {
        targetKind = default;
        if (!target.CarriedBy.IsNone)
            return false;

        bool isRobot = target.Hud?.Robot == true || target.Appearance?.Race?.GetBool("is robot") == true;
        if (isRobot)
            return false;

        if (target.Animal)
        {
            // An animal has no Body, so Down (dead, out cold, playing dead or carried) is all the menu can test. Both target switches can
            // apply because the snapshot cannot say which one does; FeedSystem makes that call.
            bool isPlayerMemberAnimal = target.IsPlayer || (playerFaction >= 0 && target.Faction == playerFaction);
            if (!target.Down || isPlayerMemberAnimal)
                return false;

            targetKind = FeedSnapshotCache.FeedTargetKind.AnimalDown;
            return true;
        }

        if (target.Body is { Dead: true })
        {
            targetKind = FeedSnapshotCache.FeedTargetKind.Dead;
            return true;
        }

        // Exclude living player-faction members from accidental feeding (mirrors FeedSystem).
        bool isPlayerMember = target.IsPlayer || (playerFaction >= 0 && target.Faction == playerFaction);
        if (isPlayerMember)
            return false;

        bool isUnconsciousOnGround = !target.InBed && target.Body is { Dead: false, Unconscious: true };
        bool isRestrained = target.Prison is not null;
        if (!isUnconsciousOnGround && !isRestrained)
            return false;

        targetKind = FeedSnapshotCache.FeedTargetKind.Incapacitated;
        return true;
    }
}
