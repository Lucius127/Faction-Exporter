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
    private sealed class OfficialXmlIndex
    {
        private readonly Dictionary<string, List<SourceNode>> namedNodes = new Dictionary<string, List<SourceNode>>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<SourceNode>> concreteDefs = new Dictionary<string, List<SourceNode>>(StringComparer.Ordinal);
        private readonly Dictionary<SourceNode, XElement> resolvedNodes = new Dictionary<SourceNode, XElement>();
        private readonly HashSet<string> activePackageIds;

        private OfficialXmlIndex(IEnumerable<ModContentPack> packs)
        {
            activePackageIds = new HashSet<string>(
                packs.Select(pack => pack.PackageId),
                StringComparer.OrdinalIgnoreCase);
        }

        internal static OfficialXmlIndex Build(IReadOnlyList<ModContentPack> packs)
        {
            OfficialXmlIndex index = new OfficialXmlIndex(packs);
            foreach (ModContentPack pack in packs)
            {
                foreach (LoadableXmlAsset asset in DirectXmlLoader.XmlAssetsInModFolder(pack, "Defs/"))
                {
                    XmlElement root = asset?.xmlDoc?.DocumentElement;
                    if (root == null)
                    {
                        continue;
                    }

                    foreach (XmlNode child in root.ChildNodes)
                    {
                        if (child.NodeType != XmlNodeType.Element
                            || (child.Name != FactionDefElementName && child.Name != PawnKindDefElementName))
                        {
                            continue;
                        }

                        XElement element = XElement.Parse(child.OuterXml, LoadOptions.PreserveWhitespace);
                        if (!index.RequirementsSatisfied(element))
                        {
                            continue;
                        }

                        index.AddNode(new SourceNode(element, pack, asset.FullFilePath));
                    }
                }
            }

            return index;
        }

        internal XElement GetResolvedDef(string elementName, string defName)
        {
            string key = DefKey(elementName, defName);
            if (!concreteDefs.TryGetValue(key, out List<SourceNode> matches) || matches.Count == 0)
            {
                throw new InvalidOperationException("The original game " + elementName + " named " + defName + " could not be found.");
            }
            if (matches.Count != 1)
            {
                throw new InvalidOperationException("The original game " + elementName + " named " + defName + " is defined more than once.");
            }

            XElement result = new XElement(Resolve(matches[0], new HashSet<SourceNode>()));
            FilterInactiveNodes(result);
            result.Attributes("Name").Remove();
            result.Attributes("ParentName").Remove();
            result.Attributes("Abstract").Remove();
            result.Attributes("Inherit").Remove();
            return result;
        }

        internal bool HasDef(string elementName, string defName)
        {
            return concreteDefs.TryGetValue(DefKey(elementName, defName), out List<SourceNode> matches)
                && matches.Count == 1;
        }

        private void AddNode(SourceNode node)
        {
            string name = AttributeValue(node.Element, "Name");
            string parentName = AttributeValue(node.Element, "ParentName");
            if (!string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(parentName))
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    if (!namedNodes.TryGetValue(name, out List<SourceNode> values))
                    {
                        values = new List<SourceNode>();
                        namedNodes.Add(name, values);
                    }
                    if (values.Any(existing => ReferenceEquals(existing.Pack, node.Pack)))
                    {
                        throw new InvalidOperationException("Game template name " + name + " is repeated in " + node.Pack.PackageId + ".");
                    }

                    values.Add(node);
                }
            }

            string defName = node.Element.Element("defName")?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(defName)
                || string.Equals(AttributeValue(node.Element, "Abstract"), "true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string key = DefKey(node.Element.Name.LocalName, defName);
            if (!concreteDefs.TryGetValue(key, out List<SourceNode> definitions))
            {
                definitions = new List<SourceNode>();
                concreteDefs.Add(key, definitions);
            }
            definitions.Add(node);
        }

        private XElement Resolve(SourceNode node, HashSet<SourceNode> resolving)
        {
            if (resolvedNodes.TryGetValue(node, out XElement cached))
            {
                return cached;
            }
            if (!resolving.Add(node))
            {
                throw new InvalidOperationException("Game templates refer back to each other: " + node.SourcePath + ".");
            }

            string parentName = AttributeValue(node.Element, "ParentName");
            XElement resolved;
            if (string.IsNullOrWhiteSpace(parentName))
            {
                resolved = new XElement(node.Element);
            }
            else
            {
                SourceNode parent = BestParentFor(node, parentName);
                resolved = new XElement(Resolve(parent, resolving));
                Merge(node.Element, resolved);
            }

            resolving.Remove(node);
            resolvedNodes.Add(node, resolved);
            return resolved;
        }

        private SourceNode BestParentFor(SourceNode child, string parentName)
        {
            if (!namedNodes.TryGetValue(parentName, out List<SourceNode> candidates))
            {
                throw new InvalidOperationException("Game parent template " + parentName + " required by " + child.SourcePath + " could not be found.");
            }

            SourceNode parent = candidates
                .Where(candidate => candidate.Pack.loadOrder <= child.Pack.loadOrder)
                .OrderByDescending(candidate => candidate.Pack.loadOrder)
                .FirstOrDefault();
            if (parent == null)
            {
                throw new InvalidOperationException("No available game parent template " + parentName + " was found for " + child.SourcePath + ".");
            }

            return parent;
        }

        private void FilterInactiveNodes(XElement element)
        {
            foreach (XElement child in element.Elements().ToList())
            {
                if (!RequirementsSatisfied(child))
                {
                    child.Remove();
                }
                else
                {
                    FilterInactiveNodes(child);
                }
            }
        }

        private bool RequirementsSatisfied(XElement element)
        {
            string required = AttributeValue(element, "MayRequire");
            if (!string.IsNullOrWhiteSpace(required)
                && SplitPackageIds(required).Any(packageId => !activePackageIds.Contains(packageId)))
            {
                return false;
            }

            string anyRequired = AttributeValue(element, "MayRequireAnyOf");
            return string.IsNullOrWhiteSpace(anyRequired)
                || SplitPackageIds(anyRequired).Any(activePackageIds.Contains);
        }

        private static IEnumerable<string> SplitPackageIds(string value)
        {
            return (value ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(packageId => packageId.Trim())
                .Where(packageId => packageId.Length > 0);
        }

        private static string DefKey(string elementName, string defName)
        {
            return elementName + "\0" + defName;
        }
    }
}
