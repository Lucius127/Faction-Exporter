using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class SimpleChoicePickerWindow<T> : Window
{
    private sealed class PickerState
    {
        public PickerState(string searchText, Vector2 scrollPosition, Rect windowRect)
        {
            SearchText = searchText ?? string.Empty;
            ScrollPosition = scrollPosition;
            WindowRect = windowRect;
        }

        public string SearchText { get; }
        public Vector2 ScrollPosition { get; }
        public Rect WindowRect { get; }
    }

    private sealed class PreparedChoice
    {
        public PreparedChoice(T value, string label, string searchText)
        {
            Value = value;
            Label = label ?? string.Empty;
            SearchText = searchText ?? string.Empty;
        }

        public T Value { get; }
        public string Label { get; }
        public string SearchText { get; }
    }

    private const float HeaderHeight = 32f;
    private const float SearchHeight = 28f;
    private const float RowHeight = 32f;
    private const float Gap = 10f;

    private static readonly Dictionary<string, PickerState> CachedStates = new Dictionary<string, PickerState>(StringComparer.Ordinal);

    private readonly string title;
    private readonly string stateKey;
    private readonly string emptyLabel;
    private readonly Action<T> onSelect;
    private readonly List<PreparedChoice> choices;

    private string searchText = string.Empty;
    private Vector2 scrollPosition;
    private string cachedFilteredSearchText;
    private List<PreparedChoice> cachedFilteredChoices;

    public SimpleChoicePickerWindow(
        string title,
        IEnumerable<T> choices,
        Func<T, string> labelGetter,
        Action<T> onSelect,
        string emptyLabel,
        Func<T, string> searchGetter = null,
        string stateKey = null)
    {
        this.title = title ?? "Choose";
        this.stateKey = string.IsNullOrWhiteSpace(stateKey) ? this.title : stateKey;
        Func<T, string> resolvedLabelGetter = labelGetter ?? (_ => string.Empty);
        Func<T, string> resolvedSearchGetter = searchGetter ?? (_ => string.Empty);
        this.choices = choices?
            .Where(choice => choice != null)
            .Select(choice => new PreparedChoice(
                choice,
                resolvedLabelGetter(choice),
                resolvedSearchGetter(choice)))
            .ToList()
            ?? new List<PreparedChoice>();
        this.onSelect = onSelect;
        this.emptyLabel = emptyLabel ?? "No choices available";

        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
        draggable = true;
        resizeable = true;
        WindowSizing.Configure(this, 480f, 360f);
    }

    public override Vector2 InitialSize => new Vector2(620f, 560f);

    public override void PreOpen()
    {
        base.PreOpen();
        if (!CachedStates.TryGetValue(stateKey, out PickerState state))
        {
            return;
        }

        searchText = state.SearchText;
        scrollPosition = state.ScrollPosition;
        windowRect = RestoredWindowRect(state.WindowRect, windowRect);
    }

    public override void PreClose()
    {
        CachedStates[stateKey] = new PickerState(searchText, scrollPosition, windowRect);
        base.PreClose();
    }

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

        string oldSearchText = searchText ?? string.Empty;
        searchText = Widgets.TextField(new Rect(inner.x, inner.y, inner.width, SearchHeight), searchText ?? string.Empty);
        if (!string.Equals(oldSearchText, searchText ?? string.Empty, StringComparison.Ordinal))
        {
            scrollPosition = Vector2.zero;
        }

        List<PreparedChoice> filtered = CachedFilteredChoices();
        Rect countRect = new Rect(inner.x, inner.y + SearchHeight + 4f, inner.width, 20f);
        GUI.color = Color.gray;
        Widgets.Label(countRect, filtered.Count + " / " + choices.Count + " shown");
        GUI.color = Color.white;

        Rect outRect = new Rect(inner.x, countRect.yMax + 4f, inner.width, inner.yMax - countRect.yMax - 4f);
        float contentHeight = Math.Max(filtered.Count * RowHeight, outRect.height);
        scrollPosition.x = 0f;
        scrollPosition.y = Mathf.Clamp(scrollPosition.y, 0f, Math.Max(0f, contentHeight - outRect.height));
        Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

        if (choices.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), emptyLabel);
            GUI.color = Color.white;
            Widgets.EndScrollView();
            return;
        }

        float visibleTop = scrollPosition.y;
        float visibleBottom = visibleTop + outRect.height;
        float y = 0f;
        for (int i = 0; i < filtered.Count; i++)
        {
            PreparedChoice choice = filtered[i];
            Rect row = new Rect(0f, y, viewRect.width, RowHeight - 2f);
            if (!RowVisible(row, visibleTop, visibleBottom))
            {
                y += RowHeight;
                continue;
            }

            if (i % 2 == 1)
            {
                Widgets.DrawLightHighlight(row);
            }
            Widgets.DrawHighlightIfMouseover(row);

            DrawSingleLine(new Rect(row.x + 6f, row.y + 5f, row.width - 12f, 22f), choice.Label);
            if (Widgets.ButtonInvisible(row, true))
            {
                onSelect?.Invoke(choice.Value);
                Close(true);
            }

            y += RowHeight;
        }

        if (filtered.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), "No matches");
            GUI.color = Color.white;
        }

        Widgets.EndScrollView();
    }

    private List<PreparedChoice> CachedFilteredChoices()
    {
        string needle = searchText?.Trim() ?? string.Empty;
        if (cachedFilteredChoices == null
            || !string.Equals(cachedFilteredSearchText, needle, StringComparison.Ordinal))
        {
            cachedFilteredSearchText = needle;
            cachedFilteredChoices = string.IsNullOrWhiteSpace(needle)
                ? choices
                : FilteredChoices(needle).ToList();
        }

        return cachedFilteredChoices;
    }

    private IEnumerable<PreparedChoice> FilteredChoices(string needle)
    {
        foreach (PreparedChoice choice in choices)
        {
            if (MatchesSearch(needle, choice.Label, choice.SearchText))
            {
                yield return choice;
            }
        }
    }

    private static bool MatchesSearch(string needle, params string[] values)
    {
        if (string.IsNullOrWhiteSpace(needle))
        {
            return true;
        }

        string[] terms = needle.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return terms.All(term => values.Any(value => Contains(value, term)));
    }

    private static bool Contains(string value, string term)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool RowVisible(Rect row, float visibleTop, float visibleBottom)
    {
        return row.yMax >= visibleTop && row.y <= visibleBottom;
    }

    private static void DrawSingleLine(Rect rect, string text)
    {
        Widgets.Label(rect, GenText.Truncate(text ?? string.Empty, rect.width));
    }

    private static Rect RestoredWindowRect(Rect saved, Rect fallback)
    {
        if (!Finite(saved.x)
            || !Finite(saved.y)
            || !Finite(saved.width)
            || !Finite(saved.height)
            || saved.width <= 0f
            || saved.height <= 0f)
        {
            return fallback;
        }

        float width = Mathf.Clamp(saved.width, 150f, UI.screenWidth);
        float height = Mathf.Clamp(saved.height, 150f, UI.screenHeight);
        float x = Mathf.Clamp(saved.x, 0f, Math.Max(0f, UI.screenWidth - width));
        float y = Mathf.Clamp(saved.y, 0f, Math.Max(0f, UI.screenHeight - height));
        return new Rect(x, y, width, height).Rounded();
    }

    private static bool Finite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
