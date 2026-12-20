using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static class CaravanAnimals
{
    internal static IEnumerable<BiomeDef> Destinations => DefDatabase<BiomeDef>.AllDefsListForReading
        .Where(biome => biome.implemented && biome.canBuildBase);

    internal static IEnumerable<BiomeDef> AllowedBiomes(PawnKindDef kind)
    {
        return kind?.race?.race?.packAnimal == true
            ? Destinations.Where(biome => biome.IsPackAnimalAllowed(kind.race))
            : Enumerable.Empty<BiomeDef>();
    }

    internal static bool IsUsable(PawnKindDef kind) => AllowedBiomes(kind).Any();
}
