using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed partial class SourceChoicePickerWindow<T> : Window
{
    private sealed class PickerState
    {
        public PickerState(string searchText, Vector2 scrollPosition, Rect windowRect, string sourceKey)
        {
            SearchText = searchText ?? string.Empty;
            ScrollPosition = scrollPosition;
            WindowRect = windowRect;
            SourceKey = sourceKey;
        }

        public string SearchText { get; }
        public Vector2 ScrollPosition { get; }
        public Rect WindowRect { get; }
        public string SourceKey { get; }
    }

    private sealed class PreparedChoice
    {
        public PreparedChoice(
            SourceChoice<T> choice,
            Func<T, string> labelGetter,
            Func<T, string> detailGetter,
            Func<T, string> searchGetter,
            Func<T, string> tooltipGetter,
            Func<T, Texture2D> iconGetter)
        {
            Value = choice.value;
            SourceKey = choice.sourceKey;
            SourceLabel = choice.sourceLabel;
            Label = labelGetter(Value) ?? string.Empty;
            Detail = detailGetter(Value) ?? string.Empty;
            SearchText = searchGetter(Value) ?? string.Empty;
            Tooltip = tooltipGetter(Value) ?? string.Empty;
            Icon = iconGetter?.Invoke(Value);
            FlatDetail = string.IsNullOrWhiteSpace(Detail)
                || string.Equals(Detail, SourceLabel, StringComparison.OrdinalIgnoreCase)
                    ? SourceLabel
                    : SourceLabel + " - " + Detail;
            GroupRowHeight = HasVisibleDetail(Label, Detail) ? DetailChoiceRowHeight : CompactChoiceRowHeight;
            FlatRowHeight = HasVisibleDetail(Label, FlatDetail) ? DetailChoiceRowHeight : CompactChoiceRowHeight;
        }

        public T Value { get; }
        public string SourceKey { get; }
        public string SourceLabel { get; }
        public string Label { get; }
        public string Detail { get; }
        public string SearchText { get; }
        public string Tooltip { get; }
        public Texture2D Icon { get; }
        public string FlatDetail { get; }
        public float GroupRowHeight { get; }
        public float FlatRowHeight { get; }
    }

    private sealed class SourceGroup
    {
        public readonly string key;
        public readonly string label;
        public readonly List<PreparedChoice> choices;

        public SourceGroup(string key, string label, IEnumerable<PreparedChoice> choices)
        {
            this.key = key;
            this.label = label;
            this.choices = choices.ToList();
        }
    }
}
