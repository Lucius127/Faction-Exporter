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
    private void DrawLoadoutEditor(Rect rect)
    {
        draft.EnsureGameplayDrafts();
        float viewWidth = rect.width - 16f;
        float viewHeight = Math.Max(LoadoutEditorHeight(), rect.height);
        Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, viewRect.width, 44f), "Create weapon and apparel lists, then assign them to pawn types.");
        GUI.color = Color.white;
        y += 52f;

        DrawLoadoutList(viewRect.width, ref y);
        y += 8f;

        PawnLoadoutDraft loadout = SelectedLoadout();
        if (loadout == null)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "No loadout selected.");
            GUI.color = Color.white;
            Widgets.EndScrollView();
            return;
        }

        DrawTextEdit(viewRect.width, ref y, "Loadout name", ref loadout.label);
        DrawStringChoiceListEditor(viewRect.width, ref y, "Weapon groups", loadout.weaponTags, () => ShowAddWeaponTagMenu(loadout.weaponTags), TagDisplayLabel);
        y += 8f;
        DrawStringChoiceListEditor(viewRect.width, ref y, "Clothing groups", loadout.apparelTags, () => ShowAddApparelTagMenu(loadout.apparelTags), TagDisplayLabel);

        Widgets.EndScrollView();
    }

    private float LoadoutEditorHeight()
    {
        draft.EnsureGameplayDrafts();
        PawnLoadoutDraft loadout = SelectedLoadout();
        return 52f
            + LoadoutListHeight() + 8f
            + 34f
            + StringChoiceListHeight(loadout?.weaponTags) + 8f
            + StringChoiceListHeight(loadout?.apparelTags);
    }

    private void DrawLoadoutList(float width, ref float y)
    {
        Widgets.Label(new Rect(0f, y, width - 230f, 28f), "Loadouts");
        if (Widgets.ButtonText(new Rect(width - 220f, y, 110f, 28f), "Add loadout", true, false, true))
        {
            PawnLoadoutDraft loadout = new PawnLoadoutDraft(UniqueLoadoutId("loadout"), "New loadout");
            draft.loadouts.Add(loadout);
            selectedLoadoutId = loadout.id;
        }

        PawnLoadoutDraft selected = SelectedLoadout();
        GUI.enabled = selected != null && draft.loadouts.Count > 1;
        if (Widgets.ButtonText(new Rect(width - 104f, y, 104f, 28f), "Remove", true, false, true))
        {
            string removedId = selected.id;
            draft.RemoveLoadout(selected);
            selectedLoadoutId = draft.loadouts.FirstOrDefault(loadout => loadout.id != removedId)?.id
                ?? draft.FindOrCreateDefaultLoadout().id;
        }
        GUI.enabled = true;
        y += 34f;

        for (int i = 0; i < draft.loadouts.Count; i++)
        {
            PawnLoadoutDraft loadout = draft.loadouts[i];
            Rect row = new Rect(12f, y, width - 12f, 28f);
            if (loadout.id == selectedLoadoutId)
            {
                Widgets.DrawHighlightSelected(row);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(row);
            }

            string roleCount = draft.roles.Count(role => role.loadoutId == loadout.id).ToString();
            DrawSingleLineLabel(new Rect(row.x + 4f, row.y + 4f, row.width - 90f, 22f), LoadoutLabel(loadout.id));
            GUI.color = Color.gray;
            Widgets.Label(new Rect(row.xMax - 84f, row.y + 4f, 80f, 22f), roleCount + " types");
            GUI.color = Color.white;
            if (Widgets.ButtonInvisible(row, true))
            {
                selectedLoadoutId = loadout.id;
            }
            y += 32f;
        }
    }

    private float LoadoutListHeight()
    {
        return 34f + Math.Max(1, draft?.loadouts?.Count ?? 0) * 32f;
    }

    private PawnLoadoutDraft SelectedLoadout()
    {
        if (draft == null)
        {
            return null;
        }

        draft.EnsureGameplayDrafts();
        PawnLoadoutDraft selected = draft.loadouts.FirstOrDefault(loadout => loadout.id == selectedLoadoutId);
        if (selected == null)
        {
            selected = draft.FindOrCreateDefaultLoadout();
            selectedLoadoutId = selected.id;
        }
        return selected;
    }

    private string UniqueLoadoutId(string seed)
    {
        string cleaned = new string((seed ?? "loadout").Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "loadout";
        }

        string candidate = cleaned;
        int index = 2;
        while (draft.loadouts.Any(loadout => loadout.id == candidate))
        {
            candidate = cleaned + index;
            index++;
        }
        return candidate;
    }

    private string LoadoutLabel(string id)
    {
        PawnLoadoutDraft loadout = draft?.loadouts?.FirstOrDefault(item => item.id == id);
        if (loadout == null)
        {
            return "Default loadout";
        }
        return string.IsNullOrWhiteSpace(loadout.label) ? loadout.id : loadout.label;
    }

    private void ShowLoadoutMenu(FactionPawnRoleDraft role)
    {
        draft.EnsureGameplayDrafts();
        List<FloatMenuOption> options = draft.loadouts
            .Select(loadout => new FloatMenuOption(LoadoutLabel(loadout.id), delegate
            {
                InvalidateValidation();
                role.loadoutId = loadout.id;
                selectedLoadoutId = loadout.id;
            }))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

}
