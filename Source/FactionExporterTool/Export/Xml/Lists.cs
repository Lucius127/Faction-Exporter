using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static void AddRequiredWorkTag(XElement pawnKindDef, string tag)
    {
        if (pawnKindDef == null || string.IsNullOrWhiteSpace(tag))
        {
            return;
        }

        XElement requiredWorkTags = pawnKindDef.Element("requiredWorkTags");
        if (requiredWorkTags == null)
        {
            requiredWorkTags = new XElement("requiredWorkTags");
            pawnKindDef.Add(requiredWorkTags);
        }

        if (!requiredWorkTags.Elements("li").Any(element => string.Equals(element.Value?.Trim(), tag, StringComparison.OrdinalIgnoreCase)))
        {
            requiredWorkTags.Add(new XElement("li", tag));
        }
    }

    private static void AddTextIfPresent(XElement parent, string elementName, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parent.Add(new XElement(elementName, value));
        }
    }

    private static void AddListIfAny(XElement parent, string elementName, IEnumerable<string> values, bool inherit = true, bool includeEmpty = false)
    {
        List<string> source = (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (source.Count == 0 && !includeEmpty)
        {
            return;
        }

        XElement list = new XElement(elementName, source.Select(value => new XElement("li", value)));
        if (!inherit)
        {
            list.Add(new XAttribute("Inherit", "False"));
        }
        parent.Add(list);
    }

    private static void AddListAllowingDuplicates(XElement parent, string elementName, IEnumerable<string> values, bool inherit = true, bool includeEmpty = false)
    {
        List<string> source = (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToList();

        if (source.Count == 0 && !includeEmpty)
        {
            return;
        }

        XElement list = new XElement(elementName, source.Select(value => new XElement("li", value)));
        if (!inherit)
        {
            list.Add(new XAttribute("Inherit", "False"));
        }
        parent.Add(list);
    }

    private static void AddColorSpectrumIfAny(XElement parent, IEnumerable<Color> colors)
    {
        if (colors == null)
        {
            return;
        }

        List<Color> source = colors.ToList();
        if (source.Count == 0)
        {
            return;
        }

        parent.Add(new XElement("colorSpectrum",
            source.Select(color => new XElement("li", ColorValue(color)))));
    }

    private static void AddWeightedListIfAny(
        XElement parent,
        string elementName,
        IEnumerable<WeightedDefDraft> values,
        IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps = null,
        IReadOnlyDictionary<string, PawnKindExportInfo> rolePawnKindRemaps = null)
    {
        List<KeyValuePair<string, float>> source = (values ?? Enumerable.Empty<WeightedDefDraft>())
            .Where(value => value != null && value.weight > 0f)
            .Select(value => new KeyValuePair<string, float>(
                RemappedPawnKindDefName(value, pawnKindRemaps, rolePawnKindRemaps),
                value.weight))
            .Where(value => !string.IsNullOrWhiteSpace(value.Key))
            .ToList();

        if (source.Count == 0)
        {
            return;
        }

        parent.Add(new XElement(elementName, source.Select(PawnKindWeightElement)));
    }

    private static XElement PawnKindWeightElement(KeyValuePair<string, float> value)
    {
        XElement item = new XElement(value.Key, Number(value.Value));
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(value.Key);
        string packageId = CanonicalPackageId(def?.modContentPack);
        if (!IsIgnoredOptionalProviderPackage(packageId))
        {
            item.Add(new XAttribute("MayRequire", packageId));
        }
        return item;
    }
}
