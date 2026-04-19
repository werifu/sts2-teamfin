using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using TeamFin.TeamFinCode.Network;

namespace TeamFin.TeamFinCode.Patches;

// Register TeamFin network handlers whenever a run spins up.
// NTopBar.Initialize is a reliable post-init point for the run UI.
[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
public static class NetHubRunStartPatch
{
    [HarmonyPostfix]
    public static void Postfix(IRunState runState)
    {
        TeamFinNetHub.OnRunStart();
    }
}
