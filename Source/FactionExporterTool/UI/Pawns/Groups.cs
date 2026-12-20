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
    private void DrawPawnGroupEditor(float width, ref float y, PawnGroupMakerDraft group)
    {
        float rowHeight = PawnGroupEditorHeight(width, group) - 8f;
        Rect row = new Rect(0f, y, width, rowHeight);
        Widgets.DrawMenuSection(row);
        Rect inner = row.ContractedBy(8f);
        float localY = inner.y;

        if (Widgets.ButtonText(new Rect(inner.x, localY, 180f, 28f), GroupKindLabel(group.kindDefName), true, true, true))
        {
            ShowReplaceDefMenu<PawnGroupKindDef>(defName => group.kindDefName = defName, "Choose pawn group kind", "No pawn group types available");
        }

        Widgets.Label(new Rect(inner.x + 190f, localY + 4f, 78f, 24f), "Common");
        Widgets.TextFieldNumeric(new Rect(inner.x + 260f, localY, 72f, 28f), ref group.commonality, ref group.commonalityBuffer, 0f, 9999f);
        Widgets.Label(new Rect(inner.x + 344f, localY + 4f, 72f, 24f), "Max pts");
        Widgets.TextFieldNumeric(new Rect(inner.x + 404f, localY, 90f, 28f), ref group.maxTotalPoints, ref group.maxTotalPointsBuffer, 0f, 9999999f);
        localY += 36f;

        DrawWeightedPawnKindEditor(inner.x, inner.width, ref localY, "Pawns", group.options, PawnKindPickerRole.Options);
        DrawWeightedPawnKindEditor(inner.x, inner.width, ref localY, "Traders", group.traders, PawnKindPickerRole.Traders);
        DrawWeightedPawnKindEditor(inner.x, inner.width, ref localY, "Carriers", group.carriers, PawnKindPickerRole.Carriers);
        DrawWeightedPawnKindEditor(inner.x, inner.width, ref localY, "Guards", group.guards, PawnKindPickerRole.Guards);

        y += rowHeight + 8f;
    }

    private void DrawWeightedPawnKindEditor(float x, float width, ref float y, string title, List<WeightedDefDraft> values, PawnKindPickerRole role)
    {
        Widgets.Label(new Rect(x, y, 120f, 28f), title);
        if (Widgets.ButtonText(new Rect(x + 126f, y, 80f, 28f), "Add", true, false, true))
        {
            ShowAddWeightedPawnKindMenu(values, role);
        }
        y += 32f;

        if (values.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(x + 16f, y, width - 16f, 24f), "none");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < values.Count; i++)
        {
            WeightedDefDraft entry = values[i];
            Rect row = new Rect(x + 12f, y, width - 12f, 28f);
            Widgets.DrawHighlightIfMouseover(row);

            float removeWidth = 76f;
            float weightWidth = 80f;
            float weightLabelWidth = 52f;
            float buttonWidth = Math.Max(150f, row.width - removeWidth - weightWidth - weightLabelWidth - 26f);
            if (Widgets.ButtonText(new Rect(row.x, row.y, buttonWidth, row.height), PawnKindLabel(entry.defName), true, true, true))
            {
                ShowReplaceWeightedPawnKindMenu(entry, role);
            }

            Widgets.Label(new Rect(row.x + buttonWidth + 8f, row.y + 4f, weightLabelWidth, 24f), "Weight");
            Widgets.TextFieldNumeric(new Rect(row.x + buttonWidth + weightLabelWidth + 8f, row.y, weightWidth, row.height), ref entry.weight, ref entry.weightBuffer, 0f, 9999f);
            if (Widgets.ButtonText(new Rect(row.xMax - removeWidth, row.y, removeWidth, row.height), "Remove", true, false, true))
            {
                values.RemoveAt(i);
                i--;
            }
            y += 32f;
        }

        y += 4f;
    }

    private static float PawnGroupEditorHeight(float width, PawnGroupMakerDraft group)
    {
        return 36f
            + WeightedPawnKindEditorHeight(group.options)
            + WeightedPawnKindEditorHeight(group.traders)
            + WeightedPawnKindEditorHeight(group.carriers)
            + WeightedPawnKindEditorHeight(group.guards)
            + 24f;
    }

    private static float WeightedPawnKindEditorHeight(List<WeightedDefDraft> values)
    {
        return 32f + Math.Max(1, values?.Count ?? 0) * 32f + 4f;
    }

}
