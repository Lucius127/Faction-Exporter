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
    private void DrawIconSelectorGrid(
        Rect rect,
        IReadOnlyList<IconChoice> icons,
        float visibleYMin,
        float visibleYMax,
        string emptyMessage)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(6f);
        if (icons.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(inner, emptyMessage);
            GUI.color = Color.white;
            return;
        }

        int iconsPerRow = Mathf.FloorToInt(inner.width / (IconSize + IconPadding));
        if (iconsPerRow < 1)
        {
            iconsPerRow = 1;
        }

        for (int i = 0; i < icons.Count; i++)
        {
            IconChoice icon = icons[i];
            int row = i / iconsPerRow;
            int col = i % iconsPerRow;
            float x = inner.x + col * (IconSize + IconPadding);
            float y = inner.y + row * (IconSize + IconPadding);
            Rect iconRect = new Rect(x + 5f, y + 5f, IconSize, IconSize);

            if (iconRect.yMax < visibleYMin || iconRect.yMin > visibleYMax)
            {
                continue;
            }

            Widgets.DrawOptionBackground(
                iconRect,
                string.Equals(draft.factionIconPath, icon.Path, StringComparison.OrdinalIgnoreCase));
            Texture2D iconTex = FactionIconTexture(icon.Path);
            if (iconTex != null)
            {
                GUI.color = DraftFactionIconColor();
                Widgets.DrawTextureFitted(iconRect.ContractedBy(4f), iconTex, 1f);
                GUI.color = Color.white;
            }

            if (Widgets.ButtonInvisible(iconRect, true))
            {
                draft.factionIconPath = icon.Path;
            }
            TooltipHandler.TipRegion(iconRect, icon.Tooltip);
        }
    }

    private static float IconSelectorGridHeight(float width, int iconCount)
    {
        float innerWidth = Math.Max(IconSize, width - 12f);
        int iconsPerRow = Math.Max(1, Mathf.FloorToInt(innerWidth / (IconSize + IconPadding)));
        int rowCount = Math.Max(1, Mathf.CeilToInt((float)iconCount / iconsPerRow));
        return Math.Max(48f, rowCount * (IconSize + IconPadding) + 12f);
    }
}
