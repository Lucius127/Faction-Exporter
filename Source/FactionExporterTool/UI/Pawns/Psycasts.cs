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
    private void DrawRolePsycastEditor(float x, float width, ref float y, FactionPawnRoleDraft role)
    {
        Widgets.Label(new Rect(x, y, 150f, 28f), "Psycasting");
        if (Widgets.ButtonText(new Rect(x + 160f, y, Math.Max(160f, width - 160f), 28f), PsycastProfileLabel(role.psycastProfile), true, true, true))
        {
            ShowPsycastProfileMenu(role);
        }
        y += 34f;

        if (role.psycastProfile != PawnRolePsycastProfile.Template && role.psycastProfile != PawnRolePsycastProfile.None)
        {
            if (role.psycastProfile == PawnRolePsycastProfile.Custom)
            {
                Widgets.Label(new Rect(x + 12f, y + 4f, 112f, 24f), "Psylink level");
                Widgets.TextFieldNumeric(new Rect(x + 124f, y, 82f, 28f), ref role.psycastPsylinkLevel, ref role.psycastPsylinkLevelBuffer, 0, 6);
                y += 34f;
            }

            DrawStringChoiceListEditorAt(x, width, ref y, "Psycast paths", role.psycastPathCategoryDefNames, () => ShowAddPsycastPathMenu(role), PsycastPathLabel);
            y += 8f;
            DrawStringChoiceListEditorAt(x, width, ref y, "Selected psycasts", role.psycastAbilityDefNames, () => ShowAddPsycastAbilityMenu(role), PsycastAbilityLabel, "Selected psycasts replace the abilities granted by paths.");
            y += 10f;
        }

        if (!VpeCompatibility.IsActive && !role.vpePsycastsEnabled)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "Enable Vanilla Psycasts Expanded to use its paths.");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        bool vpeEnabled = role.vpePsycastsEnabled;
        Widgets.CheckboxLabeled(new Rect(x, y, width, 28f), "Vanilla Psycasts Expanded", ref vpeEnabled, false, null, null, false, false);
        if (vpeEnabled != role.vpePsycastsEnabled)
        {
            InvalidateValidation();
            if (vpeEnabled && !VpeCompatibility.IsActive)
            {
                Messages.Message("Enable Vanilla Psycasts Expanded to use these settings.", MessageTypeDefOf.RejectInput, false);
            }
            else
            {
                role.vpePsycastsEnabled = vpeEnabled;
                if (vpeEnabled)
                {
                    role.psycastProfile = PawnRolePsycastProfile.None;
                    role.psycastPsylinkLevel = 0;
                    role.psycastPsylinkLevelBuffer = "0";
                }
            }
        }
        y += 34f;

        if (!role.vpePsycastsEnabled)
        {
            return;
        }

        int maximumLevel = VpeCompatibility.MaximumLevel;
        Widgets.Label(new Rect(x + 12f, y + 4f, 132f, 24f), "VPE psylink level");
        Widgets.TextFieldNumeric(new Rect(x + 144f, y, 82f, 28f), ref role.vpePsylinkLevel, ref role.vpePsylinkLevelBuffer, 1, maximumLevel);
        Widgets.Label(new Rect(x + 234f, y + 4f, width - 234f, 24f), "maximum " + maximumLevel);
        y += 34f;

        DrawStringChoiceListEditorAt(x, width, ref y, "VPE paths", role.vpePathDefNames, () => ShowAddVpePathMenu(role), VpePathLabel, "Unlocks the selected paths. Choose their psycasts below.");
        y += 8f;
        DrawStringChoiceListEditorAt(x, width, ref y, "Selected VPE psycasts", role.vpeAbilityDefNames, () => ShowAddVpeAbilityMenu(role), VpeAbilityLabel, "Choose abilities from the selected paths. Earlier required psycasts are included.");
        y += 8f;

        Widgets.Label(new Rect(x, y + 4f, 150f, 24f), "Meditation focus");
        string focusLabel = MeditationFocusLabel(role.meditationFocusDefName);
        if (DefDatabase<MeditationFocusDef>.GetNamedSilentFail(role.meditationFocusDefName)?.requiresRoyalTitle == true)
        {
            TipIfPresent(new Rect(x + 160f, y, Math.Max(160f, width - 160f), 28f), "Requires a royal title.");
        }
        if (Widgets.ButtonText(new Rect(x + 160f, y, Math.Max(160f, width - 160f), 28f), focusLabel, true, true, true))
        {
            ShowMeditationFocusMenu(role);
        }
        y += 34f;

        GUI.color = Color.gray;
        Widgets.Label(new Rect(x + 12f, y, width - 12f, 44f), "Choose a focus this pawn can use. Focuses bought with VPE points must be unlocked in-game.");
        GUI.color = Color.white;
        y += 48f;
    }
}
