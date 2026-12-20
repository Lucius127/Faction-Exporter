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
    private void DrawXenotypeEditor(Rect rect)
    {
        if (!ModsConfig.BiotechActive)
        {
            Widgets.Label(rect, "Enable Biotech to choose xenotypes.");
            return;
        }
        float viewHeight = Math.Max(260f + draft.xenotypeChances.Count * 38f, rect.height);
        Rect viewRect = new Rect(0f, 0f, rect.width - 16f, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        float total = draft.XenotypeTotalChance;
        bool validChances = draft.xenotypeChances.All(entry => IsFiniteNonNegative(entry.chance));
        GUI.color = !validChances || Mathf.Abs(total - 1f) > 0.0001f ? new Color(1f, 0.72f, 0.45f) : Color.gray;
        Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Must add up to 100%");
        GUI.color = Color.white;
        y += 32f;

        if (Widgets.ButtonText(new Rect(0f, y, 150f, 28f), "Add xenotype", true, false, true))
        {
            ShowAddXenotypeMenu();
        }
        Rect balanceRect = new Rect(160f, y, 150f, 28f);
        if (Widgets.ButtonText(balanceRect, "Balance to 100%", true, false, draft.xenotypeChances.Count > 0))
        {
            draft.NormalizeXenotypeChances();
            InvalidateValidation();
        }
        TooltipHandler.TipRegion(balanceRect, "Adjusts the chances to total 100%.");
        y += 38f;

        if (draft.xenotypeChances.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "No xenotypes selected yet.");
            GUI.color = Color.white;
            y += 30f;
        }

        for (int i = 0; i < draft.xenotypeChances.Count; i++)
        {
            XenotypeChanceDraft entry = draft.xenotypeChances[i];
            Rect row = new Rect(0f, y, viewRect.width, 30f);
            Widgets.DrawHighlightIfMouseover(row);

            if (Widgets.ButtonText(new Rect(row.x, row.y, 230f, row.height), XenotypeLabel(entry.xenotypeDefName), true, true, true))
            {
                ShowXenotypeMenu(entry);
            }

            Widgets.Label(new Rect(row.x + 240f, row.y + 4f, 60f, 24f), "Chance");
            int previousPercent = Mathf.RoundToInt(entry.chance * 100f);
            int chancePercent = previousPercent;
            Widgets.TextFieldNumeric(new Rect(row.x + 302f, row.y, 80f, row.height), ref chancePercent, ref entry.chanceBuffer, 0, 100);
            if (chancePercent != previousPercent)
            {
                entry.chance = chancePercent / 100f;
                InvalidateValidation();
            }
            Widgets.Label(new Rect(row.x + 390f, row.y + 4f, 24f, 24f), "%");

            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                draft.xenotypeChances.RemoveAt(i);
                InvalidateValidation();
                i--;
            }

            y += 38f;
        }

        y += 8f;
        DrawXenotypeTotal(viewRect.width, ref y);
        Widgets.EndScrollView();
    }

    private void DrawXenotypeTotal(float width, ref float y)
    {
        float total = draft.XenotypeTotalChance;
        bool validChances = draft.xenotypeChances.All(entry => IsFiniteNonNegative(entry.chance));
        GUI.color = !validChances || Mathf.Abs(total - 1f) > 0.0001f ? new Color(1f, 0.72f, 0.45f) : new Color(0.55f, 0.9f, 0.55f);
        Widgets.Label(new Rect(0f, y, width, 24f), "Current total: " + (validChances ? total.ToStringPercent() : "invalid"));
        GUI.color = Color.white;
        y += 28f;
    }

}
