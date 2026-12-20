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
    private void ShowAddCultureMenu()
    {
        ShowAddDefMenu(draft.allowedCultureDefNames, DefDatabase<CultureDef>.AllDefsListForReading, "Choose culture", "No more cultures available");
    }

    private void ShowAddMemeMenu(List<string> target, IEnumerable<string> opposite, MemeCategory category)
    {
        string title = category == MemeCategory.Structure ? "Choose ideology structure" : "Choose ideology meme";
        string emptyLabel = category == MemeCategory.Structure ? "No more structures available" : "No more memes available";
        HashSet<string> selected = new HashSet<string>(
            (target ?? new List<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        HashSet<string> blockedByOpposite = new HashSet<string>(
            (opposite ?? Enumerable.Empty<string>())
                .Where(value => MemeMatchesCategory(value, category))
                .Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        List<MemeDef> choices = SelectableMemes(category)
            .Where(def => !selected.Contains(def.defName) && !blockedByOpposite.Contains(def.defName))
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        HashSet<string> duplicateLabels = DuplicateDefLabels(choices);
        ShowGroupedDefMenu(
            title,
            choices,
            PlayerFacingDefLabel,
            def => DuplicateLabelDetail(def, duplicateLabels),
            def =>
            {
                if (!ReferenceEquals(target, draft.disallowedMemeDefNames) || !draft.UsesAllowedMemeFilter)
                {
                    target.Add(def.defName);
                }
            },
            emptyLabel,
            def => MemeTooltipText(def.defName));
    }

    private void ShowAddAllowedMemeMenu(MemeCategory category)
    {
        HashSet<string> selected = new HashSet<string>(draft.allowedMemeDefNames, StringComparer.OrdinalIgnoreCase);
        HashSet<string> required = new HashSet<string>(draft.requiredMemeDefNames, StringComparer.OrdinalIgnoreCase);
        List<MemeDef> choices = SelectableMemes(category)
            .Where(def => !selected.Contains(def.defName) && !required.Contains(def.defName))
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            category == MemeCategory.Structure ? "Choose allowed ideology structure" : "Choose allowed ideology meme",
            choices,
            PlayerFacingDefLabel,
            def => string.Empty,
            def => draft.allowedMemeDefNames.Add(def.defName),
            category == MemeCategory.Structure ? "No more structures available" : "No more memes available",
            def => MemeTooltipText(def.defName));
    }

    private void ShowAddDisallowedPreceptMenu()
    {
        ShowAddDefMenu(
            draft.disallowedPreceptDefNames,
            DefDatabase<PreceptDef>.AllDefsListForReading.Where(def => def != null && def.visible),
            "Choose disallowed precept",
            "No more precepts available");
    }

    private void ShowAddStyleCategoryMenu(List<string> target)
    {
        ShowAddDefMenu(target, DefDatabase<StyleCategoryDef>.AllDefsListForReading, "Choose style", "No more styles available");
    }

    private void ShowMemeMenu(MemeCategory category, Action<MemeDef> selectAction, HashSet<string> excluded)
    {
        List<MemeDef> defs = SelectableMemes(category)
            .Where(def => excluded == null || !excluded.Contains(def.defName))
            .ToList();
        ShowGroupedDefMenu(
            category == MemeCategory.Structure ? "Choose ideology structure" : "Choose ideology meme",
            defs,
            def => PlayerFacingDefLabel(def),
            def => string.Empty,
            selectAction,
            category == MemeCategory.Structure ? "No structures available" : "No memes available",
            def => MemeTooltipText(def.defName));
    }
}
