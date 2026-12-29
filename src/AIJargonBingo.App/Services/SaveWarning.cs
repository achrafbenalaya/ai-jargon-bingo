using System.Globalization;

namespace AIJargonBingo_App.Services;

internal static class SaveWarning
{
    public static string Format(string warning, string codeTemplate, Exception exception)
    {
        var code = $"0x{unchecked((uint)exception.HResult):X8}";
        return $"{warning} {string.Format(CultureInfo.InvariantCulture, codeTemplate, code)}";
    }
}
