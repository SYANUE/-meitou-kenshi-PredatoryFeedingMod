using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;

namespace PredatoryFeeding;

/// <summary>
/// The mod's entry: reads every RACE record, seeds the feeding list with the Fogmen and Cannibal races, registers the settings rows, then
/// installs the simulation system, the hold-right-click row and the feeder bloodspatter patches.
/// </summary>
public sealed class ModEntry : IMod
{
    /// <summary>
    /// Gettext domain (<c>locale/&lt;lang&gt;/LC_MESSAGES/predatoryfeeding.po</c>).
    /// </summary>
    public const string TranslationDomain = "predatoryfeeding";

    /// <summary>
    /// Runs once per session, after the data load and before the first world.
    /// </summary>
    public void Initialize(ModContext context)
    {
        Log.Init(context.Log);

        // Translations first: the settings page and the job row look their text up in the mod's catalogues.
        if (!context.AddTranslations(TranslationDomain))
            Log.Info("locale: no catalogue for this language, the text stays English");

        // The menu row's caption as the host will show it (translated) and as written, so the animals-only filter patch recognises it.
        MenuAnimalPatch.SetCaptions(FeedTypes.FeedVerbCaption, context.Tr(FeedTypes.FeedVerbCaption));

        var catalog = RaceCatalog.Build(context.Data);
        RaceCatalog.Current = catalog;

        var settings = new FeedSettings();
        settings.SeedLanguage(context.Language);
        settings.SeedRaces(RaceCatalog.DefaultRaceText(context.Language));
        context.AddSettings(settings);

        FeedBloodRuntime.Bind(settings);

        // Meitou translates a registered job row's name through the owning mod's catalogues.
        context.AddJobType(FeedTypes.FeedTaskType, FeedTypes.TaskBarCaption);

        var cache = new FeedSnapshotCache();
        context.AddFrame(frame =>
        {
            cache.Update(frame.Snapshot);
            FeedBloodRuntime.UpdateFromSnapshot(frame.Snapshot);
        });

        context.AddSystem("predatory-feeding",
            build => new FeedSystem(build.Data, settings, context.Tr, context.RngPurpose),
            SystemAnchor.AfterPart(StandardParts.Player));

        context.AddUi(new FeedUi(settings, cache));

        context.Harmony.PatchAll(typeof(ModEntry).Assembly);
        VerifyHarmonyPatches(context);

        Log.Info($"ready: {catalog.All.Count} race records, {NameList.Parse(settings.RaceText).Count} list entries, "
                 + $"switch {(settings.Enabled ? "on" : "off")}, corpses {OnOff(settings.FeedCorpses)}, downed {OnOff(settings.FeedIncapacitated)}, "
                 + $"whitelist {(settings.UseWhitelist ? "on" : "off")}, "
                 + $"speed {settings.Speed:0.00}x, hunger {settings.Efficiency:0.00}x, blood {OnOff(settings.Bloodspatter)}");
        Log.Info($"races: {RaceGate.Describe()}");
        Log.Info($"animals-only menu rows: {(MenuAnimalPatch.TargetMethod() is null ? "unavailable (game moved OrderOf)" : "active")}");
        if (RaceGate.IsEmpty)
            Log.Info("races: the list is empty, so nobody can feed until a race name is added");
        else if (!RaceGate.AnyAllowed)
            Log.Info("races: the list matches no loaded race, so nobody can feed; press Fill or check the spelling");
    }

    /// <summary>
    /// Logs any patch that did not attach, so a game update that moves a target is visible in the log instead of silent.
    /// </summary>
    static void VerifyHarmonyPatches(ModContext context)
    {
        (string Name, Type PatchType, MethodInfo? Method)[] targets =
        [
            ("CharacterFeed/GameHost.Drawn", typeof(FeedBloodDrawnPatch), FeedBloodDrawnPatch.TargetMethod()),
            ("CharacterRenderer.WriteMaterials", typeof(FeedBloodMaterialsPatch), FeedBloodMaterialsPatch.TargetMethod()),
            ("ContextMenuWindow.OrderOf", typeof(MenuAnimalPatch), MenuAnimalPatch.TargetMethod()),
        ];

        foreach (var (name, patchType, method) in targets)
        {
            var info = method is null ? null : Harmony.GetPatchInfo(method);
            bool attached = info is not null
                && info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                    .Any(patch => patch.PatchMethod.DeclaringType == patchType);
            if (!attached)
                context.LogError($"Harmony patch target missing or unpatched: {name}");
        }

        if (!FeedSystem.IsSightRayResolved)
            context.LogError("Reflection accessor missing: SightRay.Sees (sneak resume falls back to the sight map)");

        if (!FeedBloodRuntime.IsMaterialAccessorReady)
            context.LogError("Reflection accessor missing: CharacterRenderer material fields (feeder blood colour degraded)");
    }

    static string OnOff(bool value) => value ? "on" : "off";
}
