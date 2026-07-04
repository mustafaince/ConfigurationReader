using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;

namespace ConfigurationReaderWpfClient;

public partial class MainWindow : Window
{
    private ConfigurationReader.ConfigurationReader? _reader;
    private readonly DispatcherTimer _uiRefreshTimer = new();

    public ObservableCollection<ConfigurationKeyRow> ConfigurationRows { get; } =
    [
        new("SiteName", "string"),
        new("MaxItemCount", "int"),
        new("TestConfig", "double"),
        new("IsBasketEnabled", "bool")
    ];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        _uiRefreshTimer.Tick += async (_, _) => await RefreshValuesAsync();
    }

    protected override void OnClosed(EventArgs e)
    {
        _uiRefreshTimer.Stop();
        _reader?.Dispose();
        base.OnClosed(e);
    }

    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        await ConnectAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshValuesAsync();
    }

    private void AddKeyButton_Click(object sender, RoutedEventArgs e)
    {
        ConfigurationRows.Add(new ConfigurationKeyRow("NewKey", "string"));
    }

    private void RemoveSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (ConfigurationsGrid.SelectedItem is ConfigurationKeyRow row)
        {
            ConfigurationRows.Remove(row);
        }
    }

    private async Task ConnectAsync()
    {
        SetBusy(true, "Connecting...");

        try
        {
            var applicationName = ApplicationNameTextBox.Text.Trim();
            var connectionString = ConnectionStringTextBox.Text.Trim();

            if (!int.TryParse(RefreshIntervalTextBox.Text.Trim(), out var refreshIntervalMs) || refreshIntervalMs <= 0)
            {
                throw new InvalidOperationException("Refresh interval must be a positive number.");
            }

            var reader = await Task.Run(
                () => new ConfigurationReader.ConfigurationReader(applicationName, connectionString, refreshIntervalMs));

            _reader?.Dispose();
            _reader = reader;

            _uiRefreshTimer.Interval = TimeSpan.FromMilliseconds(refreshIntervalMs);
            _uiRefreshTimer.Start();

            RefreshButton.IsEnabled = true;
            await RefreshValuesAsync();
            SetStatus($"Connected to {applicationName}. UI refreshes every {refreshIntervalMs} ms.");
        }
        catch (Exception exception)
        {
            RefreshButton.IsEnabled = false;
            SetStatus($"Connection failed: {exception.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RefreshValuesAsync()
    {
        if (_reader is null)
        {
            SetStatus("Connect first.");
            return;
        }

        SetBusy(true, "Reading configuration values...");

        try
        {
            foreach (var row in ConfigurationRows)
            {
                if (string.IsNullOrWhiteSpace(row.Key))
                {
                    row.Value = string.Empty;
                    row.Status = "Key is required.";
                    row.LastReadAt = DateTime.Now.ToString("HH:mm:ss");
                    continue;
                }

                try
                {
                    row.Value = await Task.Run(() => ReadValue(row.Key, row.Type));
                    row.Status = "OK";
                    row.LastReadAt = DateTime.Now.ToString("HH:mm:ss");
                }
                catch (Exception exception)
                {
                    row.Value = string.Empty;
                    row.Status = exception.Message;
                    row.LastReadAt = DateTime.Now.ToString("HH:mm:ss");
                }
            }

            SetStatus($"Values refreshed at {DateTime.Now:HH:mm:ss}.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private string ReadValue(string key, string type)
    {
        if (_reader is null)
        {
            throw new InvalidOperationException("Reader is not connected.");
        }

        return type.Trim().ToLowerInvariant() switch
        {
            "string" => _reader.GetValue<string>(key),
            "int" => _reader.GetValue<int>(key).ToString(),
            "double" => _reader.GetValue<double>(key).ToString(System.Globalization.CultureInfo.InvariantCulture),
            "bool" => _reader.GetValue<bool>(key).ToString(),
            _ => throw new InvalidOperationException($"Unsupported type '{type}'.")
        };
    }

    private void SetBusy(bool isBusy, string? status = null)
    {
        ConnectButton.IsEnabled = !isBusy;
        RefreshButton.IsEnabled = !isBusy && _reader is not null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            SetStatus(status);
        }
    }

    private void SetStatus(string status)
    {
        StatusTextBlock.Text = status;
    }
}

public sealed class ConfigurationKeyRow : INotifyPropertyChanged
{
    private string _key;
    private string _type;
    private string _value = string.Empty;
    private string _status = "Not read.";
    private string _lastReadAt = string.Empty;

    public ConfigurationKeyRow(string key, string type)
    {
        _key = key;
        _type = type;
    }

    public static IReadOnlyList<string> SupportedTypes { get; } = ["string", "int", "double", "bool"];

    public string Key
    {
        get => _key;
        set => SetField(ref _key, value);
    }

    public string Type
    {
        get => _type;
        set => SetField(ref _type, value);
    }

    public string Value
    {
        get => _value;
        set => SetField(ref _value, value);
    }

    public string Status
    {
        get => _status;
        set => SetField(ref _status, value);
    }

    public string LastReadAt
    {
        get => _lastReadAt;
        set => SetField(ref _lastReadAt, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
