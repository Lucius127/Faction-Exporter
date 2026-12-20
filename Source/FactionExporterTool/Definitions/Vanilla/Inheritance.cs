using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static partial class OfficialVanillaDefXml
{
    private static void Merge(XElement child, XElement current)
    {
        if (string.Equals(AttributeValue(child, "Inherit"), "false", StringComparison.OrdinalIgnoreCase))
        {
            current.RemoveNodes();
            CopyNodes(child, current);
            foreach (XAttribute attribute in child.Attributes().Where(attribute => attribute.Name.LocalName != "Inherit"))
            {
                current.SetAttributeValue(attribute.Name, attribute.Value);
            }
            return;
        }

        current.RemoveAttributes();
        foreach (XAttribute attribute in child.Attributes())
        {
            current.Add(new XAttribute(attribute));
        }

        XText text = child.Nodes().OfType<XText>().FirstOrDefault();
        bool hasElements = child.Elements().Any();
        if (text != null)
        {
            current.RemoveNodes();
            current.Add(new XText(text.Value));
            return;
        }
        if (!hasElements)
        {
            if (!current.Elements().Any())
            {
                current.RemoveNodes();
            }
            return;
        }

        foreach (XElement childElement in child.Elements())
        {
            if (IsListElement(childElement))
            {
                current.Add(new XElement(childElement));
                continue;
            }

            XElement currentElement = current.Element(childElement.Name);
            if (currentElement == null)
            {
                current.Add(new XElement(childElement));
            }
            else
            {
                Merge(childElement, currentElement);
            }
        }
    }

    private static bool IsListElement(XElement element)
    {
        return element.Name.LocalName == "li"
            || (element.Parent != null
                && OfficialDuplicateNodeFieldNames.Contains(element.Parent.Name.LocalName));
    }

    private static void CopyNodes(XElement source, XElement destination)
    {
        foreach (XNode node in source.Nodes())
        {
            if (node is XElement element)
            {
                destination.Add(new XElement(element));
            }
            else if (node is XCData cdata)
            {
                destination.Add(new XCData(cdata.Value));
            }
            else if (node is XText text)
            {
                destination.Add(new XText(text.Value));
            }
        }
    }

    private static string AttributeValue(XElement element, string name)
    {
        return element?.Attribute(name)?.Value?.Trim() ?? string.Empty;
    }

    private sealed class SourceNode
    {
        internal SourceNode(XElement element, ModContentPack pack, string sourcePath)
        {
            Element = element;
            Pack = pack;
            SourcePath = sourcePath ?? pack.RootDir;
        }

        internal XElement Element { get; }
        internal ModContentPack Pack { get; }
        internal string SourcePath { get; }
    }
}
