using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;

namespace TeamFin.TeamFinCode.Network;

// Borrower (P1) → Creditor (P2): "I'd like to borrow X gold from you."
// The creditor receives this and pops up the LoanOptionsPopup.
public class BorrowRequestMessage : INetMessage, IPacketSerializable, IRunLocationTargetedMessage
{
    public ulong borrowerNetId;
    public ulong creditorNetId;
    public int amount;

    public bool ShouldBroadcast => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;
    public RunLocation Location { get; set; }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(borrowerNetId);
        writer.WriteULong(creditorNetId);
        writer.WriteInt(amount);
        writer.Write(Location);
    }

    public void Deserialize(PacketReader reader)
    {
        borrowerNetId = reader.ReadULong();
        creditorNetId = reader.ReadULong();
        amount = reader.ReadInt();
        Location = reader.Read<RunLocation>();
    }
}
