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
    private void DrawIconEditor(Rect rect)
    {
        List<IconChoice> factionIcons = GetAvailableFactionIcons();
        List<IconChoice> ideologyIcons = GetAvailableIdeologyIcons();
        float viewWidth = rect.width - 16f;
        float factionGridHeight = IconSelectorGridHeight(viewWidth, factionIcons.Count);
        float ideologyGridHeight = IconSelectorGridHeight(viewWidth, ideologyIcons.Count);
        float contentHeight = 174f + 24f + factionGridHeight + 4f;
        if (ideologyIcons.Count > 0)
        {
            contentHeight += 8f + 24f + ideologyGridHeight;
        }

        Rect viewRect = new Rect(0f, 0f, viewWidth, Math.Max(rect.height, contentHeight));
        Widgets.BeginScrollView(rect, ref iconEditorScroll, viewRect);
        float y = 0f;

        Color iconColor = DraftFactionIconColor();

        Color oldColor = iconColor;
        DrawIconColorPicker(viewRect.width, ref y, ref iconColor);
        if (!ColorsClose(oldColor, iconColor))
        {
            SetDraftFactionIconColor(iconColor);
        }

        float visibleYMin = iconEditorScroll.y;
        float visibleYMax = visibleYMin + rect.height;

        DrawIconSelectorHeading(viewRect.width, ref y, "Faction icons");
        Rect factionGridRect = new Rect(0f, y, viewRect.width, factionGridHeight);
        DrawIconSelectorGrid(
            factionGridRect,
            factionIcons,
            visibleYMin,
            visibleYMax,
            "No faction icons available.");
        y += factionGridHeight;

        if (ideologyIcons.Count > 0)
        {
            y += 8f;
            DrawIconSelectorHeading(viewRect.width, ref y, "Ideology icons");
            Rect ideologyGridRect = new Rect(0f, y, viewRect.width, ideologyGridHeight);
            DrawIconSelectorGrid(
                ideologyGridRect,
                ideologyIcons,
                visibleYMin,
                visibleYMax,
                "No ideology icons available.");
        }
        Widgets.EndScrollView();
    }

    private static void DrawIconSelectorHeading(float width, ref float y, string label)
    {
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, 22f), label);
        GUI.color = Color.white;
        y += 24f;
    }
}
