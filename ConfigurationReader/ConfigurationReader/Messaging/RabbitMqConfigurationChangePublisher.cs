using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace ConfigurationReader.Messaging;

public sealed class RabbitMqConfigurationChangePublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName;

    public RabbitMqConfigurationChangePublisher()
        : this(RabbitMqOptions.FromEnvironment())
    {
    }

    internal RabbitMqConfigurationChangePublisher(RabbitMqOptions options)
    {
        _exchangeName = options.ExchangeName;

        var factory = new ConnectionFactory
        {
            Uri = options.Uri,
            DispatchConsumersAsync = false
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_exchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
    }

    public void Publish(string applicationName, string? key = null)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            throw new ArgumentException("Application name is required.", nameof(applicationName));
        }

        var message = new ConfigurationChangedMessage(
            applicationName.Trim(),
            string.IsNullOrWhiteSpace(key) ? null : key.Trim(),
            DateTimeOffset.UtcNow);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var properties = _channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;

        _channel.BasicPublish(
            exchange: _exchangeName,
            routingKey: RabbitMqOptions.NormalizeRoutingKey(message.ApplicationName),
            mandatory: false,
            basicProperties: properties,
            body: body);
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
