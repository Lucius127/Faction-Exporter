using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    private static string XmlString(XElement parent, string elementName, string defaultValue)
    {
        XElement element = parent?.Element(elementName);
        return element == null ? defaultValue : ParseHelper.FromString<string>(element.Value);
    }

    private static string XmlDefName(XElement parent, string elementName)
    {
        return parent?.Element(elementName)?.Value?.Trim() ?? string.Empty;
    }

    private static T XmlValue<T>(XElement parent, string elementName, T defaultValue)
    {
        XElement element = parent?.Element(elementName);
        return element == null || string.IsNullOrWhiteSpace(element.Value)
            ? defaultValue
            : ParseHelper.FromString<T>(element.Value.Trim());
    }

    private static void CopyXmlList(XElement parent, string elementName, List<string> target)
    {
        XElement list = parent?.Element(elementName);
        if (list == null)
        {
            return;
        }

        foreach (XElement value in list.Elements())
        {
            AddUnique(target, value.Value?.Trim());
        }
    }

    private static void CopyXmlColors(XElement parent, string elementName, List<Color> target)
    {
        XElement list = parent?.Element(elementName);
        if (list == null)
        {
            return;
        }

        foreach (XElement value in list.Elements())
        {
            target.Add(ParseHelper.FromString<Color>(value.Value.Trim()));
        }
    }

    private static void CopyXmlBackstoryCategories(XElement filters, List<string> childhoodTarget, List<string> adulthoodTarget)
    {
        if (filters == null)
        {
            return;
        }

        foreach (XElement filter in filters.Elements("li"))
        {
            CopyXmlList(filter, "categories", childhoodTarget);
            CopyXmlList(filter, "categories", adulthoodTarget);
            CopyXmlList(filter, "categoriesChildhood", childhoodTarget);
            CopyXmlList(filter, "categoriesAdulthood", adulthoodTarget);
        }
    }

    private static List<XenotypeChanceDraft> PlayerFacingXenotypeChances(XElement source)
    {
        XElement chances = source?.Element("xenotypeSet")?.Element("xenotypeChances");
        if (chances == null)
        {
            return ModsConfig.BiotechActive
                ? new List<XenotypeChanceDraft> { new XenotypeChanceDraft("Baseliner", 1f) }
                : new List<XenotypeChanceDraft>();
        }

        List<XenotypeChanceDraft> explicitChances = chances.Elements()
            .Where(element => !string.Equals(element.Name.LocalName, "Baseliner", System.StringComparison.OrdinalIgnoreCase))
            .Select(element => new XenotypeChanceDraft(
                element.Name.LocalName,
                System.Math.Max(0f, ParseHelper.FromString<float>(element.Value.Trim()))))
            .ToList();
        float explicitSum = explicitChances.Sum(chance => chance.chance);
        float baselinerChance = System.Math.Max(0f, 1f - explicitSum);
        float totalWeight = System.Math.Max(1f, explicitSum + baselinerChance);
        List<XenotypeChanceDraft> result = new List<XenotypeChanceDraft>();
        if (ModsConfig.BiotechActive)
        {
            result.Add(new XenotypeChanceDraft("Baseliner", baselinerChance / totalWeight));
        }
        foreach (XenotypeChanceDraft chance in explicitChances)
        {
            chance.chance /= totalWeight;
            chance.SyncBuffer();
            result.Add(chance);
        }
        return result;
    }

    private static void CopyXmlPawnGroups(XElement source, List<PawnGroupMakerDraft> target)
    {
        foreach (XElement groupElement in source?.Element("pawnGroupMakers")?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            PawnGroupMakerDraft group = new PawnGroupMakerDraft
            {
                kindDefName = XmlDefName(groupElement, "kindDef"),
                commonality = XmlValue(groupElement, "commonality", 100f),
                maxTotalPoints = XmlValue(groupElement, "maxTotalPoints", 9999999f)
            };
            CopyXmlList(groupElement, "disallowedStrategies", group.disallowedStrategyDefNames);
            CopyXmlWeightedList(groupElement, "options", group.options);
            CopyXmlWeightedList(groupElement, "traders", group.traders);
            CopyXmlWeightedList(groupElement, "carriers", group.carriers);
            CopyXmlWeightedList(groupElement, "guards", group.guards);
            group.SyncBuffers();
            target.Add(group);
        }
    }

    private static void CopyXmlWeightedList(XElement parent, string elementName, List<WeightedDefDraft> target)
    {
        XElement list = parent?.Element(elementName);
        if (list == null)
        {
            return;
        }

        foreach (XElement value in list.Elements())
        {
            string defName = value.Name.LocalName;
            string weightValue = value.Value;
            if (string.Equals(defName, "li", System.StringComparison.Ordinal))
            {
                defName = XmlDefName(value, "kind");
                weightValue = value.Element("selectionWeight")?.Value;
            }
            if (!string.IsNullOrWhiteSpace(defName) && !string.IsNullOrWhiteSpace(weightValue))
            {
                target.Add(new WeightedDefDraft(defName, ParseHelper.FromString<float>(weightValue.Trim())));
            }
        }
    }

    internal void SetTechLevel(TechLevel level)
    {
        techLevel = level;
        techPresetKey = TechPresetKeyForLevel(level);
    }

}
