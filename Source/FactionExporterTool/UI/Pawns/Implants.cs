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
    private void DrawRoleHealthEditor(float x, float width, ref float y, FactionPawnRoleDraft role)
    {
        Widgets.Label(new Rect(x, y, 150f, 28f), "Health and implants");
        if (Widgets.ButtonText(new Rect(x + 160f, y, Math.Max(160f, width - 160f), 28f), HealthProfileLabel(role.healthProfile), true, true, true))
        {
            ShowHealthProfileMenu(role);
        }
        y += 34f;

        if (role.healthProfile != PawnRoleHealthProfile.Custom)
        {
            if (Widgets.ButtonText(new Rect(x, y, width, 28f), "Choose specific bionics and implants…"))
            {
                role.healthProfile = PawnRoleHealthProfile.Custom;
                role.augmentChance = 0f;
                role.augmentChanceBuffer = "0";
                InvalidateValidation();
                ShowAddAugmentThingMenu(role.augmentRequiredThingDefNames);
            }
            y += 34f;
            return;
        }

        DrawStringChoiceListEditorAt(x, width, ref y, "Required implants", role.augmentRequiredThingDefNames, () => ShowAddAugmentThingMenu(role.augmentRequiredThingDefNames), AugmentThingLabel, "Add an implant twice to request two. Available body parts determine what can be installed.");
        y += 8f;

        float labelWidth = 112f;
        float fieldWidth = 82f;
        float chancePercent = Mathf.Clamp(role.augmentChance * 100f, 0f, 100f);
        Rect chanceLabelRect = new Rect(x + 12f, y + 4f, labelWidth, 24f);
        Widgets.Label(chanceLabelRect, "Chance");
        Widgets.TextFieldNumeric(new Rect(x + 12f + labelWidth, y, fieldWidth, 28f), ref chancePercent, ref role.augmentChanceBuffer, 0f, 100f);
        role.augmentChance = chancePercent / 100f;
        Widgets.Label(new Rect(x + 12f + labelWidth + fieldWidth + 8f, y + 4f, 24f, 24f), "%");
        TipIfPresent(new Rect(x + 12f, y, labelWidth + fieldWidth + 30f, 28f), "Chance of receiving optional implants.");
        Rect maxLabelRect = new Rect(x + 12f + labelWidth + fieldWidth + 46f, y + 4f, 80f, 24f);
        Widgets.Label(maxLabelRect, "Max");
        Widgets.TextFieldNumeric(new Rect(x + 12f + labelWidth + fieldWidth + 92f, y, fieldWidth, 28f), ref role.augmentMaxAmount, ref role.augmentMaxAmountBuffer, 0, 20);
        TipIfPresent(new Rect(x + 12f + labelWidth + fieldWidth + 46f, y, 126f + fieldWidth, 28f), "Maximum optional implants per pawn.");
        y += 32f;

        Rect moneyLabelRect = new Rect(x + 12f, y + 4f, labelWidth, 24f);
        Widgets.Label(moneyLabelRect, "Implant budget");
        Widgets.TextFieldNumeric(new Rect(x + 12f + labelWidth, y, fieldWidth, 28f), ref role.augmentMoneyMin, ref role.augmentMoneyMinBuffer, 0f, 999999f);
        Widgets.Label(new Rect(x + 12f + labelWidth + fieldWidth + 8f, y + 4f, 18f, 24f), "to");
        Widgets.TextFieldNumeric(new Rect(x + 12f + labelWidth + fieldWidth + 32f, y, fieldWidth, 28f), ref role.augmentMoneyMax, ref role.augmentMoneyMaxBuffer, 0f, 999999f);
        TipIfPresent(new Rect(x + 12f, y, labelWidth + fieldWidth * 2f + 50f, 28f), "Silver available for optional implants.");
        if (role.augmentMoneyMax < role.augmentMoneyMin)
        {
            role.augmentMoneyMax = role.augmentMoneyMin;
            role.augmentMoneyMaxBuffer = role.augmentMoneyMax.ToString("0.###");
        }
        y += 36f;

        DrawStringChoiceListEditorAt(x, width, ref y, "Allowed implant groups", role.augmentAllowedTags, () => ShowAddAugmentTagMenu(role.augmentAllowedTags, "Choose allowed implant group"), TagDisplayLabel, "Groups used to choose optional implants.");
        y += 8f;
        DrawStringChoiceListEditorAt(x, width, ref y, "Blocked implant groups", role.augmentDisallowedTags, () => ShowAddAugmentTagMenu(role.augmentDisallowedTags, "Choose blocked implant group"), TagDisplayLabel, "Groups excluded from optional implants.");
    }
}
