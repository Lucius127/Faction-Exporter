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
    private void ShowAddTraderMenu(List<string> target, TraderStockSlot slot)
    {
        HashSet<string> selected = new HashSet<string>(target.Where(value => !string.IsNullOrWhiteSpace(value)));
        string customDefName = new CustomTraderStockDraft { slot = slot }.GeneratedDefName(draft.outputDefName);
        List<TraderKindDef> choices = SelectableTraderKinds(slot)
            .Where(def => !selected.Contains(def.defName) && !string.Equals(def.defName, customDefName, StringComparison.OrdinalIgnoreCase))
            .GroupBy(PlayerFacingTraderChoiceLabel)
            .Select(group => group.OrderBy(def => def.defName).First())
            .OrderBy(PlayerFacingTraderChoiceLabel)
            .ToList();

        Find.WindowStack.Add(new SourceChoicePickerWindow<TraderKindDef>(
            "Choose " + TraderStockSlotLabel(slot),
            choices.Select(def => new SourceChoice<TraderKindDef>(def, ModSourceKey(def.modContentPack), ModSourceLabel(def.modContentPack))),
            PlayerFacingTraderLabel,
            def => string.Empty,
            InvalidatingSelection<TraderKindDef>(def => target.Add(def.defName)),
            "No trader kinds are available",
            DefSearchText,
            def => DefTooltipText(def),
            customAction: () => OpenCustomStock(slot)));
    }

    private void ShowAddWeaponTagMenu(List<string> target)
    {
        ShowTagChoiceMenu("Choose weapon group", target, SelectableWeaponTagChoices(), "No weapon groups available");
    }

    private void ShowAddApparelTagMenu(List<string> target)
    {
        ShowTagChoiceMenu("Choose clothing group", target, SelectableApparelTagChoices(), "No clothing groups available");
    }

    private void ShowAddDefMenu<T>(List<string> target, IEnumerable<T> defs, string title, string emptyLabel) where T : Def
    {
        HashSet<string> selected = new HashSet<string>(target.Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
        ShowSimpleDefMenu(
            title,
            defs.Where(def => def != null && !selected.Contains(def.defName)),
            def => target.Add(def.defName),
            emptyLabel);
    }

    private void ShowReplaceDefMenu<T>(Action<string> replaceAction, string title, string emptyLabel) where T : Def
    {
        ShowSimpleDefMenu(
            title,
            DefDatabase<T>.AllDefsListForReading,
            def => replaceAction(def.defName),
            emptyLabel);
    }

    private void ShowSimpleDefMenu<T>(string title, IEnumerable<T> defs, Action<T> selectAction, string emptyLabel) where T : Def
    {
        List<T> choices = defs
            .Where(def => def != null)
            .OrderBy(PlayerFacingDefLabel)
            .ToList();

        ShowGroupedDefMenu(
            title,
            choices,
            PlayerFacingDefLabel,
            def => string.Empty,
            selectAction,
            emptyLabel);
    }

    private void ShowGroupedDefMenu<T>(string title, IEnumerable<T> defs, Func<string, string> labelFunc, Action<T> selectAction, string emptyLabel) where T : Def
    {
        ShowGroupedDefMenu(
            title,
            defs,
            def => labelFunc(def.defName),
            def => string.Empty,
            selectAction,
            emptyLabel);
    }

    private void ShowGroupedDefMenu<T>(string title, IEnumerable<T> defs, Func<T, string> labelGetter, Func<T, string> detailGetter, Action<T> selectAction, string emptyLabel, Func<T, string> tooltipGetter = null) where T : Def
    {
        List<SourceChoice<T>> choices = defs
            .Where(def => def != null)
            .Select(def => new SourceChoice<T>(def, ModSourceKey(def.modContentPack), ModSourceLabel(def.modContentPack)))
            .ToList();
        Find.WindowStack.Add(new SourceChoicePickerWindow<T>(
            title,
            choices,
            labelGetter,
            detailGetter,
            InvalidatingSelection(selectAction),
            emptyLabel,
            DefSearchText,
            tooltipGetter ?? (def => DefTooltipText(def)),
            iconGetter: def => def is XenotypeDef xenotype ? xenotype.Icon : null));
    }

    private void ShowTagChoiceMenu(string title, List<string> target, IEnumerable<TagChoice> choices, string emptyLabel)
    {
        EquipmentTagSelections.Normalize(target);
        HashSet<string> selected = new HashSet<string>(target, StringComparer.Ordinal);
        List<SourceChoice<TagChoice>> available = choices
            .Where(choice => choice != null && !string.IsNullOrWhiteSpace(choice.Tag) && !selected.Contains(choice.Tag))
            .Select(choice => new SourceChoice<TagChoice>(choice, choice.SourceCategoryKey, choice.SourceCategoryLabel))
            .OrderBy(choice => TagDisplayLabel(choice.value.Tag))
            .ToList();

        Find.WindowStack.Add(new SourceChoicePickerWindow<TagChoice>(
            title,
            available,
            choice => TagDisplayLabel(choice.Tag),
            choice => choice.IsShared ? choice.SourceSummary : string.Empty,
            InvalidatingSelection<TagChoice>(choice => EquipmentTagSelections.Add(target, choice?.Tag)),
            emptyLabel,
            choice => choice.SearchText));
    }

    private void ShowAddWeightedPawnKindMenu(List<WeightedDefDraft> target, PawnKindPickerRole role)
    {
        HashSet<string> excluded = new HashSet<string>(target.Select(entry => entry.defName));
        ShowPawnKindMenu(role, def => target.Add(new WeightedDefDraft(def.defName, 1f)), excluded);
    }

    private void ShowReplaceWeightedPawnKindMenu(WeightedDefDraft entry, PawnKindPickerRole role)
    {
        ShowPawnKindMenu(role, def => entry.defName = def.defName, null);
    }

    private void ShowPawnKindMenu(PawnKindPickerRole role, Action<PawnKindDef> selectAction, HashSet<string> excluded)
    {
        if (role == PawnKindPickerRole.Carriers || role == PawnKindPickerRole.AnimalGuards)
        {
            Find.WindowStack.Add(new PortraitPickerWindow<PawnKindDef>(
                "Choose " + PawnKindRoleLabel(role),
                AllPawnKindsForRole(role).Where(def => excluded == null || !excluded.Contains(def.defName)),
                def => def.race,
                role == PawnKindPickerRole.Carriers ? CarrierBiomes : AnimalCategories,
                InvalidatingSelection(selectAction),
                tooltipGetter: role == PawnKindPickerRole.Carriers ? CarrierTooltip : null));
            return;
        }
        ShowAllPawnKindMenu(role, selectAction, excluded);
    }

    private static IEnumerable<string> AnimalCategories(PawnKindDef def)
    {
        if (def.RaceProps.packAnimal) yield return "Pack animals";
        if (def.RaceProps.predator) yield return "Predators";
        if (!def.RaceProps.packAnimal && !def.RaceProps.predator) yield return "Other animals";
    }

    private static IEnumerable<string> CarrierBiomes(PawnKindDef def) => CaravanAnimals.AllowedBiomes(def)
        .Select(biome => biome.LabelCap.ToString()).OrderBy(label => label);

    private static string CarrierTooltip(PawnKindDef def) => "Caravan destinations: " + string.Join(", ", CarrierBiomes(def));

    private void ShowAllPawnKindMenu(PawnKindPickerRole role, Action<PawnKindDef> selectAction, HashSet<string> excluded)
    {
        List<PawnKindDef> defs = AllPawnKindsForRole(role)
            .Where(def => excluded == null || !excluded.Contains(def.defName))
            .ToList();

        ShowGroupedDefMenu(
            "Choose " + PawnKindRoleLabel(role),
            defs,
            def => PawnKindMenuLabel(role, def),
            def => string.Empty,
            selectAction,
            "No matching pawn templates");
    }
}
