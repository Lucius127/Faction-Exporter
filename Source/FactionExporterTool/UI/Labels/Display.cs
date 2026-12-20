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
    internal static string ModSourceKey(ModContentPack source)
    {
        return source?.PackageId ?? "unknown";
    }

    internal static string ModSourceLabel(ModContentPack source)
    {
        return string.IsNullOrWhiteSpace(source?.Name) ? "Unknown source" : source.Name;
    }

    private static string PlayerFacingDefChoiceLabel(Def def)
    {
        return PlayerFacingDefLabel(def) + " - " + ModSourceLabel(def?.modContentPack);
    }

    private static string DefSearchText(Def def)
    {
        if (def == null)
        {
            return string.Empty;
        }

        return string.Join(" ", new[]
        {
            PlayerFacingDefLabel(def),
            def.defName,
            ModSourceLabel(def.modContentPack),
            ModSourceKey(def.modContentPack),
            def.modContentPack?.PackageId
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
    }

    private static string DefTooltipText(Def def)
    {
        return string.IsNullOrWhiteSpace(def?.description) ? string.Empty : def.description.Trim();
    }

    private static void TipIfPresent(Rect rect, string tooltip)
    {
        if (!string.IsNullOrWhiteSpace(tooltip))
        {
            TooltipHandler.TipRegion(rect, tooltip);
        }
    }

    private static string PlayerFacingTraderChoiceLabel(TraderKindDef def)
    {
        return PlayerFacingTraderLabel(def) + " - " + ModSourceLabel(def?.modContentPack);
    }

    private static string PlayerFacingTraderLabel(TraderKindDef def)
    {
        if (def == null)
        {
            return "none";
        }

        if (!string.IsNullOrWhiteSpace(def.label))
        {
            return def.label.CapitalizeFirst();
        }

        return HumanizeDefName(def.defName);
    }

    private static string PlayerFacingDefLabel(Def def)
    {
        if (def == null)
        {
            return "none";
        }

        return string.IsNullOrWhiteSpace(def.label) ? HumanizeDefName(def.defName) : def.label.CapitalizeFirst();
    }

    private static HashSet<string> DuplicateDefLabels<T>(IEnumerable<T> defs) where T : Def
    {
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (T def in defs ?? Enumerable.Empty<T>())
        {
            if (def == null)
            {
                continue;
            }

            string label = PlayerFacingDefLabel(def);
            counts[label] = counts.TryGetValue(label, out int count) ? count + 1 : 1;
        }

        return new HashSet<string>(
            counts.Where(pair => pair.Value > 1).Select(pair => pair.Key),
            StringComparer.OrdinalIgnoreCase);
    }

    private static string DuplicateLabelDetail(Def def, HashSet<string> duplicateLabels)
    {
        if (def == null || duplicateLabels == null || !duplicateLabels.Contains(PlayerFacingDefLabel(def)))
        {
            return string.Empty;
        }

        return ModSourceLabel(def.modContentPack);
    }

    private static string TagDisplayLabel(string tag)
    {
        return HumanizeDefName(tag);
    }

    private static string HumanizeDefName(string defName)
    {
        if (string.IsNullOrWhiteSpace(defName))
        {
            return "Unnamed";
        }

        string text = defName.Replace('_', ' ').Replace('-', ' ');
        text = Regex.Replace(text, "([A-Z]+)([A-Z][a-z])", "$1 $2");
        text = Regex.Replace(text, "([a-z0-9])([A-Z])", "$1 $2");
        return string.Join(" ", text
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select((part, index) => HumanizeWord(part, index == 0)));
    }

    private static string HumanizeWord(string word, bool capitalize)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return string.Empty;
        }

        if (word.Any(char.IsLetter) && word.Where(char.IsLetter).All(char.IsUpper))
        {
            return word.ToUpperInvariant();
        }

        string lowered = word.ToLowerInvariant();
        if (!capitalize)
        {
            return lowered;
        }

        return lowered.Length <= 1 ? lowered.ToUpperInvariant() : char.ToUpperInvariant(lowered[0]) + lowered.Substring(1);
    }

}
