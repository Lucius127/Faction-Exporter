using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static void ApplyApparelColor(XElement pawnKindDef, FactionExportDraft draft)
    {
        List<Color> palette = draft.ApparelPalette.ToList();
        if (palette.Count == 0) return;
        SetElementValue(pawnKindDef, "apparelColor", ColorValue(Color.white));
        XElement requirements = pawnKindDef.Element("specificApparelRequirements");
        if (requirements == null)
        {
            requirements = new XElement("specificApparelRequirements");
            pawnKindDef.Add(requirements);
        }
        foreach (XElement requirement in requirements.Elements("li"))
        {
            requirement.Elements("color").Remove();
            requirement.Elements("colorGenerator").Remove();
        }
        requirements.Add(new XElement("li", new XElement("colorGenerator", new XAttribute("Class", "ColorGenerator_Options"),
            new XElement("options", palette.Select(color => new XElement("li", new XElement("only", ColorValue(color))))))));
    }
}
