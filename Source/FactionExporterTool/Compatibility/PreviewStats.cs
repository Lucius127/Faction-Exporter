using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal readonly struct MenuPreviewScope : IDisposable
{
    // Render integrations can query stats while building this display-only pawn's tree.
    // Keep the exception to the active preview operation, including its held gear.
    [ThreadStatic] private static Thing current;
    private readonly Thing previous;

    internal MenuPreviewScope(Thing thing)
    {
        previous = current;
        current = thing;
    }

    internal static bool Contains(Thing thing)
    {
        if (current == null || thing == null || Current.Game != null) return false;
        if (ReferenceEquals(current, thing)) return true;
        if (current is not Pawn pawn || thing.ParentHolder == null) return false;
        return ReferenceEquals(thing.ParentHolder, pawn.apparel) || ReferenceEquals(thing.ParentHolder, pawn.equipment);
    }

    public void Dispose() => current = previous;
}

[HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValue), new[] { typeof(Thing), typeof(bool), typeof(int) })]
internal static class PreviewStats
{
    [HarmonyPrefix]
    private static bool Prefix(StatWorker __instance, Thing thing, bool applyPostProcess, ref float __result)
    {
        if (!MenuPreviewScope.Contains(thing)) return true;
        // The Thing overload reads Find.TickManager even with caching disabled.
        // StatRequest retains native stat calculation without the game-tick cache.
        __result = __instance.GetValue(StatRequest.For(thing), applyPostProcess);
        return false;
    }
}
