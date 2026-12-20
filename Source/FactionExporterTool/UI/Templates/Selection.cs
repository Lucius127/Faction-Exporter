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
    private void DrawTemplatePresetList(Rect rect, List<FactionDef> templates)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);
        Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), "Loaded faction templates");

        Rect outRect = new Rect(inner.x, inner.y + 30f, inner.width, inner.height - 30f);
        Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, Math.Max(templates.Count * 58f, outRect.height));
        Widgets.BeginScrollView(outRect, ref templateListScroll, viewRect);

        float y = 0f;
        foreach (FactionDef preset in templates)
        {
            if (y + 52f < templateListScroll.y || y > templateListScroll.y + outRect.height)
            {
                y += 58f;
                continue;
            }
            Rect row = new Rect(0f, y, viewRect.width, 52f);
            if (preset == selectedPreset)
            {
                Widgets.DrawHighlightSelected(row);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(row);
            }

            DrawSingleLineLabel(new Rect(row.x + 6f, row.y + 5f, row.width - 12f, 22f), DisplayName(preset));
            GUI.color = Color.gray;
            DrawSingleLineLabel(new Rect(row.x + 6f, row.y + 28f, row.width - 12f, 20f), IsBlankTemplateChoice(preset) ? "Empty starting point" : SourceName(preset));
            TooltipHandler.TipRegion(row, preset.defName);
            GUI.color = Color.white;

            if (Widgets.ButtonInvisible(row, true))
            {
                selectedPreset = preset;
            }

            y += 58f;
        }

        Widgets.EndScrollView();
    }

    private void DrawPresetDetails(Rect rect, FactionDef preset, bool showCreateButton = true)
    {
        Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Math.Max(rect.height, PresetDetailsHeight(rect.width - 16f, preset, showCreateButton)));
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        if (preset == null)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "No faction templates are available.");
            GUI.color = Color.white;
            Widgets.EndScrollView();
            return;
        }

        FactionExportDraft preview = PristinePresetDraft(preset);
        DrawIconAndTitle(viewRect.width, ref y, preset);
        DrawField(viewRect.width, ref y, "Tech level", preview.techLevel.ToString());
        DrawField(viewRect.width, ref y, "Culture", CultureSummary(preview), 54f);
        DrawField(viewRect.width, ref y, "Xenotypes", XenotypeSummary(preview), 54f);
        DrawField(viewRect.width, ref y, "Pawn groups", PawnGroupSummary(preview), 54f);
        DrawField(viewRect.width, ref y, "Trade", TraderSummary(preview), 54f);
        DrawField(viewRect.width, ref y, "World", WorldGenSummary(preview), 44f);
        DrawField(viewRect.width, ref y, "Behavior", BehaviorSummary(preview));
        DrawField(viewRect.width, ref y, "Description", string.IsNullOrWhiteSpace(preview.description) ? "none" : preview.description, 90f);
        y += 10f;
        string actionLabel = draft == null ? "Create draft" : "Replace draft";
        if (showCreateButton && Widgets.ButtonText(new Rect(0f, y, 160f, 30f), actionLabel, true, false, true))
        {
            if (draft == null)
            {
                CreateDraftFromTemplate(preset);
            }
            else
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "Replace the current draft with a new draft based on " + DisplayName(preset) + "?",
                    delegate { CreateDraftFromTemplate(preset); },
                    destructive: true));
            }
        }

        Widgets.EndScrollView();
    }

    private void DrawPresetTab(Rect rect, List<FactionDef> templates)
    {
        Rect listRect = new Rect(rect.x, rect.y + 8f, LeftWidth, rect.height - 8f);
        Rect detailRect = new Rect(listRect.xMax + Gap, rect.y + 8f, rect.width - LeftWidth - Gap, rect.height - 8f);

        DrawTemplatePresetList(listRect, templates);
        Widgets.DrawMenuSection(detailRect);
        DrawPresetDetails(detailRect.ContractedBy(10f), selectedPreset);
    }
}
