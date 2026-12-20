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
    private void ShowAddVpePathMenu(FactionPawnRoleDraft role)
    {
        HashSet<string> selected = new HashSet<string>(
            role.vpePathDefNames.Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        List<VpePathInfo> choices = VpeCompatibility.Paths()
            .Where(info => info != null && !selected.Contains(info.DefName))
            .ToList();
        Find.WindowStack.Add(new SimpleChoicePickerWindow<VpePathInfo>(
            "Choose VPE path",
            choices,
            info => info.Label,
            InvalidatingSelection<VpePathInfo>(info => role.vpePathDefNames.Add(info.DefName)),
            "No additional VPE paths are available",
            info => info.Label + " " + info.DefName));
    }

    private void ShowAddVpeAbilityMenu(FactionPawnRoleDraft role)
    {
        HashSet<string> selected = new HashSet<string>(
            role.vpeAbilityDefNames.Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        List<VpeAbilityInfo> choices = VpeCompatibility.Abilities()
            .Where(info => info != null && info.Level <= role.vpePsylinkLevel && !selected.Contains(info.DefName)
                && role.vpePathDefNames.Contains(info.PathDefName)
                && VpeCompatibility.AbilityWithPrerequisites(info.DefName).All(ability => role.vpePathDefNames.Contains(ability.PathDefName)))
            .ToList();
        Find.WindowStack.Add(new SimpleChoicePickerWindow<VpeAbilityInfo>(
            "Choose VPE psycast",
            choices,
            VpeAbilityLabel,
            InvalidatingSelection<VpeAbilityInfo>(info => AddVpeAbility(role, info)),
            role.vpePathDefNames.Count == 0 ? "Choose a VPE path first" : "No additional psycasts are available in the selected paths",
            info => info.Label + " " + info.DefName + " " + info.PathLabel));
    }

    private void ShowMeditationFocusMenu(FactionPawnRoleDraft role)
    {
        List<MeditationFocusDef> choices = DefDatabase<MeditationFocusDef>.AllDefsListForReading
            .Where(def => def != null && !VpeCompatibility.IsPointsOnlyFocus(def))
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            "Choose meditation focus",
            choices,
            PlayerFacingDefLabel,
            def => def.requiresRoyalTitle ? "Requires a royal title." : string.Empty,
            def => role.meditationFocusDefName = def.defName,
            "No meditation focuses available");
    }

    private static void AddVpeAbility(FactionPawnRoleDraft role, VpeAbilityInfo selected)
    {
        HashSet<string> abilities = new HashSet<string>(role.vpeAbilityDefNames, StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<VpeAbilityInfo> required = VpeCompatibility.AbilityWithPrerequisites(selected.DefName);
        if (required.Any(ability => !role.vpePathDefNames.Contains(ability.PathDefName))) return;
        foreach (VpeAbilityInfo ability in required)
        {
            if (abilities.Add(ability.DefName))
            {
                role.vpeAbilityDefNames.Add(ability.DefName);
            }
        }
    }
}
