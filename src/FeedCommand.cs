using Meitou.Simulation;

namespace PredatoryFeeding;

/// <summary>
/// Queued from the hold-right-click character menu when a player character is ordered to feed on a target. Re-validated authoritatively in
/// <see cref="FeedSystem.Inputs"/>.
/// </summary>
public sealed record FeedCommand(CharacterId Feeder, CharacterId Target) : SimCommand, IPausedCommand;
