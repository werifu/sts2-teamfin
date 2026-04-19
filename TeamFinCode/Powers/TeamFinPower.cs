using BaseLib.Abstracts;
using BaseLib.Extensions;
using TeamFin.TeamFinCode.Extensions;
using Godot;

namespace TeamFin.TeamFinCode.Powers;

public abstract class TeamFinPower : CustomPowerModel
{
    //Loads from TeamFin/images/powers/your_power.png
    public override string CustomPackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PowerImagePath();
    public override string CustomBigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigPowerImagePath();
}