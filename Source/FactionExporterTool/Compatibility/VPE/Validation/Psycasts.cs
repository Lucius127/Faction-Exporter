using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleVpePsycasts(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label)
    {
        if (!role.vpePsycastsEnabled)
        {
            return;
        }

        if (!VpeCompatibility.IsActive)
        {
            AddRoleError(
                issues,
                "pawn.vpe.not_loaded",
                role,
                label + ": Vanilla Psycasts Expanded is not enabled.",
                "vpePsycastsEnabled");
            return;
        }

        if (role.psycastProfile == PawnRolePsycastProfile.Template)
        {
            bool sourceHasVpeExtension = source?.modExtensions?.Any(extension => string.Equals(
                extension?.GetType().FullName,
                VpeCompatibility.PawnKindExtensionClassName,
                StringComparison.Ordinal)) == true;
            if (!sourceHasVpeExtension)
            {
                AddRoleError(
                    issues,
                    "pawn.vpe.template_coexistence_unproven",
                    role,
                    label + ": starting pawn type has incompatible psycasting settings. Set Royalty psycasting to None before using VPE.",
                    "psycastProfile");
            }
        }
        else if (role.psycastProfile != PawnRolePsycastProfile.None)
        {
            AddRoleError(
                issues,
                "pawn.vpe.vanilla_conflict",
                role,
                label + ": choose Royalty psycasting or VPE, not both.",
                "psycastProfile");
        }

        int maximumLevel = VpeCompatibility.MaximumLevel;
        if (role.vpePsylinkLevel < 1 || role.vpePsylinkLevel > maximumLevel)
        {
            AddRoleError(
                issues,
                "pawn.vpe.level",
                role,
                label + ": VPE psylink level must be 1–" + maximumLevel + ".",
                "vpePsylinkLevel");
        }

        HashSet<string> selectedPathNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<VpePathInfo> selectedPaths = new List<VpePathInfo>();
        foreach (string rawPathDefName in role.vpePathDefNames)
        {
            string pathDefName = rawPathDefName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(pathDefName))
            {
                AddRoleError(issues, "pawn.vpe.path.blank", role, label + ": choose a VPE path or remove the empty row.", "vpePathDefNames");
                continue;
            }
            if (!selectedPathNames.Add(pathDefName))
            {
                AddRoleError(issues, "pawn.vpe.path.duplicate", role, label + ": VPE path selected twice: " + pathDefName + ".", "vpePathDefNames");
                continue;
            }

            VpePathInfo path = VpeCompatibility.PathNamed(pathDefName);
            if (path == null)
            {
                AddRoleError(issues, "pawn.vpe.path.missing", role, label + ": VPE path is unavailable: " + pathDefName + ".", "vpePathDefNames");
            }
            else
            {
                selectedPaths.Add(path);
            }
        }
        if (selectedPathNames.Count == 0)
        {
            AddRoleError(
                issues,
                "pawn.vpe.path.required",
                role,
                label + ": choose at least one VPE path.",
                "vpePathDefNames");
        }

        HashSet<string> selectedAbilityNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<VpeAbilityInfo> selectedAbilities = new List<VpeAbilityInfo>();
        foreach (string rawAbilityDefName in role.vpeAbilityDefNames)
        {
            string abilityDefName = rawAbilityDefName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(abilityDefName))
            {
                AddRoleError(issues, "pawn.vpe.ability.blank", role, label + ": choose a VPE psycast or remove the empty row.", "vpeAbilityDefNames");
                continue;
            }
            if (!selectedAbilityNames.Add(abilityDefName))
            {
                AddRoleError(issues, "pawn.vpe.ability.duplicate", role, label + ": VPE psycast selected twice: " + abilityDefName + ".", "vpeAbilityDefNames");
                continue;
            }

            VpeAbilityInfo ability = VpeCompatibility.AbilityNamed(abilityDefName);
            if (ability == null)
            {
                AddRoleError(issues, "pawn.vpe.ability.missing", role, label + ": VPE psycast is unavailable: " + abilityDefName + ".", "vpeAbilityDefNames");
                continue;
            }
            selectedAbilities.Add(ability);
            if (ability.Level > role.vpePsylinkLevel)
            {
                AddRoleError(
                    issues,
                    "pawn.vpe.ability.level",
                    role,
                    label + ": " + ability.Label + " requires level " + ability.Level + "; selected VPE level is " + role.vpePsylinkLevel + ".",
                    "vpeAbilityDefNames");
            }
            if (!selectedPathNames.Contains(ability.PathDefName))
            {
                AddRoleError(
                    issues,
                    "pawn.vpe.ability.path_missing",
                    role,
                    label + ": " + ability.Label + " requires path " + ability.PathLabel + ".",
                    "vpePathDefNames");
            }
        }

        foreach (VpeAbilityInfo ability in selectedAbilities)
        {
            foreach (VpeAbilityInfo prerequisite in VpeCompatibility.AbilityWithPrerequisites(ability.DefName)
                         .Where(info => !string.Equals(info.DefName, ability.DefName, StringComparison.OrdinalIgnoreCase)))
            {
                if (!selectedAbilityNames.Contains(prerequisite.DefName))
                {
                    AddRoleError(
                        issues,
                        "pawn.vpe.ability.prerequisite_missing",
                        role,
                        label + ": " + ability.Label + " requires psycast " + prerequisite.Label + ".",
                        "vpeAbilityDefNames");
                }
            }
        }
        MeditationFocusDef selectedFocus = null;
        string focusDefName = role.meditationFocusDefName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(focusDefName))
        {
            AddRoleError(
                issues,
                "pawn.vpe.focus.required",
                role,
                label + ": choose a meditation focus.",
                "meditationFocusDefName");
        }
        else
        {
            selectedFocus = DefDatabase<MeditationFocusDef>.GetNamedSilentFail(focusDefName);
            if (selectedFocus == null)
            {
                AddRoleError(
                    issues,
                    "pawn.vpe.focus.missing",
                    role,
                    label + ": meditation focus is unavailable: " + focusDefName + ".",
                    "meditationFocusDefName");
            }
            else if (VpeCompatibility.IsPointsOnlyFocus(selectedFocus))
            {
                AddRoleError(
                    issues,
                    "pawn.vpe.focus.points_only",
                    role,
                    label + " meditation focus " + DefLabel(selectedFocus) + " must be unlocked with VPE points in-game.",
                    "meditationFocusDefName");
            }
        }

        if (selectedFocus != null)
        {
            ValidateVpeMeditationFocusAvailability(issues, draft, role, source, label, selectedFocus);
        }
        foreach (VpePathInfo path in selectedPaths)
        {
            ValidateVpePathRequirements(issues, draft, role, source, label, path, focusDefName);
        }
    }
}
