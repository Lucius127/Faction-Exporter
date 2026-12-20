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
    private void DrawRoleSkillEditor(float x, float width, ref float y, FactionPawnRoleDraft role)
    {
        Widgets.Label(new Rect(x, y, width - 130f, 28f), "Skills");
        if (Widgets.ButtonText(new Rect(x + width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            ShowAddRoleSkillMenu(role);
        }
        y += 34f;

        if (role.skillRanges.Count == 0)
        {
            DrawTemplateDefaultLabel(x, width, ref y);
            return;
        }

        for (int i = 0; i < role.skillRanges.Count; i++)
        {
            PawnRoleSkillDraft skill = role.skillRanges[i];
            Rect row = new Rect(x + 12f, y, width - 12f, 28f);
            Widgets.DrawHighlightIfMouseover(row);

            float removeWidth = 76f;
            float fieldWidth = 52f;
            float labelWidth = 34f;
            float buttonWidth = Math.Max(130f, row.width - removeWidth - fieldWidth * 2f - labelWidth * 2f - 34f);
            if (Widgets.ButtonText(new Rect(row.x, row.y, buttonWidth, row.height), SkillLabel(skill.skillDefName), true, true, true))
            {
                ShowReplaceRoleSkillMenu(role, skill);
            }

            Widgets.Label(new Rect(row.x + buttonWidth + 8f, row.y + 4f, labelWidth, 24f), "Min");
            Widgets.TextFieldNumeric(new Rect(row.x + buttonWidth + labelWidth + 8f, row.y, fieldWidth, row.height), ref skill.min, ref skill.minBuffer, 0, 20);
            Widgets.Label(new Rect(row.x + buttonWidth + labelWidth + fieldWidth + 14f, row.y + 4f, labelWidth, 24f), "Max");
            Widgets.TextFieldNumeric(new Rect(row.x + buttonWidth + labelWidth * 2f + fieldWidth + 14f, row.y, fieldWidth, row.height), ref skill.max, ref skill.maxBuffer, 0, 20);
            if (skill.max < skill.min)
            {
                skill.max = skill.min;
                skill.maxBuffer = skill.max.ToString();
            }

            if (Widgets.ButtonText(new Rect(row.xMax - removeWidth, row.y, removeWidth, row.height), "Remove", true, false, true))
            {
                role.skillRanges.RemoveAt(i);
                i--;
            }
            y += 32f;
        }
    }

    private void DrawRoleTraitEditor(float x, float width, ref float y, string title, List<PawnRoleTraitDraft> traits, bool forced)
    {
        Widgets.Label(new Rect(x, y, width - 130f, 28f), title);
        if (Widgets.ButtonText(new Rect(x + width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            ShowAddRoleTraitMenu(traits, forced);
        }
        y += 34f;

        if (traits.Count == 0)
        {
            DrawTemplateDefaultLabel(x, width, ref y);
            return;
        }

        for (int i = 0; i < traits.Count; i++)
        {
            PawnRoleTraitDraft trait = traits[i];
            Rect row = new Rect(x + 12f, y, width - 12f, 28f);
            Widgets.DrawHighlightIfMouseover(row);

            float removeWidth = 76f;
            float degreeWidth = 150f;
            float buttonWidth = Math.Max(150f, row.width - removeWidth - degreeWidth - 18f);
            if (Widgets.ButtonText(new Rect(row.x, row.y, buttonWidth, row.height), TraitLabel(trait), true, true, true))
            {
                ShowReplaceRoleTraitMenu(traits, trait, forced);
            }

            Rect degreeRect = new Rect(row.x + buttonWidth + 8f, row.y, degreeWidth, row.height);
            if (HasTraitDegreeChoices(trait.traitDefName))
            {
                if (Widgets.ButtonText(degreeRect, TraitDegreeLabel(trait), true, true, true))
                {
                    ShowTraitDegreeMenu(trait);
                }
            }
            else
            {
                GUI.color = Color.gray;
                DrawSingleLineLabel(new Rect(degreeRect.x + 4f, degreeRect.y + 4f, degreeRect.width - 8f, 22f), forced ? "level 0" : "any level");
                GUI.color = Color.white;
            }

            if (Widgets.ButtonText(new Rect(row.xMax - removeWidth, row.y, removeWidth, row.height), "Remove", true, false, true))
            {
                traits.RemoveAt(i);
                i--;
            }
            y += 32f;
        }
    }
}
