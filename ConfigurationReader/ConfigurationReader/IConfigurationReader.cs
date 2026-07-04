namespace ConfigurationReader;

public interface IConfigurationReader
{
    T GetValue<T>(string key);

    Task RefreshAsync(CancellationToken cancellationToken = default);
}
