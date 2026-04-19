using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace TeamFin.TeamFinCode.Relics;

// 欠条 — borrower-held. Amount grows 5%/room (min 1, ceil). Expires when paid off.
// Follows BoneTea/MawBank pattern: IsUsedUp drives Status = Disabled (built-in gray-out).
[Pool(typeof(SharedRelicPool))]
public sealed class NoteRelic : TeamFinRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    public override bool IsAllowed(IRunState runState) => false;
    public override bool IsStackable => true;

    private int _amount;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        new[] { new DynamicVar("amount", _amount) };

    [SavedProperty] public string TeamFin_CreditorNetId { get; set; } = "0";

    [SavedProperty]
    public int TeamFin_Amount
    {
        get => _amount;
        set
        {
            AssertMutable();
            _amount = System.Math.Max(0, value);
            if (DynamicVars.TryGetValue("amount", out var v)) v.BaseValue = _amount;
            InvokeDisplayAmountChanged();
            base.Status = IsUsedUp ? RelicStatus.Disabled : RelicStatus.Normal;
        }
    }

    public override bool IsUsedUp => _amount <= 0;
    public override bool ShowCounter => !IsUsedUp;
    public override int DisplayAmount => _amount;

    public ulong CreditorNetId =>
        ulong.TryParse(TeamFin_CreditorNetId, out var v) ? v : 0UL;

    public Player? Creditor =>
        Owner?.RunState.Players.FirstOrDefault(p => p.NetId == CreditorNetId);

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (IsUsedUp) return Task.CompletedTask;

        var delta = System.Math.Max(1, (int)System.Math.Ceiling(_amount * 0.05m));
        TeamFin_Amount = _amount + delta;

        MainFile.Logger.Info(
            $"[NoteRelic] borrower={Owner?.NetId} creditor={CreditorNetId} +{delta} -> {_amount}");

        return Task.CompletedTask;
    }
}
