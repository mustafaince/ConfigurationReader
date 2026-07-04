using ConfigurationReader.Messaging;

namespace ConfigurationReaderAdmin.Services;

public sealed class ConfigurationChangeNotifier
{
    public bool TryNotify(string applicationName, string key)
    {
        try
        {
            using var publisher = new RabbitMqConfigurationChangePublisher();
            publisher.Publish(applicationName, key);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
