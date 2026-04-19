using MegaCrit.Sts2.Core.Helpers;
using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.sts2.Core.Nodes.TopBar;
using TeamFin.TeamFinCode.Network;
using TeamFin.TeamFinCode.Relics;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.UI;

// Floating popup anchored below the gold icon. Mimics NPotionPopup:
//   - no dim background
//   - vertical stack of action buttons
//   - click outside or ESC closes it
//   - fade in/out
public sealed partial class GoldActionMenu : Control
{
    private NTopBarGold _holder = null!;
    private PanelContainer _panel = null!;
    private Tween? _tween;
    private bool _removing;

    public static void Toggle(NTopBarGold holder)
    {
        // Toggle: if one is already open, close it; else open a new one.
        foreach (var child in holder.GetChildren())
        {
            if (child is GoldActionMenu existing)
            {
                existing.Remove();
                return;
            }
        }

        var menu = new GoldActionMenu { _holder = holder };
        holder.AddChildSafely(menu);
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Pass;
        TopLevel = true;   // positions are in global space; don't inherit holder transform

        _panel = new PanelContainer { CustomMinimumSize = new Vector2(180, 0) };
        AddChild(_panel);

        var vbox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _panel.AddChild(vbox);

        vbox.AddChild(StyledButton.Create(L10n.Borrow(), OnBorrow));
        vbox.AddChild(StyledButton.Create(L10n.Repay(), OnRepay));

        // Initial fade/position setup happens after size is measured.
        Modulate = Colors.Transparent;
        Callable.From(PositionAndFadeIn).CallDeferred();
    }

    private void PositionAndFadeIn()
    {
        // Center horizontally under the gold icon, a bit below it.
        var ownSize = _panel.Size;
        var holderGlobal = _holder.GlobalPosition;
        var holderSize = _holder.Size;

        GlobalPosition = holderGlobal
            + new Vector2(holderSize.X / 2f - ownSize.X / 2f, holderSize.Y + 8f);

        _tween?.Kill();
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(this, "modulate", Colors.White, 0.12f)
            .SetTrans(Tween.TransitionType.Sine);
        _tween.TweenProperty(_panel, "position:y",
                _panel.Position.Y, 0.15f).From(_panel.Position.Y - 12f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
    }

    public override void _Input(InputEvent e)
    {
        // Mouse click outside our rect → close.
        if (e is InputEventMouseButton mb && mb.IsReleased()
            && (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right))
        {
            if (!GetGlobalRect().HasPoint(GetGlobalMousePosition()))
                Remove();
        }
        else if (e.IsActionPressed("ui_cancel"))
        {
            Remove();
        }
    }

    public void Remove()
    {
        if (_removing) return;
        _removing = true;
        _tween?.Kill();
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(this, "modulate", Colors.Transparent, 0.10f);
        _tween.TweenProperty(_panel, "position:y",
            _panel.Position.Y - 12f, 0.15f).SetEase(Tween.EaseType.In);
        _tween.Chain().TweenCallback(Callable.From(QueueFree));
    }

    // ---- actions ----

    private void OnBorrow()
    {
        Remove();
        TeammateSelectorPopup.Show(
            L10n.PickBorrowTarget(),
            filter: null,
            onSelected: creditor =>
            {
                NumberInputPopup.Show(
                    L10n.BorrowHowMuch(PlayerNameHelper.Display(creditor)),
                    1, 999, 50,
                    confirmLabel: L10n.Ask(),
                    onConfirm: amount =>
                    {
                        if (amount <= 0) return;
                        var runState = RunManager.Instance?.DebugOnlyGetState();
                        var me = runState == null ? null : LocalContext.GetMe(runState);
                        if (me == null) return;
                        TeamFinNetHub.BeginBorrow(me, creditor, amount);
                    });
            });
    }

    private void OnRepay()
    {
        Remove();
        var runState = RunManager.Instance?.DebugOnlyGetState();
        var me = runState == null ? null : LocalContext.GetMe(runState);
        if (me == null) return;

        var activeNotes = me.Relics.OfType<NoteRelic>()
            .Where(n => !n.IsUsedUp && n.TeamFin_Amount > 0)
            .ToList();
        if (activeNotes.Count == 0) return;

        if (activeNotes.Count == 1)
        {
            var note = activeNotes[0];
            var creditor = note.Creditor;
            if (creditor == null) return;
            PromptAmount(me, creditor, note);
            return;
        }

        TeammateSelectorPopup.Show(
            L10n.PickRepayTarget(),
            filter: p => activeNotes.Any(n => n.CreditorNetId == p.NetId),
            onSelected: creditor =>
            {
                var note = activeNotes.First(n => n.CreditorNetId == creditor.NetId);
                PromptAmount(me, creditor, note);
            });
    }

    private static void PromptAmount(Player me, Player creditor, NoteRelic note)
    {
        var cap = DebtService.MaxRepay(me, creditor.NetId);
        if (cap <= 0) return;
        NumberInputPopup.Show(
            L10n.RepayHowMuch(PlayerNameHelper.Display(creditor), note.TeamFin_Amount),
            1, cap, Math.Min(cap, note.TeamFin_Amount),
            confirmLabel: L10n.Repay(),
            onConfirm: amount =>
            {
                if (amount <= 0) return;
                TeamFinNetHub.BeginRepay(me, creditor, amount);
            });
    }

    private static Button NewButton(string text, Action onPressed)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(160, 44) };
        b.AddThemeFontSizeOverride("font_size", 18);
        b.Pressed += onPressed;
        return b;
    }
}
