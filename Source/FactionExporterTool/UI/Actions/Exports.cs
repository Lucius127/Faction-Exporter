using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private void DrawExportActions(Rect rect)
    {
        if (Widgets.ButtonText(new Rect(rect.xMax - 200f, rect.y, 200f, 30f), "Edit exported faction"))
            ShowEditExportMenu();
        if (draft != null && Widgets.ButtonText(new Rect(rect.xMax - 350f, rect.y, 140f, 30f), "Create a copy"))
        {
            OpenDraft(draft.CreateCopy());
            lastExportMessage = "Enter a new faction ID before exporting the copy.";
        }
    }

    private void ShowEditExportMenu()
    {
        try
        {
            Find.WindowStack.Add(new SimpleChoicePickerWindow<ExportedFaction>(
                "Edit exported faction", FactionExportXmlWriter.ListEditableExports(),
                export => export.DisplayLabel, ChooseExportDraft, "No local faction exports found."));
        }
        catch (Exception ex) { ReportEditFailure(ex); }
    }

    private void ChooseExportDraft(ExportedFaction export)
    {
        try
        {
            List<SavedDraftInfo> matches = FactionExportXmlWriter.DraftsForExport(export);
            if (matches.Count == 0)
            {
                Find.WindowStack.Add(new Dialog_MessageBox("No saved editing data was found for " + export.Label
                    + ". This export cannot be reopened for editing."));
                return;
            }
            if (matches.Count == 1)
            {
                LoadExportDraft(export, matches[0]);
                return;
            }
            Find.WindowStack.Add(new SimpleChoicePickerWindow<SavedDraftInfo>(
                "Choose the original saved draft", matches,
                info => info.DisplayLabel + " — " + File.GetLastWriteTime(info.Path).ToString("g"),
                info => LoadExportDraft(export, info), "No matching saved drafts found."));
        }
        catch (Exception ex) { ReportEditFailure(ex); }
    }

    private void LoadExportDraft(ExportedFaction export, SavedDraftInfo info)
    {
        try
        {
            FactionExportDraft loaded = FactionDraftFileStore.Load(info.Path);
            FactionExportXmlWriter.BindDraftToExport(loaded, export);
            ConfirmDraftReplacement(() =>
            {
                OpenDraft(loaded);
                lastExportMessage = "Editing " + export.Label + ".";
            });
        }
        catch (Exception ex) { ReportEditFailure(ex); }
    }

    private void ConfirmDraftReplacement(Action replace)
    {
        if (draft == null) replace();
        else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            "Replace the current draft? Unsaved changes will be lost.", replace, destructive: true));
    }

    private void OpenDraft(FactionExportDraft replacement)
    {
        draft = replacement;
        InvalidateValidation();
        SyncDraftBuffers();
        selectedPreset = SourceFactionDefForDraft() ?? GetBaseFactionTemplates().FirstOrDefault();
        draftSection = DraftSection.Identity;
        detailScroll = Vector2.zero;
        selectedLoadoutId = null;
        lastExportMessage = string.Empty;
    }

    private void ReportEditFailure(Exception ex)
    {
        lastExportMessage = ActionFailureMessage("open export for editing", ex, "an export or draft file");
        Log.Error("[FactionExporterTool] " + lastExportMessage + "\n" + ex);
        Messages.Message(lastExportMessage, MessageTypeDefOf.NegativeEvent, false);
    }
}
