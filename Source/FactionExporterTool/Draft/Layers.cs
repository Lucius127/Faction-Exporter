namespace FactionExporterTool;

public enum FactionSettlementLocation
{
    Template,
    Ground,
    Orbit
}

public enum FactionArrivalLocation
{
    Template,
    Ground,
    Orbit,
    Both
}

public sealed partial class FactionExportDraft
{
    public FactionSettlementLocation settlementLocation;
    public FactionArrivalLocation arrivalLocation;
    public FactionArrivalLocation neutralArrivalLocation;
}
