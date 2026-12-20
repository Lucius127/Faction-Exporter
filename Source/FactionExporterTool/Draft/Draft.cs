using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public const string BlankTemplateKey = "Blank";
    public const string OutlanderTemplateKey = "Outlander";
    public const string PirateTemplateKey = "Pirate";
    public const string TribalTemplateKey = "Tribal";
    public const string EmpireTemplateKey = "Empire";

    private static readonly Dictionary<string, string> VanillaTemplateSourceDefNames = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
    {
        [OutlanderTemplateKey] = "OutlanderCivil",
        [PirateTemplateKey] = "Pirate",
        [TribalTemplateKey] = "TribeCivil",
        [EmpireTemplateKey] = "Empire"
    };

    private static readonly Dictionary<string, string> VanillaTemplateSourcePackageIds = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
    {
        [OutlanderTemplateKey] = ModContentPack.CoreModPackageId,
        [PirateTemplateKey] = ModContentPack.CoreModPackageId,
        [TribalTemplateKey] = ModContentPack.CoreModPackageId,
        [EmpireTemplateKey] = ModContentPack.RoyaltyModPackageId
    };

    public string draftId = System.Guid.NewGuid().ToString("N");
    internal string savedDraftPath;
    internal string exportedDefName;
    internal string exportedPackageId;
    internal string exportedFolderName;
    internal bool IsExportUpdate => !string.IsNullOrEmpty(exportedDefName)
        || !string.IsNullOrEmpty(exportedPackageId) || !string.IsNullOrEmpty(exportedFolderName);
    public string templateKey;
    public string techPresetKey;
    public string sourceDefName;
    public string sourcePackageId;
    public string outputDefName;
    public string label;
    public string description;
    public string categoryTag;
    public string factionIconPath;
    public readonly List<Color> factionIconColors = new List<Color>();
    public Color? apparelColor;
    public readonly List<Color> alternateApparelColors = new List<Color>();
    public bool useApparelColors = true;

    internal IEnumerable<Color> ApparelPalette => useApparelColors && apparelColor.HasValue
        ? new[] { apparelColor.Value }.Concat(alternateApparelColors).Distinct()
        : Enumerable.Empty<Color>();
    public TechLevel techLevel;
    public bool hidden;
    public bool humanlikeFaction;
    public bool canMakeRandomly;
    public FactionRelationMode relationMode;
    public bool canSiege;
    public bool canStageAttacks;
    public readonly List<string> disallowedRaidStrategyDefNames = new List<string>();
    public int requiredCountAtGameStart;
    public int startingCountAtWorldCreation;
    public int maxConfigurableAtWorldCreation;
    public float settlementGenerationWeight;
    public string basicMemberKindDefName;
    public readonly List<string> backstoryCategoryNames = new List<string>();
    public readonly List<string> backstoryChildhoodCategoryNames = new List<string>();
    public readonly List<string> backstoryAdulthoodCategoryNames = new List<string>();
    public readonly List<XenotypeChanceDraft> xenotypeChances = new List<XenotypeChanceDraft>();
    public readonly List<PawnGroupMakerDraft> pawnGroups = new List<PawnGroupMakerDraft>();
    public readonly List<string> caravanTraderKindDefNames = new List<string>();
    public readonly List<string> caravanGuardRoleIds = new List<string>();
    public readonly List<string> caravanAnimalGuardPawnKindDefNames = new List<string>();
    public readonly List<string> caravanCarrierPawnKindDefNames = new List<string>();
    public readonly List<string> visitorTraderKindDefNames = new List<string>();
    public readonly List<string> baseTraderKindDefNames = new List<string>();
    public readonly List<string> orbitalTraderKindDefNames = new List<string>();
    public readonly List<string> weaponTags = new List<string>();
    public readonly List<string> apparelTags = new List<string>();
    public bool pawnRolesInitialized;
    public readonly List<FactionPawnRoleDraft> roles = new List<FactionPawnRoleDraft>();
    public readonly List<FixedLeaderRoleBindingDraft> fixedLeaderRoleBindings = new List<FixedLeaderRoleBindingDraft>();
    public readonly List<PawnLoadoutDraft> loadouts = new List<PawnLoadoutDraft>();
    public bool showAdvancedPawnGroups;
    public readonly List<string> allowedCultureDefNames = new List<string>();
    public readonly List<string> requiredMemeDefNames = new List<string>();
    public readonly List<string> allowedMemeDefNames = new List<string>();
    public readonly List<string> disallowedMemeDefNames = new List<string>();
    public readonly List<string> styleCategoryDefNames = new List<string>();
    public readonly List<string> disallowedPreceptDefNames = new List<string>();

    public float XenotypeTotalChance => xenotypeChances.Sum(chance => chance.chance);

    public bool IsBlankTemplate => string.Equals(templateKey, BlankTemplateKey, System.StringComparison.OrdinalIgnoreCase);

    internal bool UsesAllowedMemeFilter => allowedMemeDefNames.Any(value => !string.IsNullOrWhiteSpace(value));

    internal IEnumerable<string> EffectiveDisallowedMemeDefNames => UsesAllowedMemeFilter
        ? Enumerable.Empty<string>()
        : disallowedMemeDefNames;

}
