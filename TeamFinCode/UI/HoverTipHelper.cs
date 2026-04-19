using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace TeamFin.TeamFinCode.UI;

// Show a NHoverTipSet (the game's native tooltip widget) when the mouse enters a
// Control, and remove it on exit. Mirrors the OnFocus/OnUnfocus pattern in NPotionPopupButton.
internal static class HoverTipHelper
{
    public static void Attach(Control owner, Func<IEnumerable<IHoverTip>> tipsProvider)
    {
        owner.MouseEntered += () =>
        {
            try
            {
                var tips = tipsProvider();
                NHoverTipSet.CreateAndShow(owner, tips, HoverTipAlignment.Right);
            }
            catch (Exception ex)
            {
                MainFile.Logger.Warn($"[HoverTipHelper] failed to show tips: {ex.Message}");
            }
        };
        owner.MouseExited += () =>
        {
            try { NHoverTipSet.Remove(owner); }
            catch { /* harmless on teardown */ }
        };
    }
}
