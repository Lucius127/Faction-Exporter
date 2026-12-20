using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static List<DependencyInfo> RequireContentProviders(IEnumerable<DependencyInfo> dependencies, params XDocument[] documents)
    {
        Dictionary<string, ModContentPack> providers = LoadedModManager.RunningModsListForReading
            .Where(pack => !string.IsNullOrWhiteSpace(CanonicalPackageId(pack)))
            .GroupBy(CanonicalPackageId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        List<DependencyInfo> required = dependencies.ToList();
        foreach (XElement element in documents.Where(document => document?.Root != null)
            .SelectMany(document => document.Root.DescendantsAndSelf()).ToList())
        {
            if (!element.AncestorsAndSelf().All(node => ContentConditionsMet(node, providers))) continue;
            foreach (XAttribute condition in element.Attributes().Where(attribute =>
                attribute.Name == "MayRequire" || attribute.Name == "MayRequireAnyOf").ToList())
            {
                foreach (string packageId in ContentPackageIds(condition.Value).Where(providers.ContainsKey))
                    if (!IsIgnoredOptionalProviderPackage(packageId))
                        required.Add(DependencyInfoForPack(providers[packageId]));
                condition.Remove();
            }
        }
        return MergeDependencies(Array.Empty<DependencyInfo>(), required);
    }

    private static bool ContentConditionsMet(XElement element, IReadOnlyDictionary<string, ModContentPack> providers)
    {
        string[] all = ContentPackageIds(element.Attribute("MayRequire")?.Value);
        string[] any = ContentPackageIds(element.Attribute("MayRequireAnyOf")?.Value);
        return all.All(providers.ContainsKey) && (any.Length == 0 || any.Any(providers.ContainsKey));
    }

    private static string[] ContentPackageIds(string value) => (value ?? string.Empty)
        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(packageId => packageId.Trim()).Where(packageId => packageId.Length > 0).ToArray();
}
