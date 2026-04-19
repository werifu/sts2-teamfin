using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;

namespace TeamFin.TeamFinCode.Services;

public static class PlayerNameHelper
{
    // Preferred display name: Steam nick if available; fallback "P{slot+1}"; last resort NetId.
    public static string Display(Player p)
    {
        try
        {
            var platform = RunManager.Instance?.NetService?.Platform;
            if (platform != null)
            {
                var name = PlatformUtil.GetPlayerName(platform.Value, p.NetId);
                if (!string.IsNullOrEmpty(name)) return name;
            }
        }
        catch { /* fall through */ }

        try
        {
            var runState = p.RunState;
            var slot = runState?.GetPlayerSlotIndex(p);
            if (slot.HasValue && slot.Value >= 0) return $"P{slot.Value + 1}";
        }
        catch { /* fall through */ }

        return p.NetId.ToString();
    }
}
