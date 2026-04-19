using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using TeamFin.TeamFinCode.Services;
using TeamFin.TeamFinCode.UI;

namespace TeamFin.TeamFinCode.Network;

// Hybrid sync:
//   - BorrowRequestMessage (INetMessage) kicks off the borrow coroutine on every client
//     (simple one-way trigger with args).
//   - Inside the coroutine, the creditor's 4-option response rides on PlayerChoiceSynchronizer
//     (the game's sanctioned choice channel).
//   - State mutations happen via DebtService which uses standard Commands
//     (PlayerCmd / RelicCmd / CardPileCmd) that auto-sync through ActionQueueSynchronizer.
//   - RepayMessage (INetMessage) is a one-sided broadcast — no response step.
public static class TeamFinNetHub
{
    private static RunLocationTargetedMessageBuffer? _buffer;

    public static void OnRunStart()
    {
        TeardownInternal();
        var buffer = RunManager.Instance?.RunLocationTargetedBuffer;
        if (buffer == null) return;
        _buffer = buffer;
        buffer.RegisterMessageHandler<BorrowRequestMessage>(OnBorrowRequest);
        buffer.RegisterMessageHandler<RepayMessage>(OnRepay);
        MainFile.Logger.Info("[TeamFinNetHub] registered");
    }

    public static void OnRunEnd() => TeardownInternal();

    private static void TeardownInternal()
    {
        if (_buffer == null) return;
        _buffer.UnregisterMessageHandler<BorrowRequestMessage>(OnBorrowRequest);
        _buffer.UnregisterMessageHandler<RepayMessage>(OnRepay);
        _buffer = null;
    }

    // --- Borrow: two-stage flow ---

    public static void BeginBorrow(Player borrower, Player creditor, int amount)
    {
        // 1. Broadcast kickoff to everyone else.
        var svc = RunManager.Instance?.NetService;
        var buf = RunManager.Instance?.RunLocationTargetedBuffer;
        if (svc == null || buf == null) return;

        var msg = new BorrowRequestMessage
        {
            borrowerNetId = borrower.NetId,
            creditorNetId = creditor.NetId,
            amount = amount,
            Location = buf.CurrentLocation,
        };
        svc.SendMessage(msg);

        // 2. Run the flow locally too (broadcasts don't self-loop).
        TaskHelper.RunSafely(RunBorrowFlow(borrower, creditor, amount));
    }

    private static void OnBorrowRequest(BorrowRequestMessage msg, ulong senderId)
    {
        var runState = RunManager.Instance?.DebugOnlyGetState();
        if (runState == null) return;
        var borrower = runState.Players.FirstOrDefault(p => p.NetId == msg.borrowerNetId);
        var creditor = runState.Players.FirstOrDefault(p => p.NetId == msg.creditorNetId);
        if (borrower == null || creditor == null) return;
        // No early auto-refuse — let the popup show with options disabled per the conditions.
        TaskHelper.RunSafely(RunBorrowFlow(borrower, creditor, msg.amount));
    }

    private static async Task RunBorrowFlow(Player borrower, Player creditor, int amount)
    {
        var synchronizer = RunManager.Instance?.PlayerChoiceSynchronizer;
        if (synchronizer == null) return;

        var choiceId = synchronizer.ReserveChoiceId(creditor);
        MainFile.Logger.Info(
            $"[TeamFinNetHub] RunBorrowFlow borrower={borrower.NetId} creditor={creditor.NetId} " +
            $"amount={amount} choiceId={choiceId}");

        PlayerChoiceResult result;
        if (LocalContext.IsMe(creditor))
        {
            // Local creditor: show popup, await user choice.
            var (localOption, localSlot) = await LoanOptionsPopup.ShowAsync(borrower, creditor, amount);
            result = PlayerChoiceResult.FromIndexes(new List<int> { (int)localOption, localSlot });
            synchronizer.SyncLocalChoice(creditor, choiceId, result);
        }
        else
        {
            // Remote: wait for creditor's decision.
            result = await synchronizer.WaitForRemoteChoice(creditor, choiceId);
        }

        var indexes = result.AsIndexes() ?? new List<int> { (int)LoanOption.Refuse, -1 };
        var chosen = (LoanOption)indexes[0];
        var stolenSlot = indexes.Count > 1 ? indexes[1] : -1;

        string stolenRelicId = "";
        if (chosen == LoanOption.StealRelic && stolenSlot >= 0 && stolenSlot < borrower.Relics.Count)
        {
            stolenRelicId = borrower.Relics[stolenSlot].Id.Entry;
        }

        await DebtService.ApplyBorrow(creditor, borrower, amount, chosen, stolenRelicId);
    }

    // --- Repay: single broadcast ---

    public static void BeginRepay(Player debtor, Player creditor, int amount)
    {
        var svc = RunManager.Instance?.NetService;
        var buf = RunManager.Instance?.RunLocationTargetedBuffer;
        if (svc == null || buf == null) return;

        var msg = new RepayMessage
        {
            debtorNetId = debtor.NetId,
            creditorNetId = creditor.NetId,
            amount = amount,
            Location = buf.CurrentLocation,
        };
        svc.SendMessage(msg);
        TaskHelper.RunSafely(DebtService.ApplyRepay(debtor, creditor, amount));
    }

    private static void OnRepay(RepayMessage msg, ulong senderId)
    {
        var runState = RunManager.Instance?.DebugOnlyGetState();
        if (runState == null) return;
        var debtor = runState.Players.FirstOrDefault(p => p.NetId == msg.debtorNetId);
        var creditor = runState.Players.FirstOrDefault(p => p.NetId == msg.creditorNetId);
        if (debtor == null || creditor == null) return;

        TaskHelper.RunSafely(DebtService.ApplyRepay(debtor, creditor, msg.amount));
    }
}
