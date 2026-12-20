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
    private void DrawBottomControls(Rect rect)
    {
        if (draft == null)
        {
            GUI.enabled = selectedPreset != null;
            float createX = rect.x + (LeftWidth - 160f) * 0.5f;
            if (Widgets.ButtonText(new Rect(createX, rect.y, 160f, rect.height), "Create draft", true, false, true))
            {
                CreateDraftFromTemplate(selectedPreset);
            }
            GUI.enabled = true;
        }

        float x = rect.xMax - 330f;

        if (Widgets.ButtonText(new Rect(x, rect.y, 100f, rect.height), "Load draft", true, false, true))
        {
            ShowLoadDraftMenu();
        }
        x += 110f;

        GUI.enabled = draft != null;
        if (Widgets.ButtonText(new Rect(x, rect.y, 100f, rect.height), "Save draft", true, false, true))
        {
            SaveCurrentDraft();
        }
        x += 110f;

        if (Widgets.ButtonText(new Rect(x, rect.y, 110f, rect.height), "Discard draft", true, false, true))
        {
            InvalidateValidation();
            draft = null;
            draftSection = DraftSection.Identity;
            lastExportMessage = string.Empty;
        }
        GUI.enabled = true;

    }

    private void SaveCurrentDraft()
    {
        if (draft == null)
        {
            return;
        }

        try
        {
            FactionDraftFileStore.Save(draft);
            lastExportMessage = "Faction draft saved.";
            Messages.Message("Faction draft saved.", MessageTypeDefOf.PositiveEvent, false);
        }
        catch (Exception ex)
        {
            lastExportMessage = ActionFailureMessage("save draft", ex, "draft file");
            Log.Error("[FactionExporterTool] " + lastExportMessage + "\n" + ex);
            Messages.Message(lastExportMessage, MessageTypeDefOf.NegativeEvent, false);
        }
    }

    private void ShowLoadDraftMenu()
    {
        List<SavedDraftInfo> drafts = FactionDraftFileStore.ListDrafts();
        Find.WindowStack.Add(new SimpleChoicePickerWindow<SavedDraftInfo>(
            "Load saved faction draft",
            drafts,
            draftInfo => draftInfo.DisplayLabel,
            LoadSavedDraft,
            "No saved faction drafts found"));
    }

    private void LoadSavedDraft(SavedDraftInfo draftInfo)
    {
        if (draftInfo == null)
        {
            return;
        }

        try
        {
            FactionExportDraft loaded = FactionDraftFileStore.Load(draftInfo.Path);
            ConfirmDraftReplacement(() =>
            {
                OpenDraft(loaded);
                lastExportMessage = "Faction draft loaded.";
                Messages.Message("Faction draft loaded.", MessageTypeDefOf.PositiveEvent, false);
            });
        }
        catch (Exception ex)
        {
            lastExportMessage = ActionFailureMessage("load draft", ex, "draft file");
            Log.Error("[FactionExporterTool] " + lastExportMessage + "\n" + ex);
            Messages.Message(lastExportMessage, MessageTypeDefOf.NegativeEvent, false);
        }
    }

    private void ExportDraft()
    {
        try
        {
            FactionExportResult result = FactionExportXmlWriter.Export(draft);
            lastExportMessage = "Exported " + draft.outputDefName + " to " + result.ModRoot
                + ". Editing draft saved. Restart RimWorld to load the changes.";
            if (result.Warnings.Count > 0)
            {
                lastExportMessage += "\n\n" + string.Join("\n", result.Warnings.Select(warning => "Warning: " + warning));
                foreach (string warning in result.Warnings)
                {
                    Log.Warning("[FactionExporterTool] " + warning);
                }
            }
            Messages.Message("Faction exported", MessageTypeDefOf.PositiveEvent, false);
        }
        catch (Exception ex)
        {
            lastExportMessage = ActionFailureMessage("export", ex, "an export or template file");
            Log.Error("[FactionExporterTool] " + lastExportMessage + "\n" + ex);
            Messages.Message(lastExportMessage, MessageTypeDefOf.NegativeEvent, false);
        }
        finally { InvalidateValidation(); }
    }

    private void CreateDraftFromTemplate(FactionDef preset)
    {
        if (preset == null)
        {
            return;
        }

        selectedPreset = preset;
        InvalidateValidation();
        draft = IsBlankTemplateChoice(preset)
            ? FactionExportDraft.CreateBlank()
            : FactionExportDraft.FromTemplate(preset);
        SyncDraftBuffers();
        draftSection = DraftSection.Identity;
        detailScroll = Vector2.zero;
        lastExportMessage = string.Empty;
    }

    private void SyncDraftBuffers()
    {
        draft.EnsureGameplayDrafts();
        settlementWeightBuffer = draft.settlementGenerationWeight.ToString("0.###");
        requiredCountBuffer = draft.requiredCountAtGameStart.ToString();
        startingCountBuffer = draft.startingCountAtWorldCreation.ToString();
        maxConfigurableCountBuffer = draft.maxConfigurableAtWorldCreation.ToString();
        if (ModsConfig.BiotechActive && Mathf.Abs(draft.XenotypeTotalChance - 1f) <= 0.0001f
            && draft.xenotypeChances.All(entry => IsFiniteNonNegative(entry.chance)))
        {
            draft.NormalizeXenotypeChances();
        }
        else if (ModsConfig.BiotechActive)
        {
            foreach (XenotypeChanceDraft entry in draft.xenotypeChances)
            {
                if (IsFiniteNonNegative(entry.chance) && entry.chance <= 1f)
                    entry.chance = Mathf.RoundToInt(entry.chance * 100f) / 100f;
                entry.SyncBuffer();
            }
        }
        foreach (PawnGroupMakerDraft group in draft.pawnGroups)
        {
            group.SyncBuffers();
        }
        foreach (FactionPawnRoleDraft role in draft.roles)
        {
            role.SyncBuffer();
        }
    }

}
