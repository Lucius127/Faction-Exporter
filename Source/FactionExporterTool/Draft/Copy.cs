using System;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    internal FactionExportDraft CreateCopy()
    {
        FactionExportDraft copy = FactionDraftFileStore.FromXml(FactionDraftFileStore.ToXml(this));
        copy.draftId = Guid.NewGuid().ToString("N");
        copy.savedDraftPath = null;
        copy.exportedDefName = null;
        copy.exportedPackageId = null;
        copy.exportedFolderName = null;
        copy.outputDefName = string.Empty;
        copy.label = label + " copy";
        return copy;
    }
}
