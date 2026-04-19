using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace TeamFin.TeamFinCode.Relics;

// 血偿 — paired with a NoteRelic (same CreditorNetId).
// Per player turn start: borrower loses BleedAmount HP, creditor heals BleedAmount HP.
// IsUsedUp mirrors LinkedNote's state — when the note expires, so does this.
[Pool(typeof(SharedRelicPool))]
public sealed class BloodDebtRelic : TeamFinRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    public override bool IsAllowed(IRunState runState) => false;
    public override bool IsStackable => true;

    // No DynamicVars — description text is static (formula is fixed at "per 100 gold").
    // The DisplayAmount counter on the relic icon shows the actual current bleed value.

    [SavedProperty] public string TeamFin_CreditorNetId { get; set; } = "0";

    public ulong CreditorNetId =>
        ulong.TryParse(TeamFin_CreditorNetId, out var v) ? v : 0UL;

    public NoteRelic? LinkedNote =>
        Owner?.Relics
            .OfType<NoteRelic>()
            .FirstOrDefault(n => n.CreditorNetId == CreditorNetId);

    public int BleedAmount
    {
        get
        {
            var note = LinkedNote;
            if (note == null || note.IsUsedUp || note.TeamFin_Amount <= 0) return 0;
            return System.Math.Max(1, (int)System.Math.Ceiling(note.TeamFin_Amount / 100m));
        }
    }

    // Only "used up" once a paired note has actually expired. A null LinkedNote is the
    // pre-bind / preview state (tooltip in loan-options popup before the loan applies),
    // and we don't want hover to render it as "已失效" then.
    public override bool IsUsedUp => LinkedNote != null && LinkedNote.IsUsedUp;
    public override bool ShowCounter => !IsUsedUp && BleedAmount > 0;
    public override int DisplayAmount => BleedAmount;

    public Player? Creditor =>
        Owner?.RunState.Players.FirstOrDefault(p => p.NetId == CreditorNetId);

    // Refresh display when paired NoteRelic.Amount changes.
    public void RefreshBleedVar()
    {
        InvokeDisplayAmountChanged();
        base.Status = IsUsedUp ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext, CombatSide side, CombatState combatState)
    {
        if (IsUsedUp || Owner == null) return;
        if (side != CombatSide.Player) return;
        // Only fire on the borrower's own turn.
        if (Owner.Creature.IsDead || Owner.Creature.CombatState != combatState) return;

        var bleed = BleedAmount;
        if (bleed <= 0) return;

        var creditor = Creditor;
        if (creditor == null) return;

        MainFile.Logger.Info(
            $"[BloodDebtRelic] tick: borrower={Owner.NetId} creditor={CreditorNetId} bleed={bleed}");

        // SetCurrentHp is the public API for raw HP mutation (bypasses block).
        var newHp = System.Math.Max(0, Owner.Creature.CurrentHp - bleed);
        await CreatureCmd.SetCurrentHp(Owner.Creature, newHp);

        if (!creditor.Creature.IsDead)
            await CreatureCmd.Heal(creditor.Creature, bleed);

        Flash();
    }
}
