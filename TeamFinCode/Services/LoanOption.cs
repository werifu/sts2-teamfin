namespace TeamFin.TeamFinCode.Services;

// Which option the creditor chose in response to a borrow request.
public enum LoanOption
{
    // Option 1: add interest curse card to borrower's deck.
    Interest = 0,
    // Option 2: give borrower a Blood Debt relic alongside the IOU.
    BloodDebt = 1,
    // Option 3: randomly steal a relic from the borrower.
    StealRelic = 2,
    // Option 4: refuse; give borrower a Joker's Mask.
    Refuse = 3,
}
