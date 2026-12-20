using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed partial class SourceChoicePickerWindow<T> : Window
{
    public override void WindowOnGUI()
    {
        base.WindowOnGUI();
        WindowSizing.Ensure(this, 480f, 360f);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!WindowSizing.Ensure(this, 480f, 360f)) return;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight), title);
        Text.Font = GameFont.Small;

        Rect body = new Rect(inRect.x, inRect.y + HeaderHeight + Gap, inRect.width, inRect.height - HeaderHeight - Gap);
        Widgets.DrawMenuSection(body);
        Rect inner = body.ContractedBy(8f);

        if (customAction != null)
        {
            if (Widgets.ButtonText(new Rect(inner.x, inner.y, inner.width, 30f), "Custom"))
            {
                Close();
                customAction();
                return;
            }
            inner.yMin += 38f;
        }

        Rect searchRect = new Rect(inner.x, inner.y, inner.width, SearchHeight);
        string oldSearchText = searchText ?? string.Empty;
        searchText = Widgets.TextField(searchRect, searchText ?? string.Empty);
        bool searchChanged = !string.Equals(oldSearchText, searchText ?? string.Empty, StringComparison.Ordinal);
        if (searchChanged)
        {
            scrollPosition = Vector2.zero;
        }

        float allItemsWidth = Math.Min(100f, (inner.width - Gap) / 2f);
        Rect sourceRect = new Rect(inner.x, searchRect.yMax + 6f, inner.width - allItemsWidth - Gap, 28f);
        if (Widgets.ButtonText(sourceRect, "Source: " + SelectedSourceLabel()))
        {
            ShowSourceMenu();
        }
        if (Widgets.ButtonText(new Rect(sourceRect.xMax + Gap, sourceRect.y, allItemsWidth, sourceRect.height), "All items"))
        {
            SelectSource(null);
        }

        List<PreparedChoice> filtered = CachedFilteredChoices();
        Rect countRect = new Rect(inner.x, sourceRect.yMax + 4f, inner.width, 20f);
        GUI.color = Color.gray;
        Widgets.Label(countRect, CountLabel(filtered));
        GUI.color = Color.white;

        Rect outRect = new Rect(inner.x, countRect.yMax + 4f, inner.width, inner.yMax - countRect.yMax - 4f);
        if (outRect.height <= 0f)
        {
            return;
        }
        float contentHeight = Math.Max(CachedFilteredHeight(filtered), outRect.height);
        scrollPosition.x = 0f;
        scrollPosition.y = Mathf.Clamp(scrollPosition.y, 0f, Math.Max(0f, contentHeight - outRect.height));
        Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

        if (groups.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), emptyLabel);
            GUI.color = Color.white;
            Widgets.EndScrollView();
            return;
        }

        DrawFlatChoices(viewRect, filtered, outRect.height);

        Widgets.EndScrollView();
    }

    private void DrawFlatChoices(Rect viewRect, List<PreparedChoice> choices, float visibleHeight)
    {
        if (choices == null || choices.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), "No matches");
            GUI.color = Color.white;
            return;
        }

        float visibleTop = scrollPosition.y;
        float visibleBottom = visibleTop + visibleHeight;
        bool includeSource = selectedSourceKey == null;
        float y = 0f;
        for (int i = 0; i < choices.Count; i++)
        {
            float rowHeight = ChoiceRowHeightFor(choices[i], includeSource);
            Rect row = new Rect(0f, y, viewRect.width, rowHeight - 2f);
            if (RowVisible(row, visibleTop, visibleBottom))
            {
                DrawChoiceRow(choices[i], i, row, includeSource);
            }
            y += rowHeight;
        }
    }

    private void DrawChoiceRow(PreparedChoice choice, int index, Rect row, bool includeSource)
    {
        if (index % 2 == 1)
        {
            Widgets.DrawLightHighlight(row);
        }
        Widgets.DrawHighlightIfMouseover(row);

        string label = choice.Label;
        string detail = ChoiceDetail(choice, includeSource);
        bool showDetail = HasVisibleDetail(label, detail);
        float textX = row.x + 18f;
        if (choice.Icon != null)
        {
            Widgets.DrawTextureFitted(new Rect(row.x + 8f, row.y + (row.height - 24f) / 2f, 24f, 24f), choice.Icon, 1f);
            textX = row.x + 42f;
        }
        float labelY = showDetail ? 6f : Math.Max(4f, (row.height - 22f) / 2f);
        Rect labelRect = new Rect(textX, row.y + labelY, row.xMax - textX - 6f, 22f);
        DrawSingleLine(labelRect, label);
        string tooltip = choice.Tooltip;
        if (!string.IsNullOrWhiteSpace(tooltip))
        {
            TooltipHandler.TipRegion(row, tooltip);
        }

        if (showDetail)
        {
            GUI.color = Color.gray;
            DrawSingleLine(new Rect(textX, row.y + 29f, row.xMax - textX - 6f, 20f), detail);
            GUI.color = Color.white;
        }

        if (Widgets.ButtonInvisible(row, true))
        {
            onSelect?.Invoke(choice.Value);
            Close(true);
        }
    }

    private static string ChoiceDetail(PreparedChoice choice, bool includeSource)
    {
        return includeSource ? choice.FlatDetail : choice.Detail;
    }

    private static bool HasVisibleDetail(string label, string detail)
    {
        return !string.IsNullOrWhiteSpace(detail)
            && !string.Equals(detail, label, StringComparison.OrdinalIgnoreCase);
    }

    private static bool RowVisible(Rect row, float visibleTop, float visibleBottom)
    {
        return row.yMax >= visibleTop && row.y <= visibleBottom;
    }

    private static void DrawSingleLine(Rect rect, string text)
    {
        bool oldWordWrap = Text.WordWrap;
        Text.WordWrap = false;
        Widgets.Label(rect, GenText.Truncate(text ?? string.Empty, rect.width));
        Text.WordWrap = oldWordWrap;
    }
}
