using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal class PortraitPickerWindow<T> : Window where T : Def
{
    private const float CardHeight = 106f;
    private const float Gap = 6f;
    private readonly string title;
    private readonly List<Choice> choices;
    private readonly List<KeyValuePair<string, string>> sources;
    private readonly List<string> categories;
    private readonly Action<T> onSelect;
    private readonly Func<T, bool> isSelected;
    private readonly bool closeAfterSelection;
    private readonly bool groupCategories;
    private readonly Func<string, int> categoryOrder;
    private List<KeyValuePair<string, List<Choice>>> sections;
    private List<Choice> filtered;
    private string search = string.Empty;
    private string sourceKey;
    private string sourceLabel = "All sources";
    private string category;
    private bool selectedOnly;
    private Vector2 scroll;

    internal PortraitPickerWindow(string title, IEnumerable<T> defs, Func<T, ThingDef> iconGetter,
        Func<T, IEnumerable<string>> categoryGetter, Action<T> onSelect,
        Func<T, bool> isSelected = null, bool closeAfterSelection = true, bool groupCategories = false, Func<string, int> categoryOrder = null,
        Func<T, string> tooltipGetter = null)
    {
        this.title = title;
        this.onSelect = onSelect;
        this.isSelected = isSelected;
        this.closeAfterSelection = closeAfterSelection;
        this.groupCategories = groupCategories;
        this.categoryOrder = categoryOrder;
        choices = defs.Select(def => new Choice(def, iconGetter(def), categoryGetter(def), tooltipGetter?.Invoke(def)))
            .OrderBy(choice => choice.Label).ThenBy(choice => choice.Def.defName).ToList();
        sources = choices.GroupBy(choice => choice.SourceKey)
            .Select(group => new KeyValuePair<string, string>(group.Key, group.First().SourceLabel))
            .OrderBy(source => source.Value).ToList();
        categories = choices.SelectMany(choice => choice.Categories).Distinct().OrderBy(value => value).ToList();
        Refilter();
        doCloseX = true;
        absorbInputAroundWindow = true;
        draggable = true;
        resizeable = true;
        WindowSizing.Configure(this, 480f, 420f);
    }

    public override Vector2 InitialSize => new Vector2(Math.Min(650f, UI.screenWidth - 20f), Math.Min(800f, UI.screenHeight - 20f));
    protected virtual float FooterHeight => 36f;

    public override void WindowOnGUI()
    {
        base.WindowOnGUI();
        WindowSizing.Ensure(this, 480f, 420f);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!WindowSizing.Ensure(this, 480f, 420f)) return;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0f, 0f, inRect.width - 24f, 32f), title);
        Text.Font = GameFont.Small;
        float searchWidth = isSelected == null ? inRect.width : inRect.width - 140f;
        string nextSearch = Widgets.TextField(new Rect(0f, 38f, searchWidth, 28f), search);
        bool oldSelectedOnly = selectedOnly;
        if (isSelected != null)
            Widgets.CheckboxLabeled(new Rect(searchWidth + 10f, 38f, 130f, 28f), "Selected only", ref selectedOnly);
        if (nextSearch != search || oldSelectedOnly != selectedOnly)
        {
            search = nextSearch;
            Refilter();
        }

        float filterWidth = !groupCategories && categories.Count > 1 ? (inRect.width - Gap) / 2f : inRect.width;
        if (Widgets.ButtonText(new Rect(0f, 74f, filterWidth, 32f), "Source: " + sourceLabel))
            ShowSources();
        if (!groupCategories && categories.Count > 1 && Widgets.ButtonText(new Rect(filterWidth + Gap, 74f, filterWidth, 32f), "Category: " + (category ?? "All categories")))
            ShowCategories();
        Rect footer = new Rect(0f, inRect.yMax - FooterHeight, inRect.width, FooterHeight);
        Rect grid = new Rect(0f, 112f, inRect.width, Mathf.Max(0f, footer.y - 118f));
        Widgets.DrawMenuSection(grid);
        if (grid.height > 10f)
            DrawGrid(grid.ContractedBy(5f));
        DrawFooter(footer);
    }

    private void DrawGrid(Rect rect)
    {
        float width = rect.width - 16f;
        int columns = Math.Max(1, (int)((width + Gap) / 106f));
        float cellWidth = (width - Gap * (columns - 1)) / columns;
        int rows = (filtered.Count + columns - 1) / columns;
        float contentHeight = Mathf.Max(rect.height, groupCategories
            ? sections.Sum(section => 30f + ((section.Value.Count + columns - 1) / columns) * (CardHeight + Gap))
            : rows * (CardHeight + Gap));
        scroll.y = Mathf.Clamp(scroll.y, 0f, Math.Max(0f, contentHeight - rect.height));
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0f, 0f, width, contentHeight));
        if (filtered.Count == 0)
            Widgets.Label(new Rect(6f, 6f, width - 12f, 30f), "No matching items");
        T chosen = null;
        float sectionY = 0f;
        foreach (KeyValuePair<string, List<Choice>> section in sections)
        {
            if (groupCategories)
            {
                Widgets.Label(new Rect(4f, sectionY, width - 8f, 26f), section.Key);
                sectionY += 30f;
            }
            int first = Math.Max(0, (int)Math.Floor((scroll.y - sectionY) / (CardHeight + Gap))) * columns;
            int last = Math.Min(section.Value.Count, Math.Max(0, (int)Math.Ceiling((scroll.y + rect.height - sectionY) / (CardHeight + Gap))) * columns);
            for (int index = first; index < last; index++)
            {
                Choice choice = section.Value[index];
                Rect card = new Rect((index % columns) * (cellWidth + Gap), sectionY + (index / columns) * (CardHeight + Gap), cellWidth, CardHeight);
                Color previousColor = GUI.color;
                GUI.color = isSelected?.Invoke(choice.Def) == true ? new Color(0.15f, 0.35f, 0.4f) : new Color(0.08f, 0.11f, 0.13f);
                GUI.DrawTexture(card, BaseContent.WhiteTex);
                GUI.color = previousColor;
                Widgets.DrawBox(card);
                Widgets.DrawHighlightIfMouseover(card);
                if (choice.Icon != null)
                    Widgets.DefIcon(new Rect(card.x + 4f, card.y + 4f, card.width - 8f, CardHeight - 32f), choice.Icon, drawPlaceholder: true);
                TextAnchor previousAnchor = Text.Anchor;
                bool previousWrap = Text.WordWrap;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.WordWrap = false;
                Widgets.Label(new Rect(card.x + 3f, card.yMax - 25f, card.width - 6f, 23f), choice.LabelForWidth(card.width - 6f));
                Text.Anchor = previousAnchor;
                Text.WordWrap = previousWrap;
                if (Mouse.IsOver(card))
                    TooltipHandler.TipRegion(card, choice.Tooltip);
                if (Widgets.ButtonInvisible(card)) chosen = choice.Def;
            }
            sectionY += ((section.Value.Count + columns - 1) / columns) * (CardHeight + Gap);
        }
        Widgets.EndScrollView();
        if (chosen != null)
        {
            Choose(chosen);
            if (closeAfterSelection) Close();
            else if (selectedOnly)
            {
                Vector2 previousScroll = scroll;
                Refilter();
                scroll = previousScroll;
            }
        }
    }

    protected virtual void Choose(T def) => onSelect?.Invoke(def);

    protected virtual void DrawFooter(Rect rect)
    {
        Widgets.Label(new Rect(rect.x, rect.y, rect.width - 110f, 28f), filtered.Count + " matches");
        if (Widgets.ButtonText(new Rect(rect.xMax - 100f, rect.y, 100f, 28f), "Done")) Close();
    }

    protected void Refilter()
    {
        string query = search.Trim();
        filtered = choices.Where(choice => (sourceKey == null || choice.SourceKey == sourceKey)
            && (category == null || choice.Categories.Contains(category))
            && (!selectedOnly || isSelected?.Invoke(choice.Def) == true)
            && (query.Length == 0 || choice.Search.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
        sections = filtered.GroupBy(choice => groupCategories ? choice.Categories.FirstOrDefault() ?? "Other" : string.Empty)
            .OrderBy(section => categoryOrder?.Invoke(section.Key) ?? 0).ThenBy(section => section.Key)
            .Select(section => new KeyValuePair<string, List<Choice>>(section.Key, section.ToList())).ToList();
        scroll = Vector2.zero;
    }

    private void ShowSources()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption("All sources", () => { sourceKey = null; sourceLabel = "All sources"; Refilter(); })
        };
        options.AddRange(sources.Select(source => new FloatMenuOption(source.Value,
            () => { sourceKey = source.Key; sourceLabel = source.Value; Refilter(); })));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowCategories()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption("All categories", () => { category = null; Refilter(); })
        };
        options.AddRange(categories.Select(value => new FloatMenuOption(value, () => { category = value; Refilter(); })));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private sealed class Choice
    {
        internal readonly T Def;
        internal readonly ThingDef Icon;
        internal readonly string Label;
        internal readonly string SourceKey;
        internal readonly string SourceLabel;
        internal readonly string[] Categories;
        internal readonly string Search;
        internal readonly string Tooltip;
        private float labelWidth = -1f;
        private string truncatedLabel;

        internal string LabelForWidth(float width)
        {
            if (labelWidth != width)
            {
                labelWidth = width;
                truncatedLabel = Label.Truncate(width);
            }
            return truncatedLabel;
        }

        internal Choice(T def, ThingDef icon, IEnumerable<string> categories, string tooltip)
        {
            Def = def;
            Icon = icon;
            Label = def.LabelCap.ToString();
            if (string.IsNullOrWhiteSpace(Label)) Label = def.defName;
            SourceKey = def.modContentPack?.PackageId ?? "unknown";
            SourceLabel = def.modContentPack?.Name ?? "Unknown source";
            Categories = categories.Distinct().ToArray();
            Search = Label + " " + def.defName + " " + SourceLabel + " " + string.Join(" ", Categories);
            Tooltip = Label + "\n" + SourceLabel + "\n" + def.defName
                + (string.IsNullOrWhiteSpace(tooltip) ? string.Empty : "\n\n" + tooltip);
        }
    }
}
