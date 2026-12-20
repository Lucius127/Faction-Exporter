using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed partial class SourceChoicePickerWindow<T> : Window
{
    private string CountLabel(List<PreparedChoice> filtered)
    {
        return filtered.Count + " / " + totalChoices + " shown";
    }

    private string SelectedSourceLabel()
    {
        if (selectedSourceKey == null)
        {
            return "All items";
        }
        return groups.FirstOrDefault(group => string.Equals(group.key, selectedSourceKey, StringComparison.OrdinalIgnoreCase))?.label
            ?? "All items";
    }

    private void ShowSourceMenu()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption("All items", () => SelectSource(null))
        };
        options.AddRange(groups.Select(group => new FloatMenuOption(
            group.label + " (" + group.choices.Count + ")", () => SelectSource(group.key))));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void SelectSource(string sourceKey)
    {
        selectedSourceKey = sourceKey;
        scrollPosition = Vector2.zero;
    }

    private static float ChoiceRowHeightFor(PreparedChoice choice, bool includeSource)
    {
        return includeSource ? choice.FlatRowHeight : choice.GroupRowHeight;
    }

    private List<PreparedChoice> CachedFilteredChoices()
    {
        string needle = searchText?.Trim() ?? string.Empty;
        if (cachedFilteredChoices == null
            || !string.Equals(cachedFilteredSearchText, needle, StringComparison.Ordinal)
            || !string.Equals(cachedFilteredSourceKey, selectedSourceKey, StringComparison.OrdinalIgnoreCase))
        {
            cachedFilteredSearchText = needle;
            cachedFilteredSourceKey = selectedSourceKey;
            cachedFilteredChoices = FilteredChoices(needle)
                .OrderBy(choice => choice.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(choice => choice.SourceLabel, StringComparer.OrdinalIgnoreCase)
                .ToList();
            cachedFilteredHeight = -1f;
        }

        return cachedFilteredChoices;
    }

    private float CachedFilteredHeight(List<PreparedChoice> filtered)
    {
        if (cachedFilteredHeight < 0f)
        {
            cachedFilteredHeight = filtered.Sum(choice => ChoiceRowHeightFor(choice, includeSource: selectedSourceKey == null));
        }

        return cachedFilteredHeight;
    }

    private IEnumerable<PreparedChoice> FilteredChoices(string needle)
    {
        foreach (SourceGroup group in groups)
        {
            if (selectedSourceKey != null && !string.Equals(group.key, selectedSourceKey, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            foreach (PreparedChoice choice in group.choices)
            {
                if (MatchesSearch(
                    needle,
                    choice.Label,
                    choice.Detail,
                    choice.SearchText,
                    choice.Tooltip,
                    choice.SourceLabel,
                    choice.SourceKey))
                {
                    yield return choice;
                }
            }
        }
    }

    private static bool MatchesSearch(string needle, params string[] values)
    {
        if (string.IsNullOrWhiteSpace(needle))
        {
            return true;
        }

        string[] terms = needle.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return terms.All(term => values.Any(value => Contains(value, term)));
    }

    private static bool Contains(string value, string term)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
