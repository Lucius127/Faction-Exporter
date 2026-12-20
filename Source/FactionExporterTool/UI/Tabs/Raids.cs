using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private const string RaidRosterHelp = "Choose from your combat pawn types. Weights are relative within each group, not percentages; raid points and strategy also affect selection. A weight of 0 excludes that pawn.";
    private const string CombatRosterHelp = "This also affects ambushes and other events using the faction's combat roster. Settlement and caravan rosters keep their own settings.";
    private const string CombatRosterNote = "Used for raids, ambushes, and other combat encounters.";
    private const string RaidWeightNote = "Higher weights make a pawn more likely. A weight of 0 excludes it.";

    private void DrawRaidRoster(float width, ref float y)
    {
        bool enabled = draft.customizeRaidRoster;
        float contextY = y;
        DrawBehaviorHelp(width, ref y, CombatRosterNote);
        TooltipHandler.TipRegion(new Rect(0f, contextY, width, y - contextY - 8f), CombatRosterHelp);
        DrawBehaviorToggle(width, ref y, "Choose pawns and weights", ref enabled);
        if (enabled != draft.customizeRaidRoster)
        {
            draft.SetCustomRaidRoster(enabled);
            InvalidateValidation();
        }
        if (!enabled) return;

        float helpY = y;
        DrawBehaviorHelp(width, ref y, RaidWeightNote);
        TooltipHandler.TipRegion(new Rect(0f, helpY, width, y - helpY - 8f), RaidRosterHelp);

        Widgets.Label(new Rect(0f, y, 40f, 24f), "Use");
        Widgets.Label(new Rect(40f, y, width - 140f, 24f), "Pawn type");
        Widgets.Label(new Rect(width - 90f, y, 90f, 24f), "Weight");
        y += 28f;
        if (draft.roles.Count == 0)
        {
            float emptyHeight = Math.Max(28f, WrappedTextHeight("Add combat pawn types on the Pawns tab.", width));
            Widgets.Label(new Rect(0f, y, width, emptyHeight), "Add combat pawn types on the Pawns tab.");
            y += emptyHeight + 6f;
        }
        foreach (FactionPawnRoleDraft role in draft.roles)
        {
            bool eligible = FactionTechPreset.IsCombatPawnType(role.pawnType);
            bool oldAllowed = role.raidAllowed;
            float oldWeight = role.raidWeight;
            bool oldEnabled = GUI.enabled;
            string label = string.IsNullOrWhiteSpace(role.label) ? role.pawnType : role.label;
            Rect choice = new Rect(0f, y, width - 100f, 28f);
            Widgets.DrawHighlightIfMouseover(choice);
            Widgets.Checkbox(new Vector2(0f, y + 2f), ref role.raidAllowed, disabled: !oldEnabled || !(eligible || role.raidAllowed));
            Rect labelRect = new Rect(40f, y + 4f, width - 140f, 24f);
            Widgets.Label(labelRect, label.Truncate(labelRect.width));
            if (oldEnabled && (eligible || role.raidAllowed) && Widgets.ButtonInvisible(labelRect)) role.raidAllowed = !role.raidAllowed;
            TooltipHandler.TipRegion(choice, eligible ? label : "Choose a combat type for this pawn on the Pawns tab before allowing it in raids.");
            GUI.enabled = oldEnabled && eligible && role.raidAllowed;
            Widgets.TextFieldNumeric(new Rect(width - 90f, y, 90f, 28f), ref role.raidWeight, ref role.raidWeightBuffer, 0f, 9999f);
            GUI.enabled = oldEnabled;
            if (oldAllowed != role.raidAllowed || oldWeight != role.raidWeight) InvalidateValidation();
            y += 34f;
        }
        y += 8f;
    }

    private float RaidRosterHeight(float width)
    {
        return WrappedTextHeight(CombatRosterNote, width) + 8f + 34f + (draft.customizeRaidRoster
            ? WrappedTextHeight(RaidWeightNote, width) + 8f + 28f
                + (draft.roles.Count == 0 ? Math.Max(28f, WrappedTextHeight("Add combat pawn types on the Pawns tab.", width)) + 6f : draft.roles.Count * 34f) + 8f
            : 0f);
    }

    private string RaidRosterSummary() => draft.customizeRaidRoster
        ? draft.roles.Count(role => role.raidAllowed && role.raidWeight > 0f && FactionTechPreset.IsCombatPawnType(role.pawnType)) + " allowed (custom combat roster)"
        : "Automatic (template roster)";
}
