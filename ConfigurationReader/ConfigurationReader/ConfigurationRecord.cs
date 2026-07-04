namespace ConfigurationReader;

public sealed record ConfigurationRecord(
    long Id,
    string Name,
    string Type,
    string Value,
    bool IsActive,
    string ApplicationName);
