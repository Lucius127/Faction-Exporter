using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static class VpeCompatibility
{
    internal const string PackageId = "VanillaExpanded.VPsycastsE";
    internal const string PawnKindExtensionClassName = "VanillaPsycastsExpanded.PawnKindAbilityExtension_Psycasts";
    private const string PathDefTypeName = "VanillaPsycastsExpanded.PsycasterPathDef";
    private const string AbilityDefTypeName = "VEF.Abilities.AbilityDef";
    private const string AbilityExtensionTypeName = "VanillaPsycastsExpanded.AbilityExtension_Psycast";
    private const string FocusExtensionTypeName = "VanillaPsycastsExpanded.MeditationFocusExtension";
    private const string ModTypeName = "VanillaPsycastsExpanded.PsycastsMod";
    private static readonly Type CachedPathDefType = GenTypes.GetTypeInAnyAssembly(PathDefTypeName);
    private static readonly Type CachedAbilityDefType = GenTypes.GetTypeInAnyAssembly(AbilityDefTypeName);
    private static readonly Type CachedAbilityExtensionType = GenTypes.GetTypeInAnyAssembly(AbilityExtensionTypeName);
    private static IReadOnlyList<VpePathInfo> cachedPaths;
    private static IReadOnlyList<VpeAbilityInfo> cachedAbilities;
    private static int? cachedMaximumLevel;

    internal static bool IsActive => CachedPathDefType != null && CachedAbilityDefType != null && CachedAbilityExtensionType != null;

    internal static int MaximumLevel
    {
        get
        {
            if (cachedMaximumLevel.HasValue)
            {
                return cachedMaximumLevel.Value;
            }
            Type modType = GenTypes.GetTypeInAnyAssembly(ModTypeName);
            object settings = modType?.GetField("Settings", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            object value = settings?.GetType().GetField("maxLevel", BindingFlags.Public | BindingFlags.Instance)?.GetValue(settings);
            cachedMaximumLevel = value is int maximum && maximum > 0 ? maximum : 30;
            return cachedMaximumLevel.Value;
        }
    }

    internal static IReadOnlyList<VpePathInfo> Paths()
    {
        if (CachedPathDefType == null)
        {
            return Array.Empty<VpePathInfo>();
        }

        return cachedPaths ??= GenDefDatabase.GetAllDefsInDatabaseForDef(CachedPathDefType)
            .Where(def => def != null)
            .Select(PathInfo)
            .Where(info => info != null)
            .OrderBy(info => info.Order)
            .ThenBy(info => info.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    internal static IReadOnlyList<VpeAbilityInfo> Abilities()
    {
        if (CachedAbilityDefType == null || CachedAbilityExtensionType == null)
        {
            return Array.Empty<VpeAbilityInfo>();
        }

        return cachedAbilities ??= GenDefDatabase.GetAllDefsInDatabaseForDef(CachedAbilityDefType)
            .Where(def => def != null)
            .Select(AbilityInfo)
            .Where(info => info != null && !string.IsNullOrWhiteSpace(info.PathDefName))
            .OrderBy(info => info.PathLabel, StringComparer.OrdinalIgnoreCase)
            .ThenBy(info => info.Level)
            .ThenBy(info => info.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    internal static VpePathInfo PathNamed(string defName)
    {
        return Paths().FirstOrDefault(info => string.Equals(info.DefName, defName, StringComparison.OrdinalIgnoreCase));
    }

    internal static VpeAbilityInfo AbilityNamed(string defName)
    {
        return Abilities().FirstOrDefault(info => string.Equals(info.DefName, defName, StringComparison.OrdinalIgnoreCase));
    }

    internal static IReadOnlyList<VpeAbilityInfo> AbilityWithPrerequisites(string defName)
    {
        List<VpeAbilityInfo> all = Abilities().ToList();
        Dictionary<string, VpeAbilityInfo> byName = all.ToDictionary(info => info.DefName, StringComparer.OrdinalIgnoreCase);
        List<VpeAbilityInfo> result = new List<VpeAbilityInfo>();
        HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string current)
        {
            if (string.IsNullOrWhiteSpace(current) || !visited.Add(current) || !byName.TryGetValue(current, out VpeAbilityInfo info))
            {
                return;
            }
            foreach (string prerequisite in info.PrerequisiteDefNames)
            {
                Add(prerequisite);
            }
            result.Add(info);
        }

        Add(defName);
        return result;
    }

    internal static bool IsPointsOnlyFocus(MeditationFocusDef focus)
    {
        DefModExtension extension = Extension(focus, FocusExtensionTypeName);
        return FieldValue<bool>(extension, "pointsOnly");
    }

    private static VpePathInfo PathInfo(Def def)
    {
        return new VpePathInfo(
            def.defName,
            string.IsNullOrWhiteSpace(def.label) ? def.defName : def.label,
            FieldValue<int>(def, "order"),
            DefName(FieldValue<object>(def, "requiredFocus")),
            DefName(FieldValue<object>(def, "requiredMeme")),
            DefName(FieldValue<object>(def, "requiredGene")),
            FieldValue<bool>(def, "requiredMechanitor"),
            BackstoryRequirements(FieldValue<object>(def, "requiredBackstoriesAny")),
            CanonicalPackageId(def.modContentPack));
    }

    private static VpeAbilityInfo AbilityInfo(Def def)
    {
        DefModExtension extension = Extension(def, AbilityExtensionTypeName);
        if (extension == null)
        {
            return null;
        }

        object path = FieldValue<object>(extension, "path");
        return new VpeAbilityInfo(
            def.defName,
            string.IsNullOrWhiteSpace(def.label) ? def.defName : def.label,
            FieldValue<int>(extension, "level"),
            DefName(path),
            path is Def pathDef && !string.IsNullOrWhiteSpace(pathDef.label) ? pathDef.label : DefName(path),
            DefNames(FieldValue<object>(extension, "prerequisites")),
            CanonicalPackageId(def.modContentPack));
    }

    private static DefModExtension Extension(Def def, string typeName)
    {
        return def?.modExtensions?.FirstOrDefault(extension => string.Equals(extension?.GetType().FullName, typeName, StringComparison.Ordinal));
    }

    private static T FieldValue<T>(object source, string fieldName)
    {
        if (source == null)
        {
            return default;
        }
        object value = source.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance)?.GetValue(source);
        return value is T typed ? typed : default;
    }

    private static string DefName(object value)
    {
        return value is Def def ? def.defName ?? string.Empty : string.Empty;
    }

    private static List<string> DefNames(object values)
    {
        return values is IEnumerable enumerable
            ? enumerable.Cast<object>().OfType<Def>().Select(def => def.defName).Where(value => !string.IsNullOrWhiteSpace(value)).ToList()
            : new List<string>();
    }

    private static string CanonicalPackageId(ModContentPack pack)
    {
        string packageId = pack?.ModMetaData?.PackageIdNonUnique;
        if (string.IsNullOrWhiteSpace(packageId))
        {
            packageId = pack?.PackageId;
        }
        packageId = packageId?.Trim();
        if (!string.IsNullOrWhiteSpace(packageId)
            && packageId.EndsWith(ModMetaData.SteamModPostfix, StringComparison.OrdinalIgnoreCase))
        {
            packageId = packageId.Substring(0, packageId.Length - ModMetaData.SteamModPostfix.Length);
        }
        return packageId ?? string.Empty;
    }

    private static List<VpeBackstoryRequirement> BackstoryRequirements(object values)
    {
        List<VpeBackstoryRequirement> result = new List<VpeBackstoryRequirement>();
        if (!(values is IEnumerable enumerable))
        {
            return result;
        }
        foreach (object item in enumerable)
        {
            string categoryName = FieldValue<string>(item, "categoryName") ?? string.Empty;
            object slotValue = item?.GetType().GetField("slot", BindingFlags.Public | BindingFlags.Instance)?.GetValue(item);
            if (!string.IsNullOrWhiteSpace(categoryName) && slotValue is BackstorySlot slot)
            {
                result.Add(new VpeBackstoryRequirement(categoryName, slot));
            }
        }
        return result;
    }
}
