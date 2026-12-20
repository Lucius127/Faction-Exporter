using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private void DrawDraftIdentity(Rect rect)
    {
        float descriptionHeight = DescriptionEditHeight(rect.width - 16f);
        float contentHeight = IdentityEditorHeight(descriptionHeight) + 8f + ApparelPaletteHeight(rect.width - 16f);
        Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Math.Max(rect.height, contentHeight));
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        bool enabled = GUI.enabled;
        GUI.enabled = enabled && !draft.IsExportUpdate;
        DrawTextEdit(viewRect.width, ref y, "Faction ID", ref draft.outputDefName);
        GUI.enabled = enabled;
        if (draft.IsExportUpdate)
            TooltipHandler.TipRegion(new Rect(0f, y - 34f, viewRect.width, 28f), "Create a copy to use a different faction ID.");
        DrawTextEdit(viewRect.width, ref y, "Faction name", ref draft.label);
        DrawDescriptionEdit(viewRect.width, ref y);
        y += 8f;
        DrawApparelPalette(viewRect.width, ref y);
        y += 8f;
        DrawIdentitySectionHeader(viewRect.width, ref y, "World generation");
        DrawTechLevelEdit(viewRect.width, ref y);
        DrawBoolEdit(viewRect.width, ref y, "Hidden", ref draft.hidden);
        DrawBoolEdit(viewRect.width, ref y, "Can appear as a random faction", ref draft.canMakeRandomly);
        DrawFloatEdit(viewRect.width, ref y, "Settlement weight", ref draft.settlementGenerationWeight, ref settlementWeightBuffer, 0f, 9999f);
        DrawIntEdit(viewRect.width, ref y, "Required at game start", ref draft.requiredCountAtGameStart, ref requiredCountBuffer, 0, 9999);
        TipIfPresent(new Rect(0f, y - 34f, viewRect.width, 28f), "Used when world generation has no chosen faction list.");
        DrawIntEdit(viewRect.width, ref y, "Starting count", ref draft.startingCountAtWorldCreation, ref startingCountBuffer, 0, 9999);
        TipIfPresent(new Rect(0f, y - 34f, viewRect.width, 28f), "Default number selected on the world-creation screen.");
        DrawIntEdit(viewRect.width, ref y, "Maximum factions", ref draft.maxConfigurableAtWorldCreation, ref maxConfigurableCountBuffer, -1, 9999);
        TipIfPresent(new Rect(0f, y - 34f, viewRect.width, 28f), "Set above 0 to make this faction selectable on the world-creation screen.");

        Widgets.EndScrollView();
    }

    private static float IdentityEditorHeight(float descriptionHeight)
    {
        return 34f + 34f + descriptionHeight + 8f + 28f + 34f + 30f * 2f + 34f * 4f + 18f;
    }

    private static void DrawIdentitySectionHeader(float width, ref float y, string label)
    {
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, 24f), label);
        GUI.color = Color.white;
        y += 28f;
    }

}
