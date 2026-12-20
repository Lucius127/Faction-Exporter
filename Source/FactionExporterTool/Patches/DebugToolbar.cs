using HarmonyLib;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

[StaticConstructorOnStartup]
[HarmonyPatch(typeof(DebugWindowsOpener), "DrawButtons")]
public static class Patch_DebugWindowsOpener_DrawButtons
{
    private static Texture2D cachedIcon;

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(WidgetRow ___widgetRow, ref float ___widgetRowFinalX)
    {
        if (___widgetRow == null)
        {
            return;
        }

        DrawFactionExporterButton(___widgetRow);
        ___widgetRowFinalX = ___widgetRow.FinalX;
    }

    private static void DrawFactionExporterButton(WidgetRow widgets)
    {
        cachedIcon ??= ContentFinder<Texture2D>.Get("UI/MainButton", false);
        if (cachedIcon == null)
        {
            if (widgets.ButtonText("Faction exporter tool", "Open faction exporter tool"))
            {
                OpenWindow();
            }
            return;
        }

        if (widgets.ButtonIcon(cachedIcon, "Open faction exporter tool", null, null, null, true, -1f))
        {
            OpenWindow();
        }
    }

    private static void OpenWindow()
    {
        WindowStack windowStack = Find.WindowStack;
        if (windowStack.IsOpen<FactionExporterWindow>())
        {
            windowStack.TryRemove(typeof(FactionExporterWindow), true);
            return;
        }

        windowStack.Add(new FactionExporterWindow());
    }
}
