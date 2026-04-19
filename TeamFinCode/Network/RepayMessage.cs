using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;

namespace TeamFin.TeamFinCode.Network;

public class RepayMessage : INetMessage, IPacketSerializable, IRunLocationTargetedMessage
{
    public ulong debtorNetId;
    public ulong creditorNetId;
    public int amount;

    public bool ShouldBroadcast => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;
    public RunLocation Location { get; set; }

    public void Serialize(PacketWriter writer)
    {
        writer.WriteULong(debtorNetId);
        writer.WriteULong(creditorNetId);
        writer.WriteInt(amount);
        writer.Write(Location);
    }

    public void Deserialize(PacketReader reader)
    {
        debtorNetId = reader.ReadULong();
        creditorNetId = reader.ReadULong();
        amount = reader.ReadInt();
        Location = reader.Read<RunLocation>();
    }
}
