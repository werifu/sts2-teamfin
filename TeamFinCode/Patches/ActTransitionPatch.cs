using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.Patches;

// When all players have voted to move to the next act, force-settle debts for the
// local player before the transition. Each client runs this on their own copy, so
// every borrower gets settled locally and cross-client state stays consistent.
[HarmonyPatch(typeof(ActChangeSynchronizer), "MoveToNextAct")]
public static class ActTransitionPatch
{
    [HarmonyPrefix]
    public static void Prefix()
    {
        var runState = RunManager.Instance?.DebugOnlyGetState();
        if (runState == null) return;

        var me = LocalContext.GetMe(runState);
        if (me == null) return;

        MainFile.Logger.Info($"[ActTransitionPatch] act change → force settle for {me.NetId}");
        TaskHelper.RunSafely(DebtService.ForceSettle(me));
    }
}
