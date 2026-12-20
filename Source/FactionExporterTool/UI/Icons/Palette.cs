using System;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private int selectedApparelColor;
    private const string ApparelPaletteNote = "Each clothing or armor item draws its own color from this palette. Only items that support tinting are recolored.";

    private int ApparelColorCount => draft.apparelColor.HasValue ? 1 + draft.alternateApparelColors.Count : 0;

    private float ApparelPaletteHeight(float width)
    {
        if (!draft.useApparelColors || ApparelColorCount == 0) return 34f;
        int columns = Math.Max(1, (int)(width / 38f));
        return 34f + WrappedTextHeight(ApparelPaletteNote, width) + 8f
            + ((ApparelColorCount + columns - 1) / columns) * 38f + 34f + 174f;
    }

    private void DrawApparelPalette(float width, ref float y)
    {
        bool enabled = draft.useApparelColors && ApparelColorCount > 0;
        bool before = enabled;
        Widgets.CheckboxLabeled(new Rect(0f, y, width, 28f), "Clothing color palette", ref enabled);
        y += 34f;
        if (enabled != before)
        {
            draft.useApparelColors = enabled;
            if (enabled && !draft.apparelColor.HasValue) draft.apparelColor = DraftFactionIconColor();
            InvalidateValidation();
        }
        if (!enabled) return;
        DrawBehaviorHelp(width, ref y, ApparelPaletteNote);
        selectedApparelColor = Mathf.Clamp(selectedApparelColor, 0, ApparelColorCount - 1);
        int columns = Math.Max(1, (int)(width / 38f));
        for (int i = 0; i < ApparelColorCount; i++)
        {
            Color color = i == 0 ? draft.apparelColor.Value : draft.alternateApparelColors[i - 1];
            Rect swatch = new Rect((i % columns) * 38f, y + (i / columns) * 38f, 32f, 32f);
            Widgets.DrawBoxSolid(swatch, color);
            Widgets.DrawBox(swatch, selectedApparelColor == i ? 3 : 1);
            TooltipHandler.TipRegion(swatch, "#" + ColorUtility.ToHtmlStringRGB(color));
            if (Widgets.ButtonInvisible(swatch)) selectedApparelColor = i;
        }
        y += ((ApparelColorCount + columns - 1) / columns) * 38f;
        if (Widgets.ButtonText(new Rect(0f, y, 120f, 28f), "Add color"))
        {
            draft.alternateApparelColors.Add(Color.white);
            selectedApparelColor = ApparelColorCount - 1;
            InvalidateValidation();
        }
        if (Widgets.ButtonText(new Rect(128f, y, 120f, 28f), "Remove color"))
        {
            if (selectedApparelColor > 0) draft.alternateApparelColors.RemoveAt(selectedApparelColor - 1);
            else if (draft.alternateApparelColors.Count > 0)
            {
                draft.apparelColor = draft.alternateApparelColors[0];
                draft.alternateApparelColors.RemoveAt(0);
            }
            else draft.apparelColor = null;
            selectedApparelColor = Math.Max(0, selectedApparelColor - 1);
            InvalidateValidation();
        }
        y += 34f;
        if (ApparelColorCount == 0) return;
        Color selected = selectedApparelColor == 0 ? draft.apparelColor.Value : draft.alternateApparelColors[selectedApparelColor - 1];
        Color previous = selected;
        DrawIconColorPicker(width, ref y, ref selected, apparel: true);
        if (ColorsClose(previous, selected)) return;
        if (selectedApparelColor == 0) draft.apparelColor = selected;
        else draft.alternateApparelColors[selectedApparelColor - 1] = selected;
        InvalidateValidation();
    }
}
