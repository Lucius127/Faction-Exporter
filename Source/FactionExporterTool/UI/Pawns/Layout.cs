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
    private static void DrawTemplateDefaultLabel(float x, float width, ref float y)
    {
        GUI.color = Color.gray;
        Widgets.Label(new Rect(x + 16f, y, width - 16f, 24f), "template default");
        GUI.color = Color.white;
        y += 30f;
    }

    private static float RoleSkillEditorHeight(List<PawnRoleSkillDraft> skills)
    {
        return 34f + Math.Max(1, skills?.Count ?? 0) * 32f;
    }

    private static float RoleTraitEditorHeight(List<PawnRoleTraitDraft> traits)
    {
        return 34f + Math.Max(1, traits?.Count ?? 0) * 32f;
    }

    private static float RoleXenotypeEditorHeight(FactionPawnRoleDraft role)
    {
        if (!ModsConfig.BiotechActive) return 0f;
        return 34f + (role?.overrideXenotypes == true
            ? 34f + Math.Max(1, role.allowedXenotypeDefNames.Count) * 30f
            : 30f);
    }

    private static float RoleHealthEditorHeight(FactionPawnRoleDraft role)
    {
        float height = role?.healthProfile == PawnRoleHealthProfile.Custom ? 34f : 68f;
        if (role?.healthProfile == PawnRoleHealthProfile.Custom)
        {
            height += 32f
                + 36f
                + StringChoiceListHeight(role.augmentRequiredThingDefNames) + 8f
                + StringChoiceListHeight(role.augmentAllowedTags) + 8f
                + StringChoiceListHeight(role.augmentDisallowedTags);
        }
        return height;
    }

    private float RolePsycastEditorHeight(FactionPawnRoleDraft role)
    {
        float height = 34f;
        if (role?.psycastProfile != PawnRolePsycastProfile.Template && role?.psycastProfile != PawnRolePsycastProfile.None)
        {
            if (role?.psycastProfile == PawnRolePsycastProfile.Custom)
            {
                height += 34f;
            }
            height += StringChoiceListHeight(role.psycastPathCategoryDefNames)
                + 8f
                + StringChoiceListHeight(role.psycastAbilityDefNames);
            height += 10f;
        }
        if (!VpeCompatibility.IsActive && role?.vpePsycastsEnabled != true)
        {
            return height + 30f;
        }
        height += 34f;
        if (role?.vpePsycastsEnabled == true)
        {
            height += 34f
                + StringChoiceListHeight(role.vpePathDefNames) + 8f
                + StringChoiceListHeight(role.vpeAbilityDefNames) + 8f
                + 34f
                + 48f;
        }
        return height;
    }

    private static void DrawRoleValidation(
        float x,
        float width,
        ref float y,
        FactionPawnRoleDraft role,
        FactionValidationResult validation)
    {
        List<FactionValidationIssue> roleIssues = ValidationIssuesForRole(role, validation);
        if (roleIssues.Count == 0)
        {
            return;
        }

        foreach (FactionValidationIssue issue in roleIssues)
        {
            string message = (issue.Severity == FactionValidationSeverity.Error ? "Could not export - " : "Warning: ") + issue.Message;
            float height = Math.Max(22f, WrappedTextHeight(message, width));
            GUI.color = issue.Severity == FactionValidationSeverity.Error
                ? new Color(1f, 0.45f, 0.45f)
                : new Color(1f, 0.72f, 0.45f);
            Widgets.Label(new Rect(x, y, width, height), message);
            GUI.color = Color.white;
            y += height + 4f;
        }
        y += 4f;
    }

    private static float RoleValidationHeight(
        float width,
        FactionPawnRoleDraft role,
        FactionValidationResult validation)
    {
        List<FactionValidationIssue> roleIssues = ValidationIssuesForRole(role, validation);
        if (roleIssues.Count == 0)
        {
            return 0f;
        }

        return roleIssues.Sum(issue =>
        {
            string message = (issue.Severity == FactionValidationSeverity.Error ? "Could not export - " : "Warning: ") + issue.Message;
            return Math.Max(22f, WrappedTextHeight(message, width)) + 4f;
        }) + 4f;
    }

    private static List<FactionValidationIssue> ValidationIssuesForRole(
        FactionPawnRoleDraft role,
        FactionValidationResult validation)
    {
        if (role == null || validation == null || string.IsNullOrWhiteSpace(role.id))
        {
            return new List<FactionValidationIssue>();
        }

        return validation.Issues
            .Where(issue => string.Equals(issue.RoleId, role.id, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private float RoleEditorHeight(
        float width,
        FactionPawnRoleDraft role,
        FactionValidationResult validation)
    {
        return 112f;
    }

    private static string PawnTypeSummary(FactionPawnRoleDraft role)
    {
        return IsCombatPawnRole(role)
            ? "Combat pawn type"
            : "Civilian pawn type";
    }

    private static bool IsCombatPawnRole(FactionPawnRoleDraft role)
    {
        return FactionTechPreset.IsCombatPawnType(role?.pawnType);
    }

    private static bool IsRequiredCombatPawnRole(FactionPawnRoleDraft role)
    {
        return IsCombatPawnRole(role) && !IsLeaderPawnRole(role);
    }

    private static bool IsLeaderPawnRole(FactionPawnRoleDraft role)
    {
        return role?.IsFactionLeader == true;
    }

    private static bool IsCombatCapableXenotype(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        return def == null || def.canGenerateAsCombatant;
    }

    private static int RolePsycastLevel(FactionPawnRoleDraft role)
    {
        if (role == null)
        {
            return 0;
        }
        if (role.psycastProfile == PawnRolePsycastProfile.Custom)
        {
            return Math.Max(0, Math.Min(6, role.psycastPsylinkLevel));
        }
        return PsycastLevelForProfile(role.psycastProfile);
    }

    private static int PsycastLevelForProfile(PawnRolePsycastProfile profile)
    {
        return profile switch
        {
            PawnRolePsycastProfile.Psylink1 => 1,
            PawnRolePsycastProfile.Psylink2 => 2,
            PawnRolePsycastProfile.Psylink3 => 3,
            PawnRolePsycastProfile.Psylink4 => 4,
            PawnRolePsycastProfile.Psylink5 => 5,
            PawnRolePsycastProfile.Psylink6 => 6,
            _ => 0
        };
    }

    private static bool PsycastPathHasAbilities(AbilityCategoryDef category, int maxLevel)
    {
        return category != null
            && DefDatabase<AbilityDef>.AllDefsListForReading.Any(def => def != null && def.IsPsycast && def.category == category && def.level <= maxLevel);
    }

    private bool DraftSupportsRoyalTitles()
    {
        return CurrentDraftSupportsRoyalTitles();
    }

    private bool CurrentDraftSupportsRoyalTitles()
    {
        if (!ModsConfig.RoyaltyActive)
        {
            return false;
        }

        return FactionDefSupportsRoyalTitles(draft?.outputDefName)
            || FactionDefSupportsRoyalTitles(draft?.sourceDefName);
    }

    private static bool FactionDefSupportsRoyalTitles(string defName)
    {
        FactionDef def = string.IsNullOrWhiteSpace(defName) ? null : DefDatabase<FactionDef>.GetNamedSilentFail(defName);
        return def?.HasRoyalTitles == true;
    }

    private IEnumerable<RoyalTitleDef> RoyalTitlesForDraft()
    {
        FactionDef factionDef = !string.IsNullOrWhiteSpace(draft?.outputDefName)
            ? DefDatabase<FactionDef>.GetNamedSilentFail(draft.outputDefName)
            : null;
        if (factionDef?.HasRoyalTitles != true && !string.IsNullOrWhiteSpace(draft?.sourceDefName))
        {
            factionDef = DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
        }

        return factionDef?.RoyalTitlesAllInSeniorityOrderForReading ?? Enumerable.Empty<RoyalTitleDef>();
    }

    private string MissingLeaderWarningText()
    {
        return draft?.roles?.Count > 0
               && !draft.roles.Any(role =>
                   role != null && (role.IsFactionLeader
                   || draft.fixedLeaderRoleBindings.Any(binding =>
                       !string.IsNullOrWhiteSpace(binding?.roleId)
                       && string.Equals(binding.roleId.Trim(), role.id, StringComparison.OrdinalIgnoreCase))))
            ? "Warning: No faction leader selected."
            : string.Empty;
    }

}
