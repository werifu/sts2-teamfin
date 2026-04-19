using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using TeamFin.TeamFinCode.Relics;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.Patches;

// Inject "{name}" placeholder into our debt-relic descriptions. RelicModel.DynamicDescription
// is a non-virtual public getter, so we can't override it — Harmony postfix is the way.
// (For cards we use the virtual AddExtraArgsToDescription hook instead — see InterestCurseCard.)
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicDescription), MethodType.Getter)]
public static class RelicDescriptionPatch
{
    [HarmonyPostfix]
    public static void Postfix(RelicModel __instance, ref LocString __result)
    {
        switch (__instance)
        {
            case NoteRelic note:
                __result.Add("name",
                    note.Creditor != null ? PlayerNameHelper.Display(note.Creditor) : "???");
                break;
            case DeedRelic deed:
                __result.Add("name",
                    deed.Debtor != null ? PlayerNameHelper.Display(deed.Debtor) : "???");
                break;
            case BloodDebtRelic blood:
                __result.Add("name",
                    blood.Creditor != null ? PlayerNameHelper.Display(blood.Creditor) : "???");
                break;
        }
    }
}
