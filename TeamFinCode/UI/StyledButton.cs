using System;
using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace TeamFin.TeamFinCode.UI;

// Clickable styled "button" backed by PanelContainer + RichTextLabel so we can render
// BBCode-style markup ([color=gold]欠条[/color]) for distinguishing item names.
// Single-line layout, fixed height — no autowrap (caused popup overflow with long text).
internal static class StyledButton
{
    // Default size suits compact menus (借/还/取消). Long-text option popups should
    // pass a wider minSize. Set allowWrap=true to render text on up to 2 lines (used by
    // the loan-options panel where each option's prose doesn't fit a single line).
    public static Control Create(
        string text, Action onPressed,
        bool disabled = false, string? disabledTooltip = null,
        Vector2? minSize = null,
        bool allowWrap = false)
    {
        var panel = new PanelContainer
        {
            CustomMinimumSize = minSize ?? new Vector2(180, 44),
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = disabled && !string.IsNullOrEmpty(disabledTooltip) ? disabledTooltip : null,
        };

        var normal = MakeBox(new Color(0.10f, 0.13f, 0.20f, 0.85f), new Color(StsColors.gold, 0.35f));
        var hover = MakeBox(new Color(0.14f, 0.17f, 0.26f, 0.90f), new Color(StsColors.gold, 0.70f));
        var disabledBox = MakeBox(new Color(0.07f, 0.09f, 0.14f, 0.55f), new Color(StsColors.gold, 0.10f));
        panel.AddThemeStyleboxOverride("panel", disabled ? disabledBox : normal);

        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = false,
            AutowrapMode = allowWrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
            ScrollActive = false,
            ScrollFollowing = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0, allowWrap ? 56 : 28),
            ClipContents = true,
        };
        label.AddThemeFontSizeOverride("normal_font_size", 17);
        label.AddThemeColorOverride("default_color",
            disabled ? new Color(StsColors.cream, 0.30f) : StsColors.cream);
        label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        label.AddThemeConstantOverride("outline_size", 3);
        // [center] ensures the BBCode-rendered line is horizontally centered within the panel.
        label.Text = $"[center]{text}[/center]";
        panel.AddChild(label);

        if (!disabled)
        {
            panel.GuiInput += e =>
            {
                if (e is InputEventMouseButton mb && mb.IsReleased() && mb.ButtonIndex == MouseButton.Left)
                    onPressed();
            };
            panel.MouseEntered += () => panel.AddThemeStyleboxOverride("panel", hover);
            panel.MouseExited += () => panel.AddThemeStyleboxOverride("panel", normal);
        }

        return panel;
    }

    private static StyleBoxFlat MakeBox(Color bg, Color border) => new()
    {
        BgColor = bg,
        BorderColor = border,
        CornerRadiusTopLeft = 8,
        CornerRadiusTopRight = 8,
        CornerRadiusBottomLeft = 8,
        CornerRadiusBottomRight = 8,
        BorderWidthTop = 1,
        BorderWidthBottom = 1,
        BorderWidthLeft = 1,
        BorderWidthRight = 1,
        ContentMarginTop = 8,
        ContentMarginBottom = 8,
        ContentMarginLeft = 16,
        ContentMarginRight = 16,
    };
}
