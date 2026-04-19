using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.UI;

public sealed partial class TeammateSelectorPopup : Control
{
    private string _title = "";
    private Func<Player, bool>? _filter;
    private Action<Player>? _onSelected;
    private PanelContainer _panel = null!;

    public static TeammateSelectorPopup Show(
        string title, Func<Player, bool>? filter, Action<Player> onSelected)
    {
        var p = new TeammateSelectorPopup
        {
            _title = title, _filter = filter, _onSelected = onSelected,
        };
        PopupHost.Mount(p);
        return p;
    }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        var backdrop = new ColorRect { Color = new Color(0, 0, 0, 0.8f), MouseFilter = MouseFilterEnum.Stop };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        backdrop.GuiInput += OnBackdropInput;
        AddChild(backdrop);

        _panel = StyledPanel.Create(new Vector2(440, 0));
        AddChild(_panel);

        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _panel.AddChild(body);

        body.AddChild(StyledPanel.TitleLabel(_title, 26));
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });

        var runState = RunManager.Instance?.DebugOnlyGetState();
        var me = runState == null ? null : LocalContext.GetMe(runState);
        var candidates = new List<Player>();
        if (runState != null && me != null)
        {
            foreach (var p in runState.Players)
            {
                if (p.NetId == me.NetId) continue;
                if (_filter != null && !_filter(p)) continue;
                candidates.Add(p);
            }
        }

        if (candidates.Count == 0)
            body.AddChild(StyledPanel.SubLabel(L10n.NoTeammates()));
        else
            foreach (var p in candidates)
            {
                var name = PlayerNameHelper.Display(p);
                body.AddChild(StyledButton.Create(name,
                    () => { _onSelected?.Invoke(p); QueueFree(); }));
            }

        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
        body.AddChild(StyledButton.Create(L10n.Cancel(), QueueFree));

        Callable.From(() =>
        {
            var vp = GetViewportRect().Size;
            _panel.Position = (vp - _panel.Size) / 2f;
        }).CallDeferred();
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) QueueFree();
    }

    private void OnBackdropInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.IsReleased() && mb.ButtonIndex == MouseButton.Left)
        {
            if (!_panel.GetGlobalRect().HasPoint(GetGlobalMousePosition()))
                QueueFree();
        }
    }
}
