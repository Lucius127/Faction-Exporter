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
    private void DrawTextEdit(float width, ref float y, string label, ref string value)
    {
        Widgets.Label(new Rect(0f, y, 150f, 28f), label);
        value = Widgets.TextField(new Rect(160f, y, width - 160f, 28f), value ?? string.Empty);
        y += 34f;
    }

    private void DrawDescriptionEdit(float width, ref float y)
    {
        Widgets.Label(new Rect(0f, y, 150f, 28f), "Description");
        float height = DescriptionEditHeight(width);
        Rect fieldRect = new Rect(160f, y, width - 160f, height);
        GUI.SetNextControlName("FactionExporterDraftDescription");
        draft.description = Widgets.TextArea(fieldRect, draft.description ?? string.Empty, readOnly: false);
        y += height + 8f;
    }

    private float DescriptionEditHeight(float width)
    {
        float textWidth = Math.Max(80f, width - 160f);
        float textHeight = Text.CalcHeight(draft?.description ?? string.Empty, textWidth);
        return Math.Max(92f, textHeight + 18f);
    }

    private void DrawTechLevelEdit(float width, ref float y)
    {
        Widgets.Label(new Rect(0f, y, 150f, 28f), "Tech level");
        if (Widgets.ButtonText(new Rect(160f, y, width - 160f, 28f), draft.techLevel.ToString(), true, true, true))
        {
            List<FloatMenuOption> options = Enum.GetValues(typeof(TechLevel)).Cast<TechLevel>()
                .Where(level => level != TechLevel.Undefined)
                .Select(level => new FloatMenuOption(level.ToString(), delegate
                {
                    InvalidateValidation();
                    draft.SetTechLevel(level);
                }))
                .ToList();
            Find.WindowStack.Add(new FloatMenu(options));
        }
        y += 34f;
    }

    private void DrawBoolEdit(float width, ref float y, string label, ref bool value)
    {
        Widgets.CheckboxLabeled(new Rect(160f, y, width - 160f, 28f), label, ref value, false, null, null, false, false);
        y += 30f;
    }

    private void DrawFloatEdit(float width, ref float y, string label, ref float value, ref string buffer, float min, float max)
    {
        Widgets.Label(new Rect(0f, y, 150f, 28f), label);
        Widgets.TextFieldNumeric(new Rect(160f, y, width - 160f, 28f), ref value, ref buffer, min, max);
        y += 34f;
    }

    private void DrawIntEdit(float width, ref float y, string label, ref int value, ref string buffer, int min, int max)
    {
        Widgets.Label(new Rect(0f, y, 150f, 28f), label);
        Widgets.TextFieldNumeric(new Rect(160f, y, width - 160f, 28f), ref value, ref buffer, min, max);
        y += 34f;
    }

    private static void DrawValidation(float width, ref float y, FactionValidationResult validation, bool showStatus = true)
    {
        IReadOnlyList<FactionValidationIssue> errors = validation?.Errors ?? Array.Empty<FactionValidationIssue>();
        GUI.color = errors.Count == 0 ? new Color(0.55f, 0.9f, 0.55f) : new Color(1f, 0.45f, 0.45f);
        if (showStatus)
        {
            Widgets.Label(new Rect(0f, y, width, 24f), errors.Count == 0 ? "Ready to export." : "Export");
            y += 26f;
        }
        GUI.color = Color.white;

        foreach (FactionValidationIssue issue in errors)
        {
            float messageHeight = Math.Max(22f, WrappedTextHeight("Could not export - " + issue.Message, width - 18f));
            GUI.color = new Color(1f, 0.45f, 0.45f);
            Widgets.Label(new Rect(18f, y, width - 18f, messageHeight), "Could not export - " + issue.Message);
            GUI.color = Color.white;
            y += messageHeight + 2f;
        }
        foreach (FactionValidationIssue issue in validation?.Warnings ?? Array.Empty<FactionValidationIssue>())
        {
            float height = Math.Max(22f, WrappedTextHeight("Warning: " + issue.Message, width - 18f));
            GUI.color = new Color(1f, 0.72f, 0.45f);
            Widgets.Label(new Rect(18f, y, width - 18f, height), "Warning: " + issue.Message);
            GUI.color = Color.white;
            y += height + 2f;
        }
    }

    private static float ValidationHeight(float width, FactionValidationResult validation)
    {
        float height = 26f;
        foreach (FactionValidationIssue issue in validation?.Errors ?? Array.Empty<FactionValidationIssue>())
        {
            height += Math.Max(22f, WrappedTextHeight("Could not export - " + issue.Message, width - 18f)) + 2f;
        }
        foreach (FactionValidationIssue issue in validation?.Warnings ?? Array.Empty<FactionValidationIssue>())
            height += Math.Max(22f, WrappedTextHeight("Warning: " + issue.Message, width - 18f)) + 2f;
        return height;
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
    }

}
