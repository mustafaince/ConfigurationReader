namespace ConfigurationReaderAdmin.Models;

public static class ConfigurationType
{
    public static readonly string[] All = ["string", "int", "double", "bool"];

    public static bool IsSupported(string type)
    {
        return All.Contains(type, StringComparer.OrdinalIgnoreCase);
    }
}
