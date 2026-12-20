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
    private void ShowAddBackstoryCategoryMenu(FactionPawnRoleDraft role, List<string> target, BackstorySlot slot)
    {
        bool requireViolenceCapable = IsCombatPawnRole(role);
        List<SourceChoice<BackstoryCategoryChoice>> choices = LoadedBackstoryCategoryChoices(slot)
            .Where(choice => target == null || !target.Contains(choice.Category))
            .Where(choice => !requireViolenceCapable || BackstoryCategoryUtility.CategoryHasViolenceCapableBackstory(choice.Category, slot))
            .OrderBy(choice => choice.SortLabel)
            .Select(choice => new SourceChoice<BackstoryCategoryChoice>(choice, choice.SourceCategoryKey, choice.SourceCategoryLabel))
            .ToList();
        Find.WindowStack.Add(new SourceChoicePickerWindow<BackstoryCategoryChoice>(
            slot == BackstorySlot.Childhood ? "Choose childhood backstory group" : "Choose adult backstory group",
            choices,
            choice => choice.Label,
            choice => string.Empty,
            InvalidatingSelection<BackstoryCategoryChoice>(choice =>
            {
                if (target != null && !target.Contains(choice.Category))
                {
                    target.Add(choice.Category);
                }
            }),
            requireViolenceCapable ? "No backstory groups allow combat" : "No more backstory groups available",
            choice => choice.Category + " " + choice.SourceSummary));
    }

    private static List<BackstoryCategoryChoice> LoadedBackstoryCategoryChoices(BackstorySlot slot)
    {
        Dictionary<string, BackstoryCategoryChoice> choices = new Dictionary<string, BackstoryCategoryChoice>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> validCategories = new HashSet<string>(BackstoryCategoryUtility.LoadedCategoryNamesForSlot(slot), StringComparer.OrdinalIgnoreCase);
        foreach (BackstoryDef backstory in BackstoryCategoryUtility.LoadedBackstoriesForSlot(slot))
        {
            string source = ModSourceLabel(backstory.modContentPack);
            foreach (string category in backstory.spawnCategories)
            {
                if (string.IsNullOrWhiteSpace(category) || !validCategories.Contains(category))
                {
                    continue;
                }

                if (!choices.TryGetValue(category, out BackstoryCategoryChoice choice))
                {
                    choice = new BackstoryCategoryChoice(category, BackstoryCategoryLabel(category));
                    choices.Add(category, choice);
                }

                choice.AddSource(source);
            }
        }

        foreach (BackstoryCategoryChoice fallback in FallbackBackstoryCategoryChoices)
        {
            if (validCategories.Contains(fallback.Category) && !choices.ContainsKey(fallback.Category))
            {
                choices.Add(fallback.Category, fallback);
            }
        }

        return choices.Values.ToList();
    }
}
