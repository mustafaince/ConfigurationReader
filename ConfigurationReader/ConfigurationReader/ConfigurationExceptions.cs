namespace ConfigurationReader;

public sealed class ConfigurationKeyNotFoundException : KeyNotFoundException
{
    public ConfigurationKeyNotFoundException(string applicationName, string key)
        : base($"Configuration key '{key}' was not found for application '{applicationName}'.")
    {
        ApplicationName = applicationName;
        Key = key;
    }

    public string ApplicationName { get; }

    public string Key { get; }
}

public sealed class ConfigurationValueConversionException : InvalidOperationException
{
    public ConfigurationValueConversionException(
        string key,
        string configurationType,
        Type targetType,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Key = key;
        ConfigurationType = configurationType;
        TargetType = targetType;
    }

    public string Key { get; }

    public string ConfigurationType { get; }

    public Type TargetType { get; }
}
