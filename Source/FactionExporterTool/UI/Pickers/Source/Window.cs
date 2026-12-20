using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed partial class SourceChoicePickerWindow<T> : Window
{
    private const float HeaderHeight = 32f;

    private const float SearchHeight = 28f;

    private const float CompactChoiceRowHeight = 32f;

    private const float DetailChoiceRowHeight = 54f;

    private const float Gap = 10f;

    private static readonly Dictionary<string, PickerState> CachedStates = new Dictionary<string, PickerState>(StringComparer.Ordinal);

    private readonly string title;

    private readonly string stateKey;

    private readonly string emptyLabel;

    private readonly Action<T> onSelect;

    private readonly Action customAction;

    private readonly List<SourceGroup> groups;

    private readonly int totalChoices;

    private string selectedSourceKey;

    private string searchText = string.Empty;

    private Vector2 scrollPosition;

    private string cachedFilteredSearchText;

    private string cachedFilteredSourceKey;

    private List<PreparedChoice> cachedFilteredChoices;

    private float cachedFilteredHeight = -1f;

    public SourceChoicePickerWindow(
        string title,
        IEnumerable<SourceChoice<T>> choices,
        Func<T, string> labelGetter,
        Func<T, string> detailGetter,
        Action<T> onSelect,
        string emptyLabel,
        Func<T, string> searchGetter = null,
        Func<T, string> tooltipGetter = null,
        string stateKey = null,
        Action customAction = null,
        Func<T, Texture2D> iconGetter = null)
    {
        this.title = title ?? "Choose";
        this.stateKey = string.IsNullOrWhiteSpace(stateKey) ? this.title : stateKey;
        Func<T, string> resolvedLabelGetter = labelGetter ?? (_ => string.Empty);
        Func<T, string> resolvedDetailGetter = detailGetter ?? (_ => string.Empty);
        Func<T, string> resolvedSearchGetter = searchGetter ?? (_ => string.Empty);
        Func<T, string> resolvedTooltipGetter = tooltipGetter ?? (_ => string.Empty);
        this.onSelect = onSelect;
        this.customAction = customAction;
        this.emptyLabel = emptyLabel ?? "No choices available";

        groups = choices
            .Where(choice => choice != null)
            .Select(choice => new PreparedChoice(
                choice,
                resolvedLabelGetter,
                resolvedDetailGetter,
                resolvedSearchGetter,
                resolvedTooltipGetter,
                iconGetter))
            .GroupBy(choice => choice.SourceKey)
            .Select(group => new SourceGroup(
                group.Key,
                group.First().SourceLabel,
                group.OrderBy(choice => choice.Label)))
            .OrderBy(group => group.label)
            .ToList();
        totalChoices = groups.Sum(group => group.choices.Count);

        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
        draggable = true;
        resizeable = true;
        WindowSizing.Configure(this, 480f, 360f);
    }

    public override Vector2 InitialSize => new Vector2(760f, 560f);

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
        selectedSourceKey = groups.Any(group => string.Equals(group.key, state.SourceKey, StringComparison.OrdinalIgnoreCase))
            ? state.SourceKey
            : null;
    }

    public override void PreClose()
    {
        CachedStates[stateKey] = new PickerState(searchText, scrollPosition, windowRect, selectedSourceKey);
        base.PreClose();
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
