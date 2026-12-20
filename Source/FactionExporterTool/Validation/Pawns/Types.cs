using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidatePawnTypes(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        bool includeExhaustiveChecks)
    {
        ValidateFixedLeaderBindings(issues, draft);
        if (draft.roles.Count == 0)
        {
            AddError(
                issues,
                "pawn.none",
                FactionValidationArea.PawnTypes,
                "Add at least one pawn type.");
            return;
        }

        HashSet<string> roleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> fixedLeaderRoleIds = new HashSet<string>(
            draft.fixedLeaderRoleBindings
                .Where(binding => binding != null && !string.IsNullOrWhiteSpace(binding.roleId))
                .Select(binding => binding.roleId.Trim()),
            StringComparer.OrdinalIgnoreCase);
        bool hasRequiredCombatRole = false;
        bool hasLeader = false;
        List<PawnKindDef> combatGroupSources = new List<PawnKindDef>();
        List<PawnKindDef> peacefulGroupSources = new List<PawnKindDef>();
        for (int i = 0; i < draft.roles.Count; i++)
        {
            FactionPawnRoleDraft role = draft.roles[i];
            if (role == null)
            {
                AddError(
                    issues,
                    "pawn.row.missing",
                    FactionValidationArea.PawnTypes,
                    "Pawn type " + (i + 1) + " is missing.");
                continue;
            }

            EquipmentTagSelections.Normalize(role);
            string label = string.IsNullOrWhiteSpace(role.label) ? "Pawn type " + (i + 1) : role.label.Trim();
            bool combatRole = IsCombatRole(role);
            bool leaderRole = IsLeaderRole(role);
            bool fixedLeaderRole = !string.IsNullOrWhiteSpace(role.id) && fixedLeaderRoleIds.Contains(role.id.Trim());
            if (combatRole && !leaderRole)
            {
                hasRequiredCombatRole = true;
            }

            if (string.IsNullOrWhiteSpace(role.id))
            {
                AddRoleError(issues, "pawn.id.required", role, label + ": pawn ID is missing.", "id");
            }
            else if (!roleIds.Add(role.id.Trim()))
            {
                AddRoleError(issues, "pawn.id.duplicate", role, "Pawn ID is repeated: " + role.id + ".", "id");
            }

            if (string.IsNullOrWhiteSpace(role.label))
            {
                AddRoleError(issues, "pawn.label.required", role, "Pawn type " + (i + 1) + " needs a name.", "label");
            }

            if (!IsFiniteNonNegative(role.commonality) || role.commonality <= 0f)
            {
                AddRoleError(
                    issues,
                    "pawn.weight.invalid",
                    role,
                    label + ": spawn weight must be a number greater than 0.",
                    "commonality");
            }

            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
            if (source == null)
            {
                AddRoleError(
                    issues,
                    "pawn.template.missing",
                    role,
                    label + ": starting pawn type is unavailable: " + (role.sourcePawnKindDefName ?? string.Empty) + ".",
                    "sourcePawnKindDefName");
            }
            else if (source.race?.race?.Humanlike != true)
            {
                AddRoleError(
                    issues,
                    "pawn.template.not_humanlike",
                    role,
                    label + ": starting pawn type must be humanlike: " + source.defName + ".",
                    "sourcePawnKindDefName");
            }
            else
            {
                bool templateExportable = !includeExhaustiveChecks
                    || FactionExportXmlWriter.CanExportRolePawnKindTemplate(source);
                if (!templateExportable)
                {
                    AddRoleError(
                        issues,
                        "pawn.template.xml_missing",
                        role,
                        label + ": source file for the starting pawn type is missing: " + source.defName + ".",
                        "sourcePawnKindDefName");
                }

                if (combatRole)
                {
                    combatGroupSources.Add(source);
                }
                else
                {
                    peacefulGroupSources.Add(source);
                }

                if (leaderRole || fixedLeaderRole)
                {
                    hasLeader = true;
                }
            }

            ValidateRoleTagProviders(issues, role, label);
            foreach (string problem in PawnGearUtility.Problems(role, source))
                AddRoleError(issues, "pawn.gear.invalid", role, label + ": " + problem, "gear");
            ValidateRoleSkills(issues, role, label);
            ValidateRoleTraits(issues, role, label);
            ValidateRoleXenotypes(issues, draft, role, label);
            ValidateRoleWeaponXenotypes(issues, draft, role, source, label);
            ValidateRoleHealth(issues, role, label);
            ValidateRolePsycasts(issues, draft, role, label);
            ValidateRoleVpePsycasts(issues, draft, role, source, label);

            if (source?.race?.race?.Humanlike == true)
            {
                DevelopmentalStage generationStages = source.pawnGroupDevelopmentStage
                    ?? DevelopmentalStage.Adult;
                if ((generationStages & DevelopmentalStage.Newborn) != DevelopmentalStage.None
                    && generationStages != DevelopmentalStage.Newborn)
                {
                    AddRoleError(
                        issues,
                        "pawn.template.newborn_mixed_stage",
                        role,
                        label + ": newborn cannot be combined with another life stage.",
                        "sourcePawnKindDefName");
                }
                List<DevelopmentalStage> generationContexts = GenerationStageContexts(generationStages);
                foreach (DevelopmentalStage generationContext in generationContexts)
                {
                    string contextLabel = generationContexts.Count == 1
                        ? label
                        : label + " at the " + generationContext.ToString().ToLowerInvariant() + " stage";
                    if (includeExhaustiveChecks)
                    {
                        ValidateRoleFeasibility(
                            issues,
                            draft,
                            role,
                            source,
                            contextLabel,
                            generationContext,
                            requiresViolence: combatRole);
                    }
                }
                if (combatRole)
                {
                    if (!CanGenerateAtDevelopmentalStage(source, DevelopmentalStage.Adult))
                    {
                        AddRoleError(
                            issues,
                            "pawn.template.no_adult_guard_age",
                            role,
                            label + ": caravan guards and faction leaders must be able to spawn as adults.",
                            "sourcePawnKindDefName");
                    }
                    else if (includeExhaustiveChecks
                        && !generationContexts.Contains(DevelopmentalStage.Adult))
                    {
                        ValidateRoleFeasibility(
                            issues,
                            draft,
                            role,
                            source,
                            label + " as an adult caravan guard or faction leader",
                            DevelopmentalStage.Adult,
                            requiresViolence: true);
                    }
                }
                if (includeExhaustiveChecks
                    && (leaderRole || fixedLeaderRole)
                    && CanGenerateAtDevelopmentalStage(source, DevelopmentalStage.Adult))
                {
                    foreach (Gender leaderGender in PossibleLeaderRequestGenders(draft))
                    {
                        ValidateRoleFeasibility(
                            issues,
                            draft,
                            role,
                            source,
                            label + " as a " + leaderGender.ToString().ToLowerInvariant() + "-supremacy faction leader",
                            DevelopmentalStage.Adult,
                            requiresViolence: combatRole,
                            requestFixedGender: leaderGender);
                    }
                }
            }
        }

        ValidatePawnGroupDevelopmentStages(issues, combatGroupSources, peacefulGroupSources);
        ValidateGeneratedTrader(issues, draft, includeExhaustiveChecks);
        ValidateGeneratedPawnKindCollisions(issues, draft);

        if (!hasRequiredCombatRole)
        {
            AddError(
                issues,
                "pawn.combat.required",
                FactionValidationArea.PawnTypes,
                "Add at least one combat pawn type.");
        }

        if (!hasLeader)
        {
            AddWarning(
                issues,
                "pawn.leader.missing",
                FactionValidationArea.PawnTypes,
                "No faction leader selected.");
        }
    }
}
