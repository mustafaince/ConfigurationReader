namespace ConfigurationReaderAdmin.Models;

public sealed record ConfigurationItem(
    long Id,
    string Name,
    string Type,
    string Value,
    bool IsActive,
    string ApplicationName,
    string UpdatedAtToken,
    string UpdatedAtDisplay);
