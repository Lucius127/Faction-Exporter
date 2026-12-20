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
    private void DrawPawnKindsSummary(Rect rect)
    {
        draft.EnsureGameplayDrafts();
        FactionValidationResult validation = CurrentValidation(FactionValidationScope.Editor);
        float viewWidth = rect.width - 16f;
        float viewHeight = Math.Max(PawnKindsEditorHeight(viewWidth, validation), rect.height);
        Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Create this faction's pawn types.");
        GUI.color = Color.white;
        y += 32f;

        string leaderWarning = MissingLeaderWarningText();
        if (!string.IsNullOrWhiteSpace(leaderWarning))
        {
            GUI.color = new Color(1f, 0.72f, 0.45f);
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), leaderWarning);
            GUI.color = Color.white;
            y += 24f;
        }

        if (Widgets.ButtonText(new Rect(0f, y, 140f, 28f), "Add pawn type", true, false, true))
        {
            ShowAddPawnTypeMenu();
        }
        y += 38f;

        if (draft.roles.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(12f, y, viewRect.width - 12f, 24f), "No pawn types yet.");
            GUI.color = Color.white;
            y += 30f;
        }

        for (int i = 0; i < draft.roles.Count; i++)
        {
            DrawRoleEditor(viewRect.width, ref y, draft.roles[i], i, validation);
        }

        Widgets.EndScrollView();
    }

    private float PawnKindsEditorHeight(float width, FactionValidationResult validation)
    {
        draft.EnsureGameplayDrafts();
        float height = 32f + 38f + 8f;
        if (!string.IsNullOrWhiteSpace(MissingLeaderWarningText()))
        {
            height += 24f;
        }
        if (draft.roles.Count == 0)
        {
            return height + 34f;
        }
        height += draft.roles.Sum(role => RoleEditorHeight(width, role, validation));
        return height;
    }

    private void DrawRoleEditor(
        float width,
        ref float y,
        FactionPawnRoleDraft role,
        int index,
        FactionValidationResult validation)
    {
        float rowHeight = 104f;
        Rect row = new Rect(0f, y, width, rowHeight);
        Widgets.DrawMenuSection(row);
        Rect inner = row.ContractedBy(8f);
        float localY = inner.y;

        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inner.x, localY, inner.width - 190f, 28f), Blank(role.label));
        Text.Font = GameFont.Small;
        if (Widgets.ButtonText(new Rect(inner.xMax - 182f, localY, 94f, 28f), "Edit pawn"))
            Find.WindowStack.Add(new PawnKindEditorWindow(this, draft, role));
        if (Widgets.ButtonText(new Rect(inner.xMax - 80f, localY, 80f, 28f), "Remove", true, false, true))
        {
            RemovePawnRole(role);
            y += RoleEditorHeight(width, role, validation);
            return;
        }
        localY += 34f;

        GUI.color = Color.gray;
        DrawSingleLineLabel(new Rect(inner.x, localY, inner.width, 24f), Blank(role.pawnType) + "  ·  Spawn weight: " + role.commonality.ToString("0.###"));
        GUI.color = Color.white;
        localY += 28f;
        int issueCount = ValidationIssuesForRole(role, validation).Count;
        Widgets.Label(new Rect(inner.x, localY, inner.width, 24f), issueCount > 0
            ? issueCount + (issueCount == 1 ? " setting needs attention." : " settings need attention.")
            : (role.exactWeapon ? "Selected weapons" : "Weapon groups") + "  ·  "
                + (role.exactApparel ? role.apparel.Count + (role.apparel.Count == 1 ? " apparel item" : " apparel items") : "Clothing groups"));

        y += RoleEditorHeight(width, role, validation);
    }

    private void RemovePawnRole(FactionPawnRoleDraft role)
    {
        if (role == null)
        {
            return;
        }

        string roleId = role.id?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(roleId))
        {
            draft.caravanGuardRoleIds.RemoveAll(value => string.Equals(value, roleId, StringComparison.OrdinalIgnoreCase));
            draft.fixedLeaderRoleBindings.RemoveAll(binding => string.Equals(binding?.roleId, roleId, StringComparison.OrdinalIgnoreCase));
            foreach (PawnGroupMakerDraft group in draft.pawnGroups)
            {
                group?.options?.RemoveAll(value => string.Equals(value?.roleId, roleId, StringComparison.OrdinalIgnoreCase));
                group?.traders?.RemoveAll(value => string.Equals(value?.roleId, roleId, StringComparison.OrdinalIgnoreCase));
                group?.carriers?.RemoveAll(value => string.Equals(value?.roleId, roleId, StringComparison.OrdinalIgnoreCase));
                group?.guards?.RemoveAll(value => string.Equals(value?.roleId, roleId, StringComparison.OrdinalIgnoreCase));
            }
        }

        draft.pawnRolesInitialized = true;
        draft.roles.Remove(role);
        InvalidateValidation();
    }

    private void ShowAddPawnTypeMenu()
    {
        ShowPawnTypePicker("Add pawn type", definition =>
        {
            FactionPawnRoleDraft role = draft.AddPawnType(definition);
            role.exactWeapon = role.exactApparel = true;
            Find.WindowStack.Add(new PawnKindEditorWindow(this, draft, role));
        });
    }

    private void ShowChangePawnTypeMenu(FactionPawnRoleDraft role)
    {
        ShowPawnTypePicker("Choose pawn type", definition => draft.ApplyPawnTypeDefinition(role, definition));
    }

    private void ShowPawnTypePicker(string title, Action<PawnTypeDefinition> selectAction)
    {
        List<PawnTypeDefinition> definitions = FactionTechPreset.PawnTypesForPreset(draft?.techPresetKey)
            .OrderBy(definition => definition.Group)
            .ThenBy(definition => definition.Label)
            .ToList();
        Find.WindowStack.Add(new SimpleChoicePickerWindow<PawnTypeDefinition>(
            title,
            definitions,
            definition => definition.Group + " - " + definition.Label,
            InvalidatingSelection(selectAction),
            "No pawn types are available"));
    }

}
