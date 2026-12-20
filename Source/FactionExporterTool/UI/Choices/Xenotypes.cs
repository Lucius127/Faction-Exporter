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
    private void ShowAddRoleXenotypeMenu(FactionPawnRoleDraft role)
    {
        bool requireViolenceCapable = IsCombatPawnRole(role);
        HashSet<string> selected = new HashSet<string>(role.allowedXenotypeDefNames.Where(defName => !string.IsNullOrWhiteSpace(defName)), StringComparer.OrdinalIgnoreCase);
        List<SourceChoice<string>> choices = RoleXenotypeChoices(requireViolenceCapable)
            .Where(defName => !selected.Contains(defName))
            .Select(defName => new SourceChoice<string>(defName, XenotypeSourceKey(defName), XenotypeSourceLabel(defName)))
            .ToList();
        Find.WindowStack.Add(new SourceChoicePickerWindow<string>(
            "Choose allowed xenotype",
            choices,
            XenotypePickerLabel,
            defName => string.Empty,
            InvalidatingSelection<string>(defName => role.allowedXenotypeDefNames.Add(defName)),
            requireViolenceCapable ? "No combat-capable faction xenotypes are available" : "No faction xenotypes are available",
            defName => defName,
            XenotypeTooltipText,
            iconGetter: defName => DefDatabase<XenotypeDef>.GetNamedSilentFail(defName)?.Icon));
    }

    private List<string> RoleXenotypeChoices(bool requireViolenceCapable = false)
    {
        List<string> choices = draft.xenotypeChances
            .Where(chance => !string.IsNullOrWhiteSpace(chance.xenotypeDefName) && chance.chance > 0f)
            .Select(chance => chance.xenotypeDefName)
            .ToList();
        float baselinerChance = FactionBaselinerChanceForRolePicker();
        if (baselinerChance > 0f && choices.All(defName => !string.Equals(defName, "Baseliner", StringComparison.OrdinalIgnoreCase)))
        {
            choices.Add("Baseliner");
        }

        IEnumerable<string> result = choices.Distinct(StringComparer.OrdinalIgnoreCase);
        if (requireViolenceCapable)
        {
            result = result.Where(IsCombatCapableXenotype);
        }

        return result.OrderBy(XenotypeLabel).ToList();
    }

    private float FactionXenotypeChanceForRolePicker(string defName)
    {
        if (string.Equals(defName, "Baseliner", StringComparison.OrdinalIgnoreCase))
        {
            return FactionBaselinerChanceForRolePicker();
        }

        return draft.xenotypeChances
            .Where(chance => string.Equals(chance.xenotypeDefName, defName, StringComparison.OrdinalIgnoreCase))
            .Sum(chance => Math.Max(0f, chance.chance));
    }

    private float FactionBaselinerChanceForRolePicker()
    {
        XenotypeChanceDraft explicitBaseliner = draft.xenotypeChances
            .FirstOrDefault(chance => string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase));
        if (explicitBaseliner != null)
        {
            return explicitBaseliner.chance;
        }

        float nonBaselinerTotal = draft.xenotypeChances
            .Where(chance => !string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase))
            .Sum(chance => Math.Max(0f, chance.chance));
        return Math.Max(0f, 1f - nonBaselinerTotal);
    }
}
