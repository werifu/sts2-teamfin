using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Saves.Runs;
using TeamFin.TeamFinCode.Relics;
using TeamFin.TeamFinCode.Services;

namespace TeamFin.TeamFinCode.Cards;

[Pool(typeof(CurseCardPool))]
public sealed class InterestCurseCard : TeamFinCard
{
    public InterestCurseCard()
        : base(1, CardType.Curse, CardRarity.Curse, TargetType.Self) { }

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        new[] { CardKeyword.Exhaust };

    [SavedProperty] public string TeamFin_CreditorNetId { get; set; } = "0";

    public ulong CreditorNetId =>
        ulong.TryParse(TeamFin_CreditorNetId, out var v) ? v : 0UL;

    // 5 by default, but clamped to whatever gold the borrower currently has so we can't
    // transfer more than they own (avoids printing money out of nothing when broke).
    private const int FullCost = 5;

    private int CurrentTransfer => System.Math.Min(FullCost, Owner?.Gold ?? FullCost);

    // Inject "{name}" and "{transfer}" into the rendered description. {transfer} updates
    // every time the description is re-rendered, so the card text reflects current gold.
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        var creditor = Owner?.RunState.Players.FirstOrDefault(p => p.NetId == CreditorNetId);
        description.Add("name", creditor != null ? PlayerNameHelper.Display(creditor) : "???");
        description.Add("transfer", CurrentTransfer);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var note = Owner.Relics.OfType<NoteRelic>()
            .FirstOrDefault(n => !n.IsUsedUp && n.CreditorNetId == CreditorNetId);
        if (note == null) return;

        Player? creditor = Owner.RunState.Players.FirstOrDefault(p => p.NetId == CreditorNetId);
        if (creditor == null) return;

        var transfer = CurrentTransfer;
        if (transfer <= 0) return;   // broke → no money transfer, no draw, just exhausts.

        await PlayerCmd.LoseGold(transfer, Owner, GoldLossType.Spent);
        await PlayerCmd.GainGold(transfer, creditor);
        await CardPileCmd.Draw(choiceContext, 1, Owner);
    }
}
