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
    private void DrawExportPreview(Rect rect)
    {
        FactionValidationResult validation = CurrentValidation(FactionValidationScope.Full);
        float viewWidth = rect.width - 16f;
        Rect viewRect = new Rect(0f, 0f, viewWidth, Math.Max(rect.height, ExportPreviewHeight(viewWidth, validation)));
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        DrawValidation(viewRect.width, ref y, validation);
        y += 12f;

        DrawExportSectionHeader(viewRect.width, ref y, "Faction");
        DrawExportRow(viewRect.width, ref y, "Name", Blank(draft.label));
        DrawExportRow(viewRect.width, ref y, "Started from", StartedFromDisplayName());
        DrawExportIconRow(viewRect.width, ref y, "Icon", DraftFactionIconTexture(), DraftFactionIconColor());

        DrawExportSectionHeader(viewRect.width, ref y, "Behavior");
        DrawExportRow(viewRect.width, ref y, "Starting relation", FactionRelationModeLabel(draft.relationMode));
        DrawExportRow(viewRect.width, ref y, "Settlements", SettlementLocationLabel(draft.settlementLocation));
        DrawExportRow(viewRect.width, ref y, "Arrivals", ArrivalLocationLabel(draft.arrivalLocation));
        DrawExportRow(viewRect.width, ref y, "Neutral arrivals", ArrivalLocationLabel(draft.neutralArrivalLocation));
        DrawExportRow(viewRect.width, ref y, "Sieges", draft.canSiege ? "allowed" : "blocked");
        DrawExportRow(viewRect.width, ref y, "Staged attacks", draft.canStageAttacks ? "allowed" : "blocked");
        DrawExportRow(viewRect.width, ref y, "Raid pawns", RaidRosterSummary());
        DrawExportStringListRow(viewRect.width, ref y, "Blocked raid strategies", draft.disallowedRaidStrategyDefNames, RaidStrategyLabel);

        DrawExportSectionHeader(viewRect.width, ref y, "People");
        DrawExportRow(viewRect.width, ref y, "Xenotypes", ModsConfig.BiotechActive ? draft.xenotypeChances.Count + " selected" : "inactive");
        DrawExportRow(viewRect.width, ref y, "Pawn types", draft.roles.Count + " created");

        DrawExportSectionHeader(viewRect.width, ref y, "Culture");
        DrawExportStringListRow(viewRect.width, ref y, "Cultures", draft.allowedCultureDefNames, CultureExportLabel);
        if (ModsConfig.IdeologyActive)
        {
            DrawExportStringListRow(viewRect.width, ref y, "Required memes", draft.requiredMemeDefNames, MemeExportLabel);
            DrawExportStringListRow(viewRect.width, ref y, "Allowed memes", draft.allowedMemeDefNames, MemeExportLabel);
            if (!draft.UsesAllowedMemeFilter)
            {
                DrawExportStringListRow(viewRect.width, ref y, "Disallowed memes", draft.disallowedMemeDefNames, MemeExportLabel);
            }
            DrawExportStringListRow(viewRect.width, ref y, "Styles", draft.styleCategoryDefNames, StyleExportLabel);
        }
        else
        {
            DrawExportRow(viewRect.width, ref y, "Ideology", "inactive");
        }

        DrawExportSectionHeader(viewRect.width, ref y, "Trade");
        DrawExportRow(viewRect.width, ref y, "Settlement stock", StockCount(draft.baseTraderKindDefNames.Count, TraderStockSlot.SettlementStock));
        DrawExportRow(viewRect.width, ref y, "Caravan stock", StockCount(draft.caravanTraderKindDefNames.Count, TraderStockSlot.Caravans));
        DrawExportRow(viewRect.width, ref y, "Visitor stock", StockCount(draft.visitorTraderKindDefNames.Count, TraderStockSlot.Visitors));
        DrawExportRow(viewRect.width, ref y, "Orbital stock", StockCount(draft.orbitalTraderKindDefNames.Count, TraderStockSlot.Orbital));
        y += 14f;

        bool canExport = validation.CanExport;
        GUI.enabled = canExport;
        if (Widgets.ButtonText(new Rect(0f, y, 160f, 32f), draft.IsExportUpdate ? "Update faction" : "Export faction", true, false, true))
        {
            ExportDraft();
        }
        GUI.enabled = true;
        GUI.color = Color.gray;
        Widgets.Label(new Rect(170f, y + 5f, viewRect.width - 170f, 24f), canExport
            ? draft.IsExportUpdate ? "Updates this faction's existing mod." : "Creates this faction's own mod."
            : "Fix the issues above to export.");
        GUI.color = Color.white;
        y += 40f;

        if (!string.IsNullOrWhiteSpace(lastExportMessage))
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewRect.width, WrappedTextHeight(lastExportMessage, viewRect.width)), lastExportMessage);
            GUI.color = Color.white;
        }

        Widgets.EndScrollView();
    }

    private FactionValidationResult CurrentValidation(FactionValidationScope scope)
    {
        if (cachedValidation == null
            || !ReferenceEquals(validationDraft, draft)
            || cachedValidationScope != scope)
        {
            draft.EnsureGameplayDrafts();
            cachedValidation = FactionDraftValidator.Validate(draft, scope);
            validationDraft = draft;
            cachedValidationScope = scope;
        }
        return cachedValidation;
    }

    private void InvalidateValidation()
    {
        cachedValidation = null;
        validationDraft = null;
    }

    private Action<T> InvalidatingSelection<T>(Action<T> selectAction)
    {
        return value =>
        {
            InvalidateValidation();
            selectAction(value);
        };
    }

    private float ExportPreviewHeight(float width, FactionValidationResult validation)
    {
        float valueWidth = Math.Max(80f, width - 130f);
        float height = ValidationHeight(width, validation) + 12f;
        height += ExportSectionHeaderHeight() + ExportRowHeight(Blank(draft?.label), valueWidth) + ExportRowHeight(StartedFromDisplayName(), valueWidth) + 46f;
        height += ExportSectionHeaderHeight()
            + ExportRowHeight(FactionRelationModeLabel(draft?.relationMode ?? FactionRelationMode.Unspecified), valueWidth)
            + ExportRowHeight(SettlementLocationLabel(draft.settlementLocation), valueWidth)
            + ExportRowHeight(ArrivalLocationLabel(draft.arrivalLocation), valueWidth)
            + ExportRowHeight(ArrivalLocationLabel(draft.neutralArrivalLocation), valueWidth)
            + ExportRowHeight("allowed", valueWidth) * 2f
            + ExportRowHeight(RaidRosterSummary(), valueWidth)
            + ExportRowHeight(ExportStringListText(draft?.disallowedRaidStrategyDefNames, RaidStrategyLabel), valueWidth);
        height += ExportSectionHeaderHeight() + ExportRowHeight("selected", valueWidth) + ExportRowHeight("created", valueWidth);
        height += ExportSectionHeaderHeight();
        height += ExportRowHeight(ExportStringListText(draft?.allowedCultureDefNames, CultureExportLabel), valueWidth);
        if (ModsConfig.IdeologyActive)
        {
            height += ExportRowHeight(ExportStringListText(draft?.requiredMemeDefNames, MemeExportLabel), valueWidth);
            height += ExportRowHeight(ExportStringListText(draft?.allowedMemeDefNames, MemeExportLabel), valueWidth);
            if (draft?.UsesAllowedMemeFilter != true)
            {
                height += ExportRowHeight(ExportStringListText(draft?.disallowedMemeDefNames, MemeExportLabel), valueWidth);
            }
            height += ExportRowHeight(ExportStringListText(draft?.styleCategoryDefNames, StyleExportLabel), valueWidth);
        }
        else
        {
            height += ExportRowHeight("inactive", valueWidth);
        }
        height += ExportSectionHeaderHeight() + ExportRowHeight("0", valueWidth) * 3f + 70f;
        if (!string.IsNullOrWhiteSpace(lastExportMessage))
        {
            height += WrappedTextHeight(lastExportMessage, width) + 8f;
        }
        return height;
    }

    private static float ExportSectionHeaderHeight()
    {
        return 34f;
    }

    private static float ExportRowHeight(string value, float valueWidth)
    {
        return Math.Max(24f, WrappedTextHeight(value, valueWidth)) + 4f;
    }

    private static void DrawExportSectionHeader(float width, ref float y, string label)
    {
        y += 6f;
        Text.Font = GameFont.Small;
        GUI.color = new Color(0.75f, 0.82f, 0.86f);
        Widgets.Label(new Rect(0f, y, width, 24f), label);
        GUI.color = Color.white;
        y += 28f;
    }

    private static void DrawExportRow(float width, ref float y, string label, string value)
    {
        DrawField(width, ref y, label, value);
    }

    private static void DrawExportIconRow(float width, ref float y, string label, Texture2D icon, Color color)
    {
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y + 8f, 120f, 28f), label);
        GUI.color = Color.white;

        Rect iconRect = new Rect(130f, y, 38f, 38f);
        Widgets.DrawMenuSection(iconRect);
        if (icon != null)
        {
            GUI.color = color;
            Widgets.DrawTextureFitted(iconRect.ContractedBy(5f), icon, 1f);
            GUI.color = Color.white;
        }
        else
        {
            Widgets.DrawBoxSolid(iconRect.ContractedBy(5f), color);
        }
        GUI.color = Color.gray;
        Widgets.Label(new Rect(iconRect.xMax + 10f, y + 8f, width - iconRect.xMax - 10f, 24f), "selected");
        GUI.color = Color.white;
        y += 46f;
    }

    private static void DrawExportStringListRow(float width, ref float y, string label, List<string> values, Func<string, string> formatter)
    {
        DrawExportRow(width, ref y, label, ExportStringListText(values, formatter));
    }

    private static string ExportStringListText(List<string> values, Func<string, string> formatter)
    {
        if (values == null || values.Count == 0)
        {
            return "none";
        }

        return string.Join(", ", values.Select(formatter));
    }

}
