using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class FactionTechPreset
{
    public static readonly List<FactionTechPreset> All = new List<FactionTechPreset>
    {
        new FactionTechPreset("Neolithic", "Low-tech village", TechLevel.Neolithic, "Simple pawn types, traders, and tribal equipment.", new[] { "Civilian", "Melee", "Archer", "Hunter", "Leader" }),
        new FactionTechPreset("Medieval", "Castle domain", TechLevel.Medieval, "Guards, archers, traders, and medieval equipment.", new[] { "Civilian", "Guard", "Melee", "Archer", "Leader" }),
        new FactionTechPreset("Industrial", "Rimworld town", TechLevel.Industrial, "Civilians, guards, traders, and industrial equipment.", new[] { "Civilian", "Guard", "Gunner", "Melee", "Leader" }),
        new FactionTechPreset("Spacer", "Spacer enclave", TechLevel.Spacer, "Advanced soldiers, traders, and spacer equipment.", new[] { "Civilian", "Guard", "Gunner", "Heavy gunner", "Sniper", "Leader" }),
        new FactionTechPreset("Ultra", "Imperial court", TechLevel.Ultra, "Elite soldiers, traders, and ultratech equipment.", new[] { "Civilian", "Heavy gunner", "Elite", "Leader" })
    };

    private static readonly List<PawnTypeDefinition> AllPawnTypes = new List<PawnTypeDefinition>
    {
        new PawnTypeDefinition("Work", "Civilian", "Villager", "Tribal_Penitent", "Drifter"),
        new PawnTypeDefinition("Work", "Worker", "Villager", "Tribal_Penitent", "Drifter"),
        new PawnTypeDefinition("Work", "Farmer", "Villager", "Tribal_Penitent", "Drifter"),
        new PawnTypeDefinition("Work", "Miner", "Villager", "Tribal_Penitent", "Drifter"),
        new PawnTypeDefinition("Work", "Logger", "Villager", "Tribal_Penitent", "Drifter"),
        new PawnTypeDefinition("Work", "Hunter", "Tribal_Hunter", "Hunter", "Villager"),
        new PawnTypeDefinition("Work", "Medic", "Villager", "Town_Guard", "Tribal_Penitent"),
        new PawnTypeDefinition("Combat", "Guard", "Town_Guard", "Tribal_Warrior", "Empire_Fighter_Trooper"),
        new PawnTypeDefinition("Combat", "Melee", "Mercenary_Slasher", "Tribal_Warrior", "Tribal_Berserker"),
        new PawnTypeDefinition("Combat", "Shield melee", "Mercenary_Slasher", "Tribal_Berserker", "Empire_Fighter_Trooper"),
        new PawnTypeDefinition("Combat", "Archer", "Tribal_Archer", "Tribal_Archer_Fire"),
        new PawnTypeDefinition("Combat", "Simple gunner", "Town_Guard", "Mercenary_Gunner"),
        new PawnTypeDefinition("Combat", "Gunner", "Mercenary_Gunner", "Town_Guard"),
        new PawnTypeDefinition("Combat", "Heavy gunner", "Mercenary_Heavy", "Mercenary_Gunner", "Empire_Fighter_Grenadier"),
        new PawnTypeDefinition("Combat", "Sniper", "Mercenary_Sniper", "Mercenary_Gunner"),
        new PawnTypeDefinition("Combat", "Explosive", "Grenadier_Destructive", "Mercenary_Heavy", "Empire_Fighter_Grenadier"),
        new PawnTypeDefinition("Combat", "Breacher", "Grenadier_Destructive", "Mercenary_Slasher"),
        new PawnTypeDefinition("Command", "Leader", "Town_Councilman", "Tribal_ChiefRanged", "Tribal_ChiefMelee", "PirateBoss"),
        new PawnTypeDefinition("Command", "Elite", "Mercenary_Elite", "PirateBoss", "Empire_Fighter_Cataphract"),
        new PawnTypeDefinition("DLC", "Noble", "Empire_Royal_NobleWimp", "Empire_Royal_Acolyte", "Empire_Royal_Knight"),
        new PawnTypeDefinition("DLC", "Psycaster", "Empire_Royal_Acolyte", "Empire_Royal_Knight", "Empire_Royal_Stellarch"),
        new PawnTypeDefinition("DLC", "Mechanitor", "Mechanitor_Basic", "Mechanitor"),
        new PawnTypeDefinition("DLC", "Sanguophage", "Sanguophage"),
        new PawnTypeDefinition("DLC", "Thrall", "SanguophageThrall"),
        new PawnTypeDefinition("DLC", "Researcher", "Researcher"),
        new PawnTypeDefinition("DLC", "Cultist", "Horaxian_Underthrall", "Horaxian_Gunner"),
        new PawnTypeDefinition("DLC", "Underthrall", "Horaxian_Underthrall"),
        new PawnTypeDefinition("DLC", "Highthrall", "Horaxian_Highthrall")
    };

    public FactionTechPreset(string key, string label, TechLevel techLevel, string description, IEnumerable<string> starterPawnTypes)
    {
        Key = key;
        Label = label;
        TechLevel = techLevel;
        Description = description;
        StarterPawnTypes = starterPawnTypes.ToList();
    }

    public string Key { get; }
    public string Label { get; }
    public TechLevel TechLevel { get; }
    public string Description { get; }
    public IReadOnlyList<string> StarterPawnTypes { get; }

    public static FactionTechPreset Get(string key)
    {
        return All.FirstOrDefault(preset => string.Equals(preset.Key, key, System.StringComparison.OrdinalIgnoreCase));
    }

    public static IEnumerable<PawnTypeDefinition> PawnTypesForPreset(string techPresetKey)
    {
        return AllPawnTypes.Where(type => type.IsAvailable(techPresetKey));
    }

    public static bool IsCombatPawnType(string pawnType)
    {
        return pawnType switch
        {
            "Guard" or "Melee" or "Shield melee" or "Archer" or "Simple gunner" or "Gunner" or "Heavy gunner" or "Sniper" or "Explosive" or "Breacher" or "Leader" or "Elite" or "Noble" or "Psycaster" or "Mechanitor" or "Sanguophage" or "Thrall" or "Cultist" or "Underthrall" or "Highthrall" => true,
            _ => false
        };
    }

    public static void ApplySuggestedGear(FactionPawnRoleDraft role, string techPresetKey)
    {
        if (role == null)
        {
            return;
        }

        string preset = string.IsNullOrWhiteSpace(techPresetKey) ? "Industrial" : techPresetKey;
        string type = role.pawnType ?? string.Empty;
        string[] weapons = SuggestedWeaponTags(preset, type);
        string[] apparel = SuggestedApparelTags(preset, type);
        AddDistinct(role.weaponTags, weapons);
        AddDistinct(role.apparelTags, apparel);
    }

    private static string[] SuggestedWeaponTags(string preset, string pawnType)
    {
        bool lowTech = preset == "Neolithic" || preset == "Medieval";
        return pawnType switch
        {
            "Hunter" or "Archer" => new[] { "NeolithicRangedBasic" },
            "Melee" or "Shield melee" => lowTech ? new[] { "NeolithicMeleeDecent", "MedievalMeleeDecent" } : new[] { "MedievalMeleeAdvanced" },
            "Guard" => lowTech ? new[] { "NeolithicMeleeDecent", "NeolithicRangedBasic" } : new[] { "Gun" },
            "Simple gunner" or "Gunner" => new[] { "Gun" },
            "Heavy gunner" or "Explosive" or "Breacher" => new[] { "GunHeavy" },
            "Sniper" => new[] { "SniperRifle" },
            "Leader" => lowTech ? new[] { "NeolithicMeleeDecent", "NeolithicRangedBasic" } : new[] { "Gun" },
            "Elite" or "Noble" or "Psycaster" or "Mechanitor" or "Sanguophage" or "Thrall" or "Cultist" or "Underthrall" or "Highthrall" => new[] { "Gun", "MedievalMeleeAdvanced" },
            _ => new string[0]
        };
    }

    private static string[] SuggestedApparelTags(string preset, string pawnType)
    {
        bool combat = IsCombatPawnType(pawnType);
        return preset switch
        {
            "Neolithic" => new[] { "Neolithic" },
            "Medieval" => new[] { "Neolithic" },
            "Spacer" or "Ultra" => combat ? new[] { "IndustrialMilitaryAdvanced", "BeltDefensePop" } : new[] { "IndustrialAdvanced" },
            _ => combat ? new[] { "IndustrialMilitaryBasic" } : new[] { "IndustrialBasic" }
        };
    }

    private static void AddDistinct(List<string> target, IEnumerable<string> values)
    {
        foreach (string value in values ?? Enumerable.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(value) && !target.Contains(value))
            {
                target.Add(value);
            }
        }
    }
}

