using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.sts2.Core.Nodes.TopBar;
using TeamFin.TeamFinCode.UI;

namespace TeamFin.TeamFinCode.Patches;

// Hook left-click on the top-bar gold icon to open GoldActionMenu.
// NTopBarGold extends NClickableControl which fires the `Released` signal on left-click.
[HarmonyPatch(typeof(NTopBarGold), "_Ready")]
public static class GoldClickPatch
{
    [HarmonyPostfix]
    public static void Postfix(NTopBarGold __instance)
    {
        // Released signal emits (NClickableControl button) — callable must take 1 arg.
        __instance.Connect(
            NClickableControl.SignalName.Released,
            Callable.From<NClickableControl>(_ => GoldActionMenu.Toggle(__instance)));
    }
}
