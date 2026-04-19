using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;

namespace TeamFin.TeamFinCode.UI;

// Centered modal styled after the inspect-relic panel: dark rounded panel with
// gold border, cream-colored title, number adjuster, cancel/confirm at bottom.
public sealed partial class NumberInputPopup : Control
{
    private string _title = "";
    private int _min, _max, _value;
    private string _confirmLabel = "OK";
    private Action<int>? _onConfirm;
    private Action? _onCancel;
    private LineEdit _input = null!;
    private PanelContainer _panel = null!;

    public static NumberInputPopup Show(
        string title, int min, int max, int initial,
        Action<int> onConfirm, string confirmLabel = "OK", Action? onCancel = null)
    {
        var p = new NumberInputPopup
        {
            _title = title,
            _min = min, _max = max,
            _value = Math.Clamp(initial, min, max),
            _confirmLabel = confirmLabel,
            _onConfirm = onConfirm,
            _onCancel = onCancel,
        };
        PopupHost.Mount(p);
        return p;
    }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        // Full-screen dim backdrop, click-to-close.
        var backdrop = new ColorRect
        {
            Color = new Color(0, 0, 0, 0.8f),
            MouseFilter = MouseFilterEnum.Stop,
        };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        backdrop.GuiInput += OnBackdropInput;
        AddChild(backdrop);

        _panel = StyledPanel.Create(new Vector2(540, 0));
        AddChild(_panel);

        // Compact body: small uniform spacing instead of explicit spacer Controls.
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(body);

        body.AddChild(StyledPanel.TitleLabel(_title, 22));

        // Number row: [-] [input] [+]
        var row = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        body.AddChild(row);
        row.AddChild(SmallBtn("−", () => Adjust(-1)));

        _input = new LineEdit
        {
            Text = _value.ToString(),
            CustomMinimumSize = new Vector2(180, 40),
            Alignment = HorizontalAlignment.Center,
        };
        _input.AddThemeFontSizeOverride("font_size", 22);
        _input.AddThemeColorOverride("font_color", StsColors.cream);
        _input.TextChanged += OnText;
        row.AddChild(_input);

        row.AddChild(SmallBtn("+", () => Adjust(1)));

        // Button row
        var actions = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        body.AddChild(actions);
        actions.AddChild(StyledButton.Create(L10n.Cancel(),
            () => { _onCancel?.Invoke(); QueueFree(); }));
        actions.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0) });
        actions.AddChild(StyledButton.Create(_confirmLabel,
            () => { _onConfirm?.Invoke(_value); QueueFree(); }));

        Callable.From(Center).CallDeferred();
    }

    private void Center()
    {
        var vp = GetViewportRect().Size;
        _panel.Position = (vp - _panel.Size) / 2f;
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel"))
        {
            _onCancel?.Invoke();
            QueueFree();
        }
    }

    private void OnBackdropInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.IsReleased() && mb.ButtonIndex == MouseButton.Left)
        {
            // Close only when the click is outside the panel.
            if (!_panel.GetGlobalRect().HasPoint(GetGlobalMousePosition()))
            {
                _onCancel?.Invoke();
                QueueFree();
            }
        }
    }

    private void Adjust(int d)
    {
        _value = Math.Clamp(_value + d, _min, _max);
        _input.Text = _value.ToString();
    }

    private bool _settingText;   // guard against TextChanged recursion

    private void OnText(string t)
    {
        if (_settingText) return;

        // Strip everything except digits — drops decimals, signs, letters, spaces, etc.
        var digits = new string(t.Where(char.IsDigit).ToArray());

        // Clamp into [_min, _max]; empty input becomes _min so we never submit "0" when min>0.
        int parsed = int.TryParse(digits, out var n) ? n : _min;
        int clamped = Math.Clamp(parsed, _min, _max);
        _value = clamped;

        var canonical = clamped.ToString();
        if (t != canonical)
        {
            _settingText = true;
            _input.Text = canonical;
            _input.CaretColumn = canonical.Length;
            _settingText = false;
        }
    }

    private static Button SmallBtn(string text, Action onPressed)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(48, 40) };
        b.AddThemeFontSizeOverride("font_size", 22);
        b.Pressed += onPressed;
        return b;
    }
}
