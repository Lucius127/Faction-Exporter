using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    internal static IEnumerable<MemeDef> TemplateStructureMemes(FactionExportDraft draft)
    {
        XElement weights = PristineFactionTemplateElement(draft)?.Element("structureMemeWeights");
        foreach (XElement entry in weights?.Elements() ?? Enumerable.Empty<XElement>())
        {
            if (!float.TryParse(entry.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float weight) || weight <= 0f) continue;
            MemeDef meme = DefDatabase<MemeDef>.GetNamedSilentFail(entry.Name.LocalName);
            if (meme?.category == MemeCategory.Structure && meme.randomizationSelectionWeightFactor > 0f) yield return meme;
        }
    }

    private static XDocument BuildCultureFallbackPatchDocument(XDocument factionDefDocument)
    {
        XElement factionDef = factionDefDocument?.Root?.Element("FactionDef");
        XElement cultures = factionDef?.Element("allowedCultures");
        XElement[] choices = cultures?.Elements("li").ToArray() ?? Array.Empty<XElement>();
        if (choices.Length == 0 || choices.Any(choice =>
                choice.Attribute("MayRequire") == null && choice.Attribute("MayRequireAnyOf") == null))
        {
            return null;
        }

        string cultureXPath = "Defs/CultureDef[" + string.Join(" or ", choices
            .Select(choice => "defName=" + XPathStringLiteral(choice.Value.Trim()))) + "]";
        string factionXPath = "Defs/FactionDef[defName="
            + XPathStringLiteral(factionDef.Element("defName").Value.Trim()) + "]/allowedCultures";
        return new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("Patch",
                new XElement("Operation", new XAttribute("Class", "PatchOperationConditional"),
                    new XElement("xpath", cultureXPath),
                    new XElement("nomatch", new XAttribute("Class", "PatchOperationRemove"),
                        new XElement("xpath", factionXPath)))));
    }

    private static string XPathStringLiteral(string value)
    {
        if (!value.Contains("'"))
        {
            return "'" + value + "'";
        }
        if (!value.Contains("\""))
        {
            return "\"" + value + "\"";
        }
        return "concat(" + string.Join(",\"'\",", value.Split('\'').Select(part => "'" + part + "'")) + ")";
    }
}
