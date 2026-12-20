using System;
using System.Collections.Generic;

namespace FactionExporterTool;

internal static class EquipmentTagSelections
{
    internal static void Normalize(FactionPawnRoleDraft role)
    {
        Normalize(role.weaponTags);
        Normalize(role.apparelTags);
        Normalize(role.augmentAllowedTags);
        Normalize(role.augmentDisallowedTags);
    }

    internal static void Normalize(List<string> values)
    {
        if (values == null || values.Count == 0)
        {
            return;
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        int retained = 0;
        for (int i = 0; i < values.Count; i++)
        {
            string tag = values[i]?.Trim();
            if (!string.IsNullOrEmpty(tag) && seen.Add(tag))
            {
                values[retained++] = tag;
            }
        }
        if (retained < values.Count)
        {
            values.RemoveRange(retained, values.Count - retained);
        }
    }

    internal static bool Add(List<string> values, string value)
    {
        string tag = value?.Trim();
        if (values == null || string.IsNullOrEmpty(tag))
        {
            return false;
        }

        Normalize(values);
        if (values.Contains(tag))
        {
            return false;
        }
        values.Add(tag);
        return true;
    }
}
