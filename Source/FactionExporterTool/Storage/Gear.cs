using System;
using System.Xml.Linq;
using RimWorld;

namespace FactionExporterTool;

internal static partial class FactionDraftFileStore
{
    private static PawnGearDraft ReadGear(XElement element)
    {
        PawnGearDraft gear = new PawnGearDraft { thingDefName = Text(element, "thingDefName"), stuffDefName = Text(element, "stuffDefName") };
        string qualityText = Text(element, "quality");
        if (!string.IsNullOrWhiteSpace(qualityText))
        {
            if (!Enum.TryParse(qualityText, out QualityCategory quality) || !Enum.IsDefined(typeof(QualityCategory), quality))
                throw new InvalidOperationException("Equipment quality is invalid: " + qualityText + ".");
            gear.quality = quality;
        }
        return gear;
    }

    private static XElement GearElement(string name, PawnGearDraft gear) => new XElement(name,
        Element("thingDefName", gear.thingDefName), Element("stuffDefName", gear.stuffDefName), Element("quality", gear.quality?.ToString()));
}
