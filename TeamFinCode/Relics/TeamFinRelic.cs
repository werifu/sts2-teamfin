using BaseLib.Abstracts;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using TeamFin.TeamFinCode.Extensions;

namespace TeamFin.TeamFinCode.Relics;

// Base class for all TeamFin relics. Provides image paths and an "expired" tooltip override.
public abstract class TeamFinRelic : CustomRelicModel
{
    public override string PackedIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath =>
        $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();

    // Overridden by NoteRelic/DeedRelic/BloodDebt when they enter expired state.
    public virtual bool IsExpired => false;

    // Shown on hover when the relic is in expired state.
    // Subclasses that expire (Note/Deed/Blood) override IsExpired to reflect state.
    public virtual LocString ExpiredDescription =>
        new("static_hover_tips", "TEAMFIN_EXPIRED.description");
}
