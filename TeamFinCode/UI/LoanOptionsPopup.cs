using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using TeamFin.TeamFinCode.Cards;
using TeamFin.TeamFinCode.Relics;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.UI;

public sealed partial class LoanOptionsPopup : Control
{
    private Player _borrower = null!;
    private Player _me = null!;
    private int _amount;
    private TaskCompletionSource<(LoanOption option, int stolenSlot)> _tcs = null!;
    private PanelContainer _panel = null!;

    public static Task<(LoanOption option, int stolenSlot)> ShowAsync(
        Player borrower, Player creditor, int amount)
    {
        var p = new LoanOptionsPopup
        {
            _borrower = borrower, _me = creditor, _amount = amount,
            _tcs = new TaskCompletionSource<(LoanOption, int)>(),
        };
        PopupHost.Mount(p);
        return p._tcs.Task;
    }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        var backdrop = new ColorRect { Color = new Color(0, 0, 0, 0.8f), MouseFilter = MouseFilterEnum.Stop };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        // Hard cap height so a long button list never bursts the viewport.
        _panel = StyledPanel.Create(new Vector2(720, 0));
        _panel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var maxH = GetViewportRect().Size.Y * 0.85f;
        _panel.CustomMinimumSize = new Vector2(720, 0);
        AddChild(_panel);

        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _panel.AddChild(body);

        var bname = PlayerNameHelper.Display(_borrower);
        body.AddChild(StyledPanel.TitleLabel(L10n.BorrowerAsks(bname, _amount), 24));
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 16) });

        bool canLend = _me.Gold >= _amount;
        bool canSteal = canLend && _amount >= 50;
        string lowGoldHint = L10n.NotEnoughGoldHint(_me.Gold, _amount);
        string lowAmountHint = L10n.AmountTooLowHint(50);

        // Wider + taller to fit the 2-line wrapped prose.
        var wideBtn = new Vector2(640, 76);

        var btnInterest = StyledButton.Create(L10n.OptInterest(_amount),
            () => Resolve(LoanOption.Interest, -1),
            disabled: !canLend, disabledTooltip: lowGoldHint, minSize: wideBtn, allowWrap: true);
        HoverTipHelper.Attach(btnInterest, BuildInterestTips);
        body.AddChild(btnInterest);

        var btnBlood = StyledButton.Create(L10n.OptBloodDebt(_amount),
            () => Resolve(LoanOption.BloodDebt, -1),
            disabled: !canLend, disabledTooltip: lowGoldHint, minSize: wideBtn, allowWrap: true);
        HoverTipHelper.Attach(btnBlood, BuildBloodTips);
        body.AddChild(btnBlood);

        var btnSteal = StyledButton.Create(L10n.OptStealRelic(_amount),
            ChooseRelicAndResolve,
            disabled: !canSteal,
            disabledTooltip: !canLend ? lowGoldHint : lowAmountHint, minSize: wideBtn, allowWrap: true);
        HoverTipHelper.Attach(btnSteal, BuildStealTips);
        body.AddChild(btnSteal);

        // Refuse text is short — single line is enough.
        var btnRefuse = StyledButton.Create(L10n.OptRefuse(bname),
            () => Resolve(LoanOption.Refuse, -1), minSize: new Vector2(640, 52));
        HoverTipHelper.Attach(btnRefuse, BuildRefuseTips);
        body.AddChild(btnRefuse);

        Callable.From(() =>
        {
            var vp = GetViewportRect().Size;
            _panel.Position = (vp - _panel.Size) / 2f;
        }).CallDeferred();
    }

    // --- Tooltip builders ---
    // Each option's tooltip lists the relics/cards the borrower and creditor will end up with.
    // Build preview instances so descriptions render with the actual loan amount + name.

    private NoteRelic NotePreview()
    {
        var r = (NoteRelic)ModelDb.Relic<NoteRelic>().ToMutable();
        r.Owner = _borrower;
        r.TeamFin_CreditorNetId = _me.NetId.ToString();
        r.TeamFin_Amount = _amount;
        return r;
    }

    private DeedRelic DeedPreview()
    {
        var r = (DeedRelic)ModelDb.Relic<DeedRelic>().ToMutable();
        r.Owner = _me;
        r.TeamFin_DebtorNetId = _borrower.NetId.ToString();
        r.TeamFin_Amount = _amount;
        return r;
    }

    private BloodDebtRelic BloodPreview()
    {
        var r = (BloodDebtRelic)ModelDb.Relic<BloodDebtRelic>().ToMutable();
        r.Owner = _borrower;
        r.TeamFin_CreditorNetId = _me.NetId.ToString();
        return r;
    }

    private InterestCurseCard CardPreview()
    {
        var c = (InterestCurseCard)ModelDb.Card<InterestCurseCard>().ToMutable();
        c.Owner = _borrower;
        c.TeamFin_CreditorNetId = _me.NetId.ToString();
        return c;
    }

    private IEnumerable<IHoverTip> BuildInterestTips() =>
        HoverTipFactory.FromRelic(NotePreview())
            .Concat(HoverTipFactory.FromRelic(DeedPreview()))
            .Concat(new[] { HoverTipFactory.FromCard(CardPreview()) });

    private IEnumerable<IHoverTip> BuildBloodTips() =>
        HoverTipFactory.FromRelic(NotePreview())
            .Concat(HoverTipFactory.FromRelic(DeedPreview()))
            .Concat(HoverTipFactory.FromRelic(BloodPreview()));

    private IEnumerable<IHoverTip> BuildStealTips() =>
        HoverTipFactory.FromRelic(NotePreview())
            .Concat(HoverTipFactory.FromRelic(DeedPreview()));

    private IEnumerable<IHoverTip> BuildRefuseTips() =>
        HoverTipFactory.FromRelic<JokerMaskRelic>();

    // --- Resolve / steal / close ---

    private void ChooseRelicAndResolve()
    {
        var candidates = _borrower.Relics
            .Select((r, idx) => (relic: r, slot: idx))
            .Where(p => p.relic is not TeamFinRelic && !p.relic.IsMelted)
            .ToList();

        if (candidates.Count == 0)
        {
            MainFile.Logger.Info("[LoanOptionsPopup] no relic to steal, fallback to Interest");
            Resolve(LoanOption.Interest, -1);
            return;
        }

        var rng = _borrower.PlayerRng.Rewards;
        var pick = candidates[rng.NextInt(0, candidates.Count)];
        Resolve(LoanOption.StealRelic, pick.slot);
    }

    private void Resolve(LoanOption option, int stolenSlot)
    {
        MainFile.Logger.Info($"[LoanOptionsPopup] picked {option} slot={stolenSlot}");
        _tcs.TrySetResult((option, stolenSlot));
        QueueFree();
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        _tcs.TrySetResult((LoanOption.Refuse, -1));
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) Resolve(LoanOption.Refuse, -1);
    }
}
