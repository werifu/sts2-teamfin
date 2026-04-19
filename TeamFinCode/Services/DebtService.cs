using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using TeamFin.TeamFinCode.Cards;
using TeamFin.TeamFinCode.Relics;

namespace TeamFin.TeamFinCode.Services;

public static class DebtService
{
    public static NoteRelic? FindActiveNote(Player borrower, ulong creditorNetId) =>
        borrower.Relics.OfType<NoteRelic>()
            .FirstOrDefault(n => !n.IsUsedUp && n.CreditorNetId == creditorNetId);

    public static DeedRelic? FindActiveDeed(Player creditor, ulong debtorNetId) =>
        creditor.Relics.OfType<DeedRelic>()
            .FirstOrDefault(d => !d.IsUsedUp && d.DebtorNetId == debtorNetId);

    public static BloodDebtRelic? FindActiveBloodDebt(Player borrower, ulong creditorNetId) =>
        borrower.Relics.OfType<BloodDebtRelic>()
            .FirstOrDefault(b => !b.IsUsedUp && b.CreditorNetId == creditorNetId);

    public static async Task ApplyBorrow(
        Player lender, Player borrower, int amount, LoanOption option, string? stolenRelicId = null)
    {
        MainFile.Logger.Info(
            $"[DebtService] ApplyBorrow lender={lender.NetId} borrower={borrower.NetId} " +
            $"amount={amount} option={option} stolen={stolenRelicId}");

        // Option 3 — steal a relic. Must happen BEFORE granting our own debt relics
        // (else we could pick the just-granted IOU). Owner setter on RelicModel forbids
        // moving an instance, so: remove the original, then build a fresh canonical
        // mutable of the same id and give it to the lender. Per-relic state (counters,
        // SavedProperty) does NOT carry over — acceptable for now.
        if (option == LoanOption.StealRelic && !string.IsNullOrEmpty(stolenRelicId))
        {
            var stolen = borrower.Relics.FirstOrDefault(r =>
                r.Id.Entry == stolenRelicId && r is not TeamFinRelic && !r.IsMelted);
            if (stolen != null)
            {
                var stolenModelId = stolen.Id;
                await RelicCmd.Remove(stolen);
                var fresh = ModelDb.GetById<RelicModel>(stolenModelId).ToMutable();
                await RelicCmd.Obtain(fresh, lender);
            }
        }

        if (option == LoanOption.Refuse)
        {
            await RelicCmd.Obtain<JokerMaskRelic>(borrower);
            return;
        }

        // Gold transfer.
        await PlayerCmd.LoseGold(amount, lender, GoldLossType.Spent);
        await PlayerCmd.GainGold(amount, borrower);

        // Debt relics: merge if existing pair, else fresh.
        var note = FindActiveNote(borrower, lender.NetId);
        var deed = FindActiveDeed(lender, borrower.NetId);

        if (note != null && deed != null)
        {
            note.TeamFin_Amount += amount;
            deed.TeamFin_Amount += amount;
        }
        else
        {
            note = await RelicCmd.Obtain<NoteRelic>(borrower);
            note.TeamFin_CreditorNetId = lender.NetId.ToString();
            note.TeamFin_Amount = amount;

            deed = await RelicCmd.Obtain<DeedRelic>(lender);
            deed.TeamFin_DebtorNetId = borrower.NetId.ToString();
            deed.TeamFin_Amount = amount;
        }

        if (option == LoanOption.BloodDebt && FindActiveBloodDebt(borrower, lender.NetId) == null)
        {
            var blood = await RelicCmd.Obtain<BloodDebtRelic>(borrower);
            blood.TeamFin_CreditorNetId = lender.NetId.ToString();
            blood.RefreshBleedVar();
        }
        else
        {
            FindActiveBloodDebt(borrower, lender.NetId)?.RefreshBleedVar();
        }

        if (option == LoanOption.Interest)
        {
            // Use RunState.CreateCard — it ToMutable's the canonical, sets Owner, calls
            // AddCard (registers with run's card registry — required by CardPileCmd.Add),
            // and invokes AfterCreated. This is the same path event/reward cards take.
            var canonical = ModelDb.Card<InterestCurseCard>();
            var card = (InterestCurseCard)borrower.RunState.CreateCard(canonical, borrower);
            card.TeamFin_CreditorNetId = lender.NetId.ToString();
            await CardPileCmd.Add(card, PileType.Deck, source: null, skipVisuals: true);
        }
    }

    public static async Task ApplyRepay(Player debtor, Player creditor, int amount)
    {
        var note = FindActiveNote(debtor, creditor.NetId);
        var deed = FindActiveDeed(creditor, debtor.NetId);
        if (note == null || deed == null) return;

        var actual = System.Math.Min(amount, System.Math.Min(debtor.Gold, note.TeamFin_Amount));
        if (actual <= 0) return;

        MainFile.Logger.Info(
            $"[DebtService] ApplyRepay debtor={debtor.NetId} creditor={creditor.NetId} amount={actual}");

        await PlayerCmd.LoseGold(actual, debtor, GoldLossType.Spent);
        await PlayerCmd.GainGold(actual, creditor);

        note.TeamFin_Amount -= actual;
        deed.TeamFin_Amount -= actual;

        FindActiveBloodDebt(debtor, creditor.NetId)?.RefreshBleedVar();
    }

    public static async Task ForceSettle(Player debtor)
    {
        foreach (var note in debtor.Relics.OfType<NoteRelic>().Where(n => !n.IsUsedUp).ToList())
        {
            var creditor = note.Creditor;
            if (creditor == null) continue;
            var pay = System.Math.Min(debtor.Gold, note.TeamFin_Amount);
            if (pay > 0)
                await ApplyRepay(debtor, creditor, pay);
        }
    }

    public static int MaxRepay(Player debtor, ulong creditorNetId)
    {
        var note = FindActiveNote(debtor, creditorNetId);
        if (note == null) return 0;
        return System.Math.Min(debtor.Gold, note.TeamFin_Amount);
    }
}
