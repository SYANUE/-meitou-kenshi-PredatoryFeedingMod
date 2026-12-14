using System.Reflection;
using HarmonyLib;

namespace PredatoryFeeding;

/// <summary>
/// Lets the mod's <c>Feed</c> row past the game's animals-only selection filter. The original's context menu keeps only its own animal orders
/// (attack, follow, bodyguard, smash) when every selected character is an animal, and drops a code mod's row because its caption has no order
/// number; with only a player animal selected, a corpse target then had no menu at all. A postfix on the caption-to-order lookup the filter and
/// the row sort use gives the Feed caption one of those order numbers, so the row is kept for animals while every other row stays as it was.
/// </summary>
[HarmonyPatch]
static class MenuAnimalPatch
{
    /// <summary>
    /// An order number the filter accepts (the original's Follow, 31). It only decides where the row sorts among the original's verbs.
    /// </summary>
    const int FeedOrder = 31;

    /// <summary>
    /// The captions the Feed row is shown with (the translated one and the raw English one), set in <see cref="ModEntry.Initialize"/>.
    /// </summary>
    static string[] s_captions = [FeedTypes.FeedVerbCaption];

    /// <summary>
    /// Records the captions the row may be shown with; empty entries are ignored.
    /// </summary>
    internal static void SetCaptions(params string?[] captions)
    {
        var kept = captions
            .Where(caption => !string.IsNullOrEmpty(caption))
            .Select(caption => caption!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (kept.Length > 0) s_captions = kept;
    }

    /// <summary>
    /// <c>ContextMenuWindow.OrderOf(string)</c>: a private static method returning the order number of a caption, null for one not listed.
    /// </summary>
    internal static MethodInfo? TargetMethod()
    {
        var windowType = typeof(Meitou.Game.Ui.UiMenuVerb).Assembly.GetType("Meitou.Game.Ui.ContextMenuWindow");
        return windowType?.GetMethod("OrderOf", BindingFlags.Static | BindingFlags.NonPublic, [typeof(string)]);
    }

    /// <summary>
    /// Harmony skips the patch when the method is gone instead of failing the mod.
    /// </summary>
    internal static bool Prepare() => TargetMethod() is not null;

    /// <summary>
    /// Gives the Feed caption an accepted order number when the game has no entry for it. A caption may carry the chance column after a tab.
    /// </summary>
    static void Postfix(string caption, ref int? __result)
    {
        if (__result is not null) return;

        int tab = caption.IndexOf('\t');
        var label = tab >= 0 ? caption[..tab] : caption;
        foreach (var known in s_captions)
        {
            if (!string.Equals(label, known, StringComparison.Ordinal)) continue;

            __result = FeedOrder;
            return;
        }
    }
}
