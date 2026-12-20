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
    private void DrawRoleXenotypeEditor(float x, float width, ref float y, FactionPawnRoleDraft role)
    {
        if (!ModsConfig.BiotechActive) return;
        Widgets.Label(new Rect(x, y, width - 200f, 28f), "Allowed xenotypes");
        bool overrideXenotypes = role.overrideXenotypes;
        Widgets.CheckboxLabeled(new Rect(x + width - 190f, y, 190f, 28f), "Override template", ref overrideXenotypes, false, null, null, false, false);
        role.overrideXenotypes = overrideXenotypes;
        y += 34f;

        if (!role.overrideXenotypes)
        {
            DrawTemplateDefaultLabel(x, width, ref y);
            return;
        }

        if (Widgets.ButtonText(new Rect(x + width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            ShowAddRoleXenotypeMenu(role);
        }
        y += 34f;

        if (role.allowedXenotypeDefNames.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(x + 16f, y, width - 16f, 24f), "none selected");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < role.allowedXenotypeDefNames.Count; i++)
        {
            Rect row = new Rect(x + 12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f), XenotypeLabel(role.allowedXenotypeDefNames[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                role.allowedXenotypeDefNames.RemoveAt(i);
                i--;
            }
            y += 30f;
        }
    }
}
