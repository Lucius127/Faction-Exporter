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
    private void DrawDetailArea(Rect rect, List<FactionDef> templates)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(10f);
        if (draft != null)
        {
            DrawDraftArea(inner, templates);
        }
        else
        {
            DrawPresetDetails(inner, selectedPreset, showCreateButton: false);
        }
    }

    private void DrawDraftArea(Rect rect, List<FactionDef> templates)
    {
        DrawDraftSectionTabs(new Rect(rect.x, rect.y, rect.width, 32f));
        Rect bodyRect = new Rect(rect.x, rect.y + 32f, rect.width, rect.height - 32f);

        switch (draftSection)
        {
            case DraftSection.Presets:
                DrawPresetTab(bodyRect, templates);
                break;
            case DraftSection.Identity:
                DrawDraftIdentity(bodyRect);
                break;
            case DraftSection.Icon:
                DrawIconEditor(bodyRect);
                break;
            case DraftSection.Xenotypes:
                DrawXenotypeEditor(bodyRect);
                break;
            case DraftSection.Culture:
                DrawCultureEditor(bodyRect);
                break;
            case DraftSection.Behavior:
                DrawBehaviorEditor(bodyRect);
                break;
            case DraftSection.PawnKinds:
                DrawPawnKindsSummary(bodyRect);
                break;
            case DraftSection.Traders:
                DrawTraderRefs(bodyRect);
                break;
            case DraftSection.Export:
                DrawExportPreview(bodyRect);
                break;
        }
    }

    private void DrawDraftSectionTabs(Rect rect)
    {
        List<TabRecord> tabs = new List<TabRecord>
        {
            new TabRecord("Identity", () => SelectDraftSection(DraftSection.Identity), draftSection == DraftSection.Identity),
            new TabRecord("Icon", () => SelectDraftSection(DraftSection.Icon), draftSection == DraftSection.Icon),
            new TabRecord("Xenos", () => SelectDraftSection(DraftSection.Xenotypes), draftSection == DraftSection.Xenotypes),
            new TabRecord("Culture", () => SelectDraftSection(DraftSection.Culture), draftSection == DraftSection.Culture),
            new TabRecord("Pawns", () => SelectDraftSection(DraftSection.PawnKinds), draftSection == DraftSection.PawnKinds),
            new TabRecord("Behavior", () => SelectDraftSection(DraftSection.Behavior), draftSection == DraftSection.Behavior),
            new TabRecord("Trade", () => SelectDraftSection(DraftSection.Traders), draftSection == DraftSection.Traders)
        };
        tabs.Insert(0, new TabRecord("Presets", () => SelectDraftSection(DraftSection.Presets), draftSection == DraftSection.Presets));
        tabs.Add(new TabRecord("Export", () => SelectDraftSection(DraftSection.Export), draftSection == DraftSection.Export));
        TabDrawer.DrawTabs(rect, tabs, maxTabWidth: rect.width);
    }

    private void SelectDraftSection(DraftSection section)
    {
        if (draftSection == section)
        {
            return;
        }

        draftSection = section;
        InvalidateValidation();
        detailScroll = Vector2.zero;
    }
}
