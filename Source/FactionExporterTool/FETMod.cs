using HarmonyLib;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class FactionExporterToolMod : Mod
{
    private const string HarmonyId = "lucius.factionexporter";

    public static FactionExporterToolMod Instance { get; private set; }

    public FactionExporterToolMod(ModContentPack content)
        : base(content)
    {
        Instance = this;
        Harmony harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(FactionExporterToolMod).Assembly);
        BigSmallPreview.Install(harmony);
    }

    public override string SettingsCategory()
    {
        return "Faction exporter tool";
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        FactionExporterWindow.DrawReadOnlyNotice(inRect);
    }
}
