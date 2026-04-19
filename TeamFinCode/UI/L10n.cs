using Godot;

namespace TeamFin.TeamFinCode.UI;

// Centralized UI strings. Reads `zhs` when the current locale starts with "zh", else `eng`.
// Avoids dual-language labels like "借钱 / Borrow" in the UI itself — each locale picks one.
internal static class L10n
{
    private static bool IsZh
    {
        get
        {
            try { return (TranslationServer.GetLocale() ?? "").StartsWith("zh"); }
            catch { return false; }
        }
    }

    public static string Borrow()         => IsZh ? "借钱"       : "Borrow";
    public static string Repay()          => IsZh ? "还钱"       : "Repay";
    public static string Ask()            => IsZh ? "寻求帮助"   : "Ask";
    public static string Cancel()         => IsZh ? "取消"       : "Cancel";

    public static string PickBorrowTarget() => IsZh ? "选择借钱对象" : "Pick a teammate";
    public static string PickRepayTarget()  => IsZh ? "选择还钱对象" : "Pick a creditor";

    public static string BorrowHowMuch(string name) =>
        IsZh ? $"向 {name} 借多少" : $"Borrow how much from {name}?";

    public static string RepayHowMuch(string name, int owed) =>
        IsZh ? $"还给 {name} 多少（当前欠 {owed}）"
             : $"Repay how much to {name}? (owe {owed})";

    public static string NoTeammates() => IsZh ? "没有可选的队友" : "No valid teammates.";

    // Creditor-side loan options popup. STS-style: short labels, mechanical effects.
    public static string BorrowerAsks(string name, int amount) =>
        IsZh ? $"{name} 向你借 {amount} 金币"
             : $"{name} requests {amount} Gold.";

    // Color [gold]X[/gold] highlights item/relic/card names so they stand apart from prose.
    // Each option spells out BOTH sides — what you (the creditor) get and what the borrower gets.
    // Coloring convention:
    //   [color=gold] — positive items (Deed = asset; generic stolen relic)
    //   [color=#EE82EE] (purple) — negative items for the borrower (IOU, Blood Debt,
    //   Interest Due, Joker's Mask). Matches game's curse-card outline tint.
    public static string OptInterest(int amount) =>
        IsZh ? $"[借出] 你失去{amount}金币，获得[color=gold]借据[/color]；对方获得{amount}金币，获得[color=#EE82EE]欠条[/color]，向其牌组加入一张[color=#EE82EE]交息[/color]"
             : $"[Lend] You lose {amount} Gold, gain [color=gold]Deed[/color]; they gain {amount} Gold, gain [color=#EE82EE]IOU[/color], add an [color=#EE82EE]Interest Due[/color] to their deck";

    public static string OptBloodDebt(int amount) =>
        IsZh ? $"[血偿] 你失去{amount}金币，获得[color=gold]借据[/color]；对方获得{amount}金币，获得[color=#EE82EE]欠条[/color]和[color=#EE82EE]血偿[/color]"
             : $"[Blood Pact] You lose {amount} Gold, gain [color=gold]Deed[/color]; they gain {amount} Gold, gain [color=#EE82EE]IOU[/color] and [color=#EE82EE]Blood Debt[/color]";

    public static string OptStealRelic(int amount) =>
        IsZh ? $"[抵押] 你失去{amount}金币，获得[color=gold]借据[/color]，夺走对方一件随机[color=gold]遗物[/color]；对方获得{amount}金币，获得[color=#EE82EE]欠条[/color]"
             : $"[Collateral] You lose {amount} Gold, gain [color=gold]Deed[/color], take a random [color=gold]relic[/color] from them; they gain {amount} Gold, gain [color=#EE82EE]IOU[/color]";

    public static string OptRefuse(string name) =>
        IsZh ? $"[拒绝] {name}获得[color=#EE82EE]小丑面具[/color]"
             : $"[Refuse] {name} gains [color=#EE82EE]Joker's Mask[/color]";

    public static string NotEnoughGoldHint(int yourGold, int needed) =>
        IsZh ? $"金币不足（需 {needed}）"
             : $"Not enough gold (need {needed})";

    public static string AmountTooLowHint(int min) =>
        IsZh ? $"金额需 ≥ {min}" : $"Amount must be ≥ {min}";
}
