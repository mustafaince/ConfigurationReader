using ConfigurationReader.Messaging;
using ConfigurationReader.Storage;

namespace ConfigurationReader;

public sealed class ConfigurationReader : IConfigurationReader, IDisposable
{
    private readonly string _applicationName;
    private readonly PostgreSqlConfigurationStore _store;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly Timer _refreshTimer;
    private readonly RabbitMqConfigurationChangeSubscriber? _changeSubscriber;

    private volatile IReadOnlyDictionary<string, ConfigurationRecord> _cache =
        new Dictionary<string, ConfigurationRecord>(StringComparer.OrdinalIgnoreCase);

    private bool _disposed;

    public ConfigurationReader(string applicationName, string connectionString, int refreshTimerIntervalInMs)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            throw new ArgumentException("Application name is required.", nameof(applicationName));
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        }

        if (refreshTimerIntervalInMs <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(refreshTimerIntervalInMs),
                "Refresh interval must be greater than zero.");
        }

        _applicationName = applicationName.Trim();
        _store = new PostgreSqlConfigurationStore(connectionString);

        RefreshAsync(throwOnFailure: true).GetAwaiter().GetResult();

        _refreshTimer = new Timer(
            _ => _ = RefreshAsync(throwOnFailure: false),
            null,
            refreshTimerIntervalInMs,
            refreshTimerIntervalInMs);

        _changeSubscriber = RabbitMqConfigurationChangeSubscriber.TryStart(
            _applicationName,
            () => RefreshAsync(throwOnFailure: false));
    }

    public T GetValue<T>(string key)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Configuration key is required.", nameof(key));
        }

        if (!_cache.TryGetValue(key.Trim(), out var record))
        {
            throw new ConfigurationKeyNotFoundException(_applicationName, key);
        }

        return ConfigurationValueConverter.ConvertTo<T>(record);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        await RefreshAsync(throwOnFailure: true, cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _refreshTimer.Dispose();
        _changeSubscriber?.Dispose();
        _refreshLock.Dispose();
    }

    private async Task RefreshAsync(bool throwOnFailure, CancellationToken cancellationToken = default)
    {
        if (!await _refreshLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            var records = await _store.GetActiveRecordsAsync(_applicationName, cancellationToken)
                .ConfigureAwait(false);

            _cache = records.ToDictionary(
                record => record.Name,
                record => record,
                StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception) when (!throwOnFailure)
        {
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
