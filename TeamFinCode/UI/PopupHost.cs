using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;

namespace TeamFin.TeamFinCode.UI;

// Mounts a popup as a child of NGame.Instance, positioned in the children list BEFORE
// the HoverTipsContainer. Sibling order determines draw order in Godot — this ensures
// hover tips render ABOVE our popups.
internal static class PopupHost
{
    public static void Mount(Node popup)
    {
        var game = NGame.Instance;
        if (game == null)
        {
            // Fallback: still functional, just may have z-order issue.
            game?.GetWindow()?.AddChildSafely(popup);
            return;
        }

        game.AddChildSafely(popup);

        // Move us BEFORE the HoverTipsContainer so tooltips draw on top.
        var hoverTipsContainer = game.HoverTipsContainer;
        if (hoverTipsContainer != null)
        {
            var children = game.GetChildren();
            int hoverIdx = children.IndexOf(hoverTipsContainer);
            if (hoverIdx >= 0)
                game.MoveChild(popup, hoverIdx);
        }
    }
}
