using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class TraderStockPickerWindow : PortraitPickerWindow<ThingDef>
{
    private readonly CustomTraderStockDraft stock;
    private readonly Action changed;
    private readonly Dictionary<string, TraderStockItemDraft> selected;
    private TraderStockItemDraft focused;
    private string focusedLabel;
    private string minBuffer;
    private string maxBuffer;

    private readonly List<TraderStockItemDraft> unavailable;

    internal TraderStockPickerWindow(string title, CustomTraderStockDraft stock, Action changed)
        : this(title, stock, changed, stock.items.ToDictionary(item => item.thingDefName, StringComparer.OrdinalIgnoreCase))
    {
    }

    private TraderStockPickerWindow(string title, CustomTraderStockDraft stock, Action changed,
        Dictionary<string, TraderStockItemDraft> selected)
        : base(title, DefDatabase<ThingDef>.AllDefsListForReading.Where(def => CustomTraderStockDraft.CanSelect(def) || selected.ContainsKey(def.defName)),
            def => def, ItemCategories, null, def => selected.ContainsKey(def.defName), false)
    {
        this.stock = stock;
        this.changed = changed;
        this.selected = selected;
        unavailable = stock.items.Where(item => DefDatabase<ThingDef>.GetNamedSilentFail(item.thingDefName) == null).ToList();
    }

    protected override float FooterHeight => 96f;

    protected override void Choose(ThingDef def)
    {
        if (!selected.TryGetValue(def.defName, out focused))
        {
            focused = new TraderStockItemDraft { thingDefName = def.defName };
            stock.items.Add(focused);
            selected.Add(def.defName, focused);
            changed();
        }
        focusedLabel = def.LabelCap;
        minBuffer = focused.minCount.ToString(CultureInfo.InvariantCulture);
        maxBuffer = focused.maxCount.ToString(CultureInfo.InvariantCulture);
    }

    protected override void DrawFooter(Rect rect)
    {
        Widgets.Label(new Rect(rect.x, rect.y, rect.width - 100f, 24f), stock.items.Count + " selected. Click an item to add it or edit its quantity.");
        if (Widgets.ButtonText(new Rect(rect.xMax - 90f, rect.y, 90f, 26f), "Done")) Close();
        if (unavailable.Count > 0)
        {
            if (Widgets.ButtonText(new Rect(rect.x, rect.y + 30f, rect.width, 28f), "Remove " + unavailable.Count + " unavailable items (missing source mods)"))
            {
                foreach (TraderStockItemDraft item in unavailable)
                {
                    stock.items.Remove(item);
                    selected.Remove(item.thingDefName);
                }
                unavailable.Clear();
                changed();
            }
            return;
        }
        if (focused != null)
        {
            Widgets.Label(new Rect(rect.x, rect.y + 32f, rect.width - 350f, 26f), focusedLabel.Truncate(rect.width - 350f));
            float x = rect.xMax - 342f;
            Widgets.Label(new Rect(x, rect.y + 32f, 34f, 26f), "Min");
            int oldMin = focused.minCount;
            int oldMax = focused.maxCount;
            Widgets.TextFieldNumeric(new Rect(x + 34f, rect.y + 30f, 72f, 28f), ref focused.minCount, ref minBuffer, 0, int.MaxValue);
            Widgets.Label(new Rect(x + 116f, rect.y + 32f, 36f, 26f), "Max");
            Widgets.TextFieldNumeric(new Rect(x + 152f, rect.y + 30f, 72f, 28f), ref focused.maxCount, ref maxBuffer, 1, int.MaxValue);
            if (oldMin != focused.minCount || oldMax != focused.maxCount) changed();
            if (Widgets.ButtonText(new Rect(x + 236f, rect.y + 30f, 106f, 28f), "Remove"))
            {
                stock.items.Remove(focused);
                selected.Remove(focused.thingDefName);
                focused = null;
                changed();
                Refilter();
            }
        }
        Widgets.Label(new Rect(rect.x, rect.y + 66f, rect.width, 24f), focused != null && focused.minCount > focused.maxCount
            ? "Minimum quantity cannot exceed maximum."
            : "Select silver too if this trader needs currency to buy goods.");
    }

    private static IEnumerable<string> ItemCategories(ThingDef def)
    {
        if (def.thingCategories == null || def.thingCategories.Count == 0)
        {
            yield return "Uncategorized";
            yield break;
        }
        foreach (ThingCategoryDef leaf in def.thingCategories)
        {
            for (ThingCategoryDef category = leaf; category != null; category = category.parent)
                yield return category.LabelCap.ToString();
        }
    }
}
