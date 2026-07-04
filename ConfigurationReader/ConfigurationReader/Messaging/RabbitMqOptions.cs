namespace ConfigurationReader.Messaging;

internal sealed record RabbitMqOptions(Uri Uri, string ExchangeName)
{
    private const string EnabledEnvironmentVariable = "CONFIGURATION_READER_RABBITMQ_ENABLED";
    private const string UriEnvironmentVariable = "CONFIGURATION_READER_RABBITMQ_URI";
    private const string ExchangeEnvironmentVariable = "CONFIGURATION_READER_RABBITMQ_EXCHANGE";

    public static bool IsEnabled =>
        !string.Equals(
            Environment.GetEnvironmentVariable(EnabledEnvironmentVariable),
            "false",
            StringComparison.OrdinalIgnoreCase);

    public static RabbitMqOptions FromEnvironment()
    {
        var uri = Environment.GetEnvironmentVariable(UriEnvironmentVariable);
        var exchangeName = Environment.GetEnvironmentVariable(ExchangeEnvironmentVariable);

        return new RabbitMqOptions(
            new Uri(string.IsNullOrWhiteSpace(uri) ? "amqp://guest:guest@localhost:5672/" : uri),
            string.IsNullOrWhiteSpace(exchangeName) ? "configuration-reader.changes" : exchangeName);
    }

    public static string NormalizeRoutingKey(string applicationName)
    {
        return applicationName.Trim().ToLowerInvariant();
    }
}
