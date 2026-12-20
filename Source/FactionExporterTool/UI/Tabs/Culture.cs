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
    private const string MemeCategoryHelpText = "Memes define beliefs and behavior.";
    private const string StructureCategoryHelpText = "A structure defines the ideology's foundation. Each ideology has one.";
    private const string MemeFilterHelpText = "Required choices always apply. Allowed limits the random choices for both memes and structures. Disallowed is inactive while Allowed has selections.";

    private void DrawCultureEditor(Rect rect)
    {
        draft.NormalizeCultureConflicts();
        float viewWidth = rect.width - 16f;
        float viewHeight = Math.Max(CultureEditorHeight(viewWidth), rect.height);
        Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float y = 0f;

        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Culture and ideology");
        GUI.color = Color.white;
        y += 32f;

        DrawDefNameListEditor(viewRect.width, ref y, "Allowed cultures", draft.allowedCultureDefNames, CultureLabel, ShowAddCultureMenu, CultureTooltipText);
        y += 8f;

        if (ModsConfig.IdeologyActive)
        {
            bool disallowedEditable = !draft.UsesAllowedMemeFilter;
            DrawCultureHelpText(viewRect.width, ref y, MemeFilterHelpText);
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Memes");
            y += 28f;
            DrawCultureHelpText(viewRect.width, ref y, MemeCategoryHelpText);
            DrawMemeDefNameListEditor(viewRect.width, ref y, "Required memes", draft.requiredMemeDefNames, MemeCategory.Normal, () => ShowAddMemeMenu(draft.requiredMemeDefNames, draft.EffectiveDisallowedMemeDefNames, MemeCategory.Normal));
            y += 8f;
            DrawMemeDefNameListEditor(viewRect.width, ref y, "Allowed memes", draft.allowedMemeDefNames, MemeCategory.Normal, () => ShowAddAllowedMemeMenu(MemeCategory.Normal));
            y += 8f;
            DrawMemeDefNameListEditor(viewRect.width, ref y, disallowedEditable ? "Disallowed memes" : "Disallowed memes (inactive)", draft.disallowedMemeDefNames, MemeCategory.Normal, () => ShowAddMemeMenu(draft.disallowedMemeDefNames, draft.requiredMemeDefNames, MemeCategory.Normal), disallowedEditable);
            y += 8f;
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Structures");
            y += 28f;
            DrawCultureHelpText(viewRect.width, ref y, StructureCategoryHelpText);
            DrawMemeDefNameListEditor(viewRect.width, ref y, "Required structure", draft.requiredMemeDefNames, MemeCategory.Structure, () => ShowAddMemeMenu(draft.requiredMemeDefNames, draft.EffectiveDisallowedMemeDefNames, MemeCategory.Structure));
            y += 8f;
            DrawMemeDefNameListEditor(viewRect.width, ref y, "Allowed structures", draft.allowedMemeDefNames, MemeCategory.Structure, () => ShowAddAllowedMemeMenu(MemeCategory.Structure));
            y += 8f;
            DrawMemeDefNameListEditor(viewRect.width, ref y, disallowedEditable ? "Disallowed structures" : "Disallowed structures (inactive)", draft.disallowedMemeDefNames, MemeCategory.Structure, () => ShowAddMemeMenu(draft.disallowedMemeDefNames, draft.requiredMemeDefNames, MemeCategory.Structure), disallowedEditable);
            y += 8f;
            DrawDefNameListEditor(viewRect.width, ref y, "Allowed styles", draft.styleCategoryDefNames, StyleCategoryLabel, () => ShowAddStyleCategoryMenu(draft.styleCategoryDefNames), StyleCategoryTooltipText);
            y += 8f;
            DrawDefNameListEditor(viewRect.width, ref y, "Disallowed precepts", draft.disallowedPreceptDefNames, PreceptLabel, ShowAddDisallowedPreceptMenu, PreceptTooltipText);
        }
        else
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewRect.width, 24f), "Enable Ideology to choose beliefs and structures.");
            GUI.color = Color.white;
            y += 32f;
        }

        Widgets.EndScrollView();
    }

    private float CultureEditorHeight(float width)
    {
        float height = 32f;
        height += DefNameListHeight(draft.allowedCultureDefNames);
        height += 8f;
        if (ModsConfig.IdeologyActive)
        {
            height += WrappedTextHeight(MemeFilterHelpText, width) + 8f;
            height += 28f + WrappedTextHeight(MemeCategoryHelpText, width) + 8f;
            height += MemeDefNameListHeight(draft.requiredMemeDefNames, MemeCategory.Normal) + 8f;
            height += MemeDefNameListHeight(draft.allowedMemeDefNames, MemeCategory.Normal) + 8f;
            height += MemeDefNameListHeight(draft.disallowedMemeDefNames, MemeCategory.Normal) + 8f;
            height += 28f + WrappedTextHeight(StructureCategoryHelpText, width) + 8f;
            height += MemeDefNameListHeight(draft.requiredMemeDefNames, MemeCategory.Structure) + 8f;
            height += MemeDefNameListHeight(draft.allowedMemeDefNames, MemeCategory.Structure) + 8f;
            height += MemeDefNameListHeight(draft.disallowedMemeDefNames, MemeCategory.Structure) + 8f;
            height += DefNameListHeight(draft.styleCategoryDefNames) + 8f;
            height += DefNameListHeight(draft.disallowedPreceptDefNames);
        }
        else
        {
            height += 32f;
        }
        return height;
    }

    private static void DrawCultureHelpText(float width, ref float y, string text)
    {
        float height = WrappedTextHeight(text, width);
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, height), text);
        GUI.color = Color.white;
        y += height + 8f;
    }

    private static float DefNameListHeight(List<string> values)
    {
        return 34f + Math.Max(1, values?.Count ?? 0) * 30f;
    }

    private static float MemeDefNameListHeight(List<string> values, MemeCategory category)
    {
        int count = values?.Count(value => MemeMatchesCategory(value, category)) ?? 0;
        return 34f + Math.Max(1, count) * 30f;
    }

    private void DrawDefNameListEditor(float width, ref float y, string title, List<string> values, Func<string, string> labelFunc, Action addAction, Func<string, string> tooltipFunc = null, string emptyLabel = "none")
    {
        Widgets.Label(new Rect(0f, y, width - 130f, 28f), title);
        if (Widgets.ButtonText(new Rect(width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            addAction();
        }
        y += 34f;

        if (values == null || values.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(16f, y, width - 16f, 24f), emptyLabel);
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < values.Count; i++)
        {
            Rect row = new Rect(12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Rect labelRect = new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f);
            Widgets.Label(labelRect, labelFunc(values[i]));
            TipIfPresent(labelRect, tooltipFunc?.Invoke(values[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                values.RemoveAt(i);
                i--;
            }
            y += 30f;
        }
    }

    private void DrawMemeDefNameListEditor(float width, ref float y, string title, List<string> values, MemeCategory category, Action addAction, bool editable = true)
    {
        Widgets.Label(new Rect(0f, y, width - 130f, 28f), title);
        if (Widgets.ButtonText(new Rect(width - 120f, y, 120f, 28f), "Add", true, false, editable))
        {
            addAction();
        }
        y += 34f;

        if (values == null || values.All(value => !MemeMatchesCategory(value, category)))
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(16f, y, width - 16f, 24f), "none");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        HashSet<string> duplicateLabels = DuplicateMemeLabels(values, category);
        for (int i = 0; i < values.Count; i++)
        {
            if (!MemeMatchesCategory(values[i], category))
            {
                continue;
            }

            Rect row = new Rect(12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Rect labelRect = new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f);
            Widgets.Label(labelRect, MemeLabel(values[i], duplicateLabels));
            TipIfPresent(labelRect, MemeTooltipText(values[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, editable))
            {
                values.RemoveAt(i);
                i--;
            }
            y += 30f;
        }
    }

    private static float StringChoiceListHeight(List<string> values)
    {
        return 34f + Math.Max(1, values?.Count ?? 0) * 30f;
    }

}
