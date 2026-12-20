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
    private void ShowAddRoleSkillMenu(FactionPawnRoleDraft role)
    {
        HashSet<string> excluded = new HashSet<string>(role.skillRanges.Select(skill => skill.skillDefName));
        ShowRoleSkillMenu("Choose skill", excluded, def => role.skillRanges.Add(new PawnRoleSkillDraft(def.defName, 8, 12)));
    }

    private void ShowReplaceRoleSkillMenu(FactionPawnRoleDraft role, PawnRoleSkillDraft skill)
    {
        HashSet<string> excluded = new HashSet<string>(role.skillRanges.Where(other => other != skill).Select(other => other.skillDefName));
        ShowRoleSkillMenu("Choose skill", excluded, def => skill.skillDefName = def.defName);
    }

    private void ShowRoleSkillMenu(string title, HashSet<string> excluded, Action<SkillDef> selectAction)
    {
        List<SkillDef> choices = DefDatabase<SkillDef>.AllDefsListForReading
            .Where(def => def != null && (excluded == null || !excluded.Contains(def.defName)))
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            title,
            choices,
            PlayerFacingDefLabel,
            def => string.Empty,
            selectAction,
            "No skills available");
    }

    private void ShowAddRoleTraitMenu(List<PawnRoleTraitDraft> traits, bool forced)
    {
        HashSet<string> excluded = forced
            ? new HashSet<string>(traits.Select(trait => trait.traitDefName))
            : null;
        ShowRoleTraitMenu("Choose trait", excluded, def => traits.Add(new PawnRoleTraitDraft(def.defName, DefaultTraitDegree(def))));
    }

    private void ShowReplaceRoleTraitMenu(List<PawnRoleTraitDraft> traits, PawnRoleTraitDraft trait, bool forced)
    {
        HashSet<string> excluded = forced
            ? new HashSet<string>(traits.Where(other => other != trait).Select(other => other.traitDefName))
            : null;
        ShowRoleTraitMenu("Choose trait", excluded, def =>
        {
            trait.traitDefName = def.defName;
            trait.degree = DefaultTraitDegree(def);
            trait.SyncBuffer();
        });
    }

    private void ShowRoleTraitMenu(string title, HashSet<string> excluded, Action<TraitDef> selectAction)
    {
        List<TraitDef> choices = DefDatabase<TraitDef>.AllDefsListForReading
            .Where(def => def != null && (excluded == null || !excluded.Contains(def.defName)))
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            title,
            choices,
            PlayerFacingDefLabel,
            def => string.Empty,
            selectAction,
            "No traits available");
    }

    private void ShowTraitDegreeMenu(PawnRoleTraitDraft trait)
    {
        TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(trait.traitDefName);
        if (def?.degreeDatas == null || def.degreeDatas.Count == 0)
        {
            return;
        }

        List<FloatMenuOption> options = def.degreeDatas
            .OrderBy(data => data.degree)
            .Select(data => new FloatMenuOption(TraitDegreeChoiceLabel(def, data.degree), delegate
            {
                InvalidateValidation();
                trait.degree = data.degree;
                trait.SyncBuffer();
            }))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static int DefaultTraitDegree(TraitDef def)
    {
        return def?.degreeDatas?.FirstOrDefault()?.degree ?? 0;
    }

    private static bool HasTraitDegreeChoices(string traitDefName)
    {
        TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(traitDefName);
        return def?.degreeDatas != null && def.degreeDatas.Count > 1;
    }

    private static string TraitDegreeLabel(PawnRoleTraitDraft trait)
    {
        TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(trait.traitDefName);
        return def == null ? "level " + trait.degree : TraitDegreeChoiceLabel(def, trait.degree);
    }

    private static string TraitDegreeChoiceLabel(TraitDef def, int degree)
    {
        TraitDegreeData data = def?.degreeDatas?.FirstOrDefault(item => item.degree == degree);
        string label = string.IsNullOrWhiteSpace(data?.label) ? "level " + degree : data.label.CapitalizeFirst();
        return label + " (" + degree + ")";
    }
}
