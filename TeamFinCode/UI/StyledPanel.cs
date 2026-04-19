using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace TeamFin.TeamFinCode.UI;

// Dark rounded panel with a subtle gold border — mimics the inspect-relic popup aesthetic.
// Colors sourced from StsColors so it matches the game's palette.
internal static class StyledPanel
{
    public static PanelContainer Create(Vector2 minSize)
    {
        var panel = new PanelContainer { CustomMinimumSize = minSize };

        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.10f, 0.17f, 0.95f),
            BorderColor = new Color(StsColors.gold, 0.65f),
            CornerRadiusTopLeft = 14,
            CornerRadiusTopRight = 14,
            CornerRadiusBottomLeft = 14,
            CornerRadiusBottomRight = 14,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            ContentMarginTop = 16,
            ContentMarginBottom = 16,
            ContentMarginLeft = 28,
            ContentMarginRight = 28,
            ShadowColor = new Color(0, 0, 0, 0.6f),
            ShadowSize = 12,
        };

        panel.AddThemeStyleboxOverride("panel", box);
        return panel;
    }

    public static Label TitleLabel(string text, int fontSize = 28)
    {
        var l = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Word,
        };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_color", StsColors.cream);
        l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }

    public static Label SubLabel(string text, int fontSize = 18)
    {
        var l = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Word,
        };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_color", StsColors.halfTransparentCream);
        return l;
    }
}
