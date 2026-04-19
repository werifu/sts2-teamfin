using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;

namespace TeamFin.TeamFinCode.Relics;

// 小丑面具 — granted to the borrower when a creditor refuses. Flavor-only.
[Pool(typeof(SharedRelicPool))]
public sealed class JokerMaskRelic : TeamFinRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    public override bool IsAllowed(IRunState runState) => false;
    public override bool IsStackable => true;
}
