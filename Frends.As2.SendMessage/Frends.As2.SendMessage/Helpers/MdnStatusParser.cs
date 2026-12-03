using System;
using System.Linq;

namespace Frends.As2.SendMessage.Helpers;

internal static class MdnStatusParser
{
    internal static string GetDisposition(string mdn)
    {
        return (mdn ?? string.Empty).Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.StartsWith("Disposition:", StringComparison.OrdinalIgnoreCase));
    }
}
