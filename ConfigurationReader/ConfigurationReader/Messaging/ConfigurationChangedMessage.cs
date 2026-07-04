namespace ConfigurationReader.Messaging;

public sealed record ConfigurationChangedMessage(
    string ApplicationName,
    string? Key,
    DateTimeOffset ChangedAt);
