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
    private static void AddHealthProfileOverrideIfNeeded(XElement pawnKindDef, PawnKindExportInfo pawnKind)
    {
        PawnRoleHealthProfile profile = pawnKind.HealthProfile;
        if (profile == PawnRoleHealthProfile.Template)
        {
            return;
        }

        pawnKindDef.Elements("techHediffsRequired").Remove();
        pawnKindDef.Elements("techHediffsMoney").Remove();
        pawnKindDef.Elements("techHediffsTags").Remove();
        pawnKindDef.Elements("techHediffsDisallowTags").Remove();
        pawnKindDef.Elements("techHediffsChance").Remove();
        pawnKindDef.Elements("techHediffsMaxAmount").Remove();

        switch (profile)
        {
            case PawnRoleHealthProfile.None:
                pawnKindDef.Add(new XElement("techHediffsChance", "0"));
                pawnKindDef.Add(new XElement("techHediffsMoney", "0"));
                AddProviderAwareStringListIfAny(
                    pawnKindDef,
                    "techHediffsTags",
                    Array.Empty<string>(),
                    TechHediffTagProviderPacks,
                    inherit: false,
                    includeEmpty: true);
                AddListIfAny(pawnKindDef, "techHediffsRequired", Array.Empty<string>(), inherit: false, includeEmpty: true);
                break;
            case PawnRoleHealthProfile.Light:
                AddHealthProfile(pawnKindDef, "0.05", "50~600", null, "Poor", "Simple");
                break;
            case PawnRoleHealthProfile.Standard:
                AddHealthProfile(pawnKindDef, "0.15", "600~1500", null, "Poor", "Simple", "Advanced", "ImplantEmpireCommon");
                break;
            case PawnRoleHealthProfile.Heavy:
                AddHealthProfile(pawnKindDef, "0.35", "1000~2500", "2", "Advanced", "ImplantEmpireCommon");
                break;
            case PawnRoleHealthProfile.Elite:
                AddHealthProfile(pawnKindDef, "1", "3000~4000", "3", "Advanced", "ImplantEmpireCommon", "ImplantEmpireRoyal");
                break;
            case PawnRoleHealthProfile.Prosthetics:
                AddHealthProfile(pawnKindDef, "0.35", "50~600", "1", "Poor");
                break;
            case PawnRoleHealthProfile.BasicImplants:
                AddHealthProfile(pawnKindDef, "0.2", "200~800", "1", "Simple");
                break;
            case PawnRoleHealthProfile.Bionics:
                AddHealthProfile(pawnKindDef, "0.2", "1000~2500", "2", "Advanced");
                break;
            case PawnRoleHealthProfile.CombatBionics:
                AddHealthProfile(pawnKindDef, "0.45", "1500~3000", "3", "Advanced", "ImplantEmpireCommon");
                break;
            case PawnRoleHealthProfile.RoyalImplants:
                AddHealthProfile(pawnKindDef, "1", "3000~5000", "4", "Advanced", "ImplantEmpireCommon", "ImplantEmpireRoyal");
                break;
            case PawnRoleHealthProfile.Custom:
                AddCustomHealthProfile(pawnKindDef, pawnKind);
                break;
        }
    }

    private static void AddHealthProfile(XElement pawnKindDef, string chance, string money, string maxAmount, params string[] tags)
    {
        pawnKindDef.Add(new XElement("techHediffsChance", chance));
        pawnKindDef.Add(new XElement("techHediffsMoney", money));
        AddProviderAwareStringListIfAny(
            pawnKindDef,
            "techHediffsTags",
            tags ?? Array.Empty<string>(),
            TechHediffTagProviderPacks,
            inherit: false,
            includeEmpty: true);
        if (!string.IsNullOrWhiteSpace(maxAmount))
        {
            pawnKindDef.Add(new XElement("techHediffsMaxAmount", maxAmount));
        }
    }

    private static void AddCustomHealthProfile(XElement pawnKindDef, PawnKindExportInfo pawnKind)
    {
        float moneyMin = Math.Max(0f, pawnKind.AugmentMoneyMin);
        float moneyMax = Math.Max(moneyMin, pawnKind.AugmentMoneyMax);
        pawnKindDef.Add(new XElement("techHediffsChance", Number(Mathf.Clamp01(pawnKind.AugmentChance))));
        pawnKindDef.Add(new XElement("techHediffsMoney", Number(moneyMin) + "~" + Number(moneyMax)));
        pawnKindDef.Add(new XElement("techHediffsMaxAmount", Math.Max(0, pawnKind.AugmentMaxAmount).ToString(CultureInfo.InvariantCulture)));
        AddListAllowingDuplicates(pawnKindDef, "techHediffsRequired", pawnKind.AugmentRequiredThingDefNames, inherit: false, includeEmpty: true);
        AddProviderAwareStringListIfAny(
            pawnKindDef,
            "techHediffsTags",
            pawnKind.AugmentAllowedTags,
            TechHediffTagProviderPacks,
            inherit: false,
            includeEmpty: true);
        AddProviderAwareStringListIfAny(
            pawnKindDef,
            "techHediffsDisallowTags",
            pawnKind.AugmentDisallowedTags,
            TechHediffTagProviderPacks,
            inherit: false,
            includeEmpty: true);
    }

}
