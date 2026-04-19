using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using TeamFin.TeamFinCode.Config;

namespace TeamFin.TeamFinCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "TeamFin";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } =
        new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        Logger.Info("=== TeamFin v0.0.0 initializing ===");

        ModConfigRegistry.Register(ModId, new TeamFinConfig());

        var harmony = new Harmony(ModId);
        harmony.PatchAll();

        Logger.Info("=== TeamFin ready ===");
    }
}
