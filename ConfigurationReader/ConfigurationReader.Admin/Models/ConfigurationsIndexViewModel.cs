namespace ConfigurationReaderAdmin.Models;

public sealed class ConfigurationsIndexViewModel
{
    public IReadOnlyList<ConfigurationItem> Items { get; init; } = [];

    public CreateConfigurationInput NewConfiguration { get; init; } = new();

    public IReadOnlyList<string> SupportedTypes { get; init; } = ConfigurationType.All;
}
