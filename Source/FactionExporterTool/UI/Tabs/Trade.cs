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
    private void DrawTraderRefs(Rect rect)
    {
        float viewWidth = rect.width - 16f;
        FactionValidationResult tradeValidation = new FactionValidationResult(CurrentValidation(FactionValidationScope.Full).Issues
            .Where(issue => issue.Area == FactionValidationArea.Trade));
        float viewHeight = Math.Max(TraderEditorHeight(viewWidth) + ValidationHeight(viewWidth, tradeValidation) - 26f, rect.height);
        Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        DrawValidation(viewWidth, ref y, tradeValidation, showStatus: false);

        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Choose what the faction sells and who travels with its caravans.");
        GUI.color = Color.white;
        y += 32f;

        DrawDefNameListEditor(viewRect.width, ref y, "Settlement stock", draft.baseTraderKindDefNames, TraderKindLabel, () => ShowAddTraderMenu(draft.baseTraderKindDefNames, TraderStockSlot.SettlementStock), TraderKindTooltipText, "No presets selected");
        DrawCustomStock(viewRect.width, ref y, TraderStockSlot.SettlementStock);
        y += 8f;
        DrawDefNameListEditor(viewRect.width, ref y, "Caravan stock", draft.caravanTraderKindDefNames, TraderKindLabel, () => ShowAddTraderMenu(draft.caravanTraderKindDefNames, TraderStockSlot.Caravans), TraderKindTooltipText, "No presets selected");
        DrawCustomStock(viewRect.width, ref y, TraderStockSlot.Caravans);
        y += 8f;
        DrawDefNameListEditor(viewRect.width, ref y, "Visitor stock", draft.visitorTraderKindDefNames, TraderKindLabel, () => ShowAddTraderMenu(draft.visitorTraderKindDefNames, TraderStockSlot.Visitors), TraderKindTooltipText, "No presets selected");
        DrawCustomStock(viewRect.width, ref y, TraderStockSlot.Visitors);
        y += 8f;
        DrawDefNameListEditor(viewRect.width, ref y, "Orbital stock", draft.orbitalTraderKindDefNames, TraderKindLabel, () => ShowAddTraderMenu(draft.orbitalTraderKindDefNames, TraderStockSlot.Orbital), TraderKindTooltipText, "No presets selected");
        DrawCustomStock(viewRect.width, ref y, TraderStockSlot.Orbital);
        y += 12f;
        DrawCaravanPawnSummary(viewRect.width, ref y);

        Widgets.EndScrollView();
    }

    private float TraderEditorHeight(float width)
    {
        return 32f
            + DefNameListHeight(draft.baseTraderKindDefNames) + 8f
            + DefNameListHeight(draft.caravanTraderKindDefNames) + 8f
            + DefNameListHeight(draft.visitorTraderKindDefNames) + 8f
            + DefNameListHeight(draft.orbitalTraderKindDefNames) + 12f
            + draft.customTraderStocks.Count * 34f
            + CaravanPawnSummaryHeight(width);
    }

    private void DrawCaravanPawnSummary(float width, ref float y)
    {
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(0f, y, width, 28f), "Caravan pawns");
        y += 28f;

        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, 24f), "Choose caravan guards and pack animals. Empty lists use automatic choices.");
        GUI.color = Color.white;
        y += 28f;

        if (!draft.HasCaravanStock)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(16f, y, width - 16f, 24f), "No caravan stock selected");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        DrawField(width, ref y, "Trader", "Faction trader");
        DrawCaravanGuardEditor(width, ref y);
        y += 8f;
        DrawCaravanAnimalGuardEditor(width, ref y);
        y += 8f;
        DrawCaravanCarrierEditor(width, ref y);
    }

    private float CaravanPawnSummaryHeight(float rectWidth)
    {
        float width = Math.Max(200f, rectWidth);
        float valueWidth = Math.Max(80f, width - 130f);
        if (!draft.HasCaravanStock)
        {
            return 86f;
        }

        return 56f
            + FieldTotalHeight("Faction trader", valueWidth)
            + CaravanOverrideListHeight(draft.caravanGuardRoleIds)
            + 8f
            + CaravanOverrideListHeight(draft.caravanAnimalGuardPawnKindDefNames)
            + 8f
            + CaravanOverrideListHeight(draft.caravanCarrierPawnKindDefNames);
    }

    private void DrawCaravanGuardEditor(float width, ref float y)
    {
        DrawCaravanOverrideList(
            width,
            ref y,
            "Guards",
            draft.caravanGuardRoleIds,
            ShowAddCaravanGuardMenu,
            CaravanGuardRoleLabel,
            "Automatic: combat pawn types");
    }

    private void DrawCaravanCarrierEditor(float width, ref float y)
    {
        DrawCaravanOverrideList(
            width,
            ref y,
            "Pack animals",
            draft.caravanCarrierPawnKindDefNames,
            ShowAddCaravanCarrierMenu,
            PawnKindShortLabel,
            "Automatic: template pack animals");
    }

    private void DrawCaravanAnimalGuardEditor(float width, ref float y)
    {
        DrawCaravanOverrideList(
            width,
            ref y,
            "Animal guards",
            draft.caravanAnimalGuardPawnKindDefNames,
            ShowAddCaravanAnimalGuardMenu,
            PawnKindShortLabel,
            "Automatic: none");
    }

    private void DrawCaravanOverrideList(float width, ref float y, string title, List<string> values, Action addAction, Func<string, string> labelFunc, string automaticLabel)
    {
        Widgets.Label(new Rect(0f, y, width - 130f, 28f), title);
        if (Widgets.ButtonText(new Rect(width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            addAction();
        }
        y += 34f;

        if (values == null || values.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(16f, y, width - 16f, 24f), automaticLabel);
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < values.Count; i++)
        {
            Rect row = new Rect(12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f), labelFunc(values[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                values.RemoveAt(i);
                InvalidateValidation();
                i--;
            }
            y += 30f;
        }
    }

    private static float CaravanOverrideListHeight(List<string> values)
    {
        return 34f + Math.Max(1, values?.Count ?? 0) * 30f;
    }

    private void ShowAddCaravanGuardMenu()
    {
        HashSet<string> selected = new HashSet<string>(draft.caravanGuardRoleIds.Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
        List<FloatMenuOption> options = (draft.roles ?? new List<FactionPawnRoleDraft>())
            .Where(role => !string.IsNullOrWhiteSpace(role.id)
                && FactionTechPreset.IsCombatPawnType(role.pawnType)
                && !selected.Contains(role.id))
            .Select(role => new FloatMenuOption(CaravanGuardRoleLabel(role.id), delegate
            {
                InvalidateValidation();
                draft.caravanGuardRoleIds.Add(role.id);
            }))
            .ToList();
        if (options.Count == 0)
        {
            options.Add(new FloatMenuOption("No combat pawn types available", null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowAddCaravanCarrierMenu()
    {
        HashSet<string> excluded = new HashSet<string>(
            draft.caravanCarrierPawnKindDefNames.Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        ShowPawnKindMenu(PawnKindPickerRole.Carriers, def => draft.caravanCarrierPawnKindDefNames.Add(def.defName), excluded);
    }

    private void ShowAddCaravanAnimalGuardMenu()
    {
        HashSet<string> excluded = new HashSet<string>(
            draft.caravanAnimalGuardPawnKindDefNames.Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        ShowPawnKindMenu(PawnKindPickerRole.AnimalGuards, def => draft.caravanAnimalGuardPawnKindDefNames.Add(def.defName), excluded);
    }

    private string CaravanGuardRoleLabel(string roleId)
    {
        FactionPawnRoleDraft role = draft.roles.FirstOrDefault(item => string.Equals(item.id, roleId, StringComparison.OrdinalIgnoreCase));
        if (role == null)
        {
            return Blank(roleId);
        }

        return string.IsNullOrWhiteSpace(role.label) ? role.pawnType : role.label;
    }

    private IEnumerable<string> AutomaticCarrierPawnKindDefNames()
    {
        HashSet<string> seenFactionDefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seenPawnKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (FactionPawnRoleDraft role in draft?.roles ?? Enumerable.Empty<FactionPawnRoleDraft>())
        {
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
            FactionDef factionDef = source?.defaultFactionDef;
            if (factionDef?.pawnGroupMakers == null || !seenFactionDefs.Add(factionDef.defName))
            {
                continue;
            }

            foreach (PawnGroupMaker group in factionDef.pawnGroupMakers)
            {
                if (group?.kindDef?.defName != "Trader")
                {
                    continue;
                }

                foreach (PawnGenOption option in group.carriers ?? Enumerable.Empty<PawnGenOption>())
                {
                    PawnKindDef carrier = option?.kind;
                    if (IsPackAnimalPawnKind(carrier) && seenPawnKinds.Add(carrier.defName))
                    {
                        yield return carrier.defName;
                    }
                }
            }
        }

        foreach (string fallback in new[] { "Muffalo", "Dromedary", "Alpaca", "Horse" })
        {
            PawnKindDef carrier = DefDatabase<PawnKindDef>.GetNamedSilentFail(fallback);
            if (IsPackAnimalPawnKind(carrier) && seenPawnKinds.Add(carrier.defName))
            {
                yield return carrier.defName;
            }
        }
    }

    private static bool IsPackAnimalPawnKind(PawnKindDef def)
    {
        return CaravanAnimals.IsUsable(def);
    }

    private static bool IsAnimalGuardPawnKind(PawnKindDef def)
    {
        return def?.RaceProps?.Animal == true
            && !def.RaceProps.Dryad
            && !def.RaceProps.neverIncludeInQuests
            && (def.RaceProps.predator || def.combatPower >= 100f);
    }

    private static string SummaryText(IEnumerable<string> values)
    {
        List<string> source = (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (source.Count == 0)
        {
            return "none";
        }

        IEnumerable<string> preview = source.Take(6);
        string suffix = source.Count > 6 ? " +" + (source.Count - 6) : string.Empty;
        return string.Join(", ", preview) + suffix;
    }

}
