using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConfigurationReader.Messaging;

internal sealed class RabbitMqConfigurationChangeSubscriber : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;

    private RabbitMqConfigurationChangeSubscriber(
        string applicationName,
        Func<Task> onChanged,
        RabbitMqOptions options)
    {
        var factory = new ConnectionFactory
        {
            Uri = options.Uri,
            DispatchConsumersAsync = false
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(options.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);

        var queueName = _channel.QueueDeclare(
            queue: string.Empty,
            durable: false,
            exclusive: true,
            autoDelete: true).QueueName;

        _channel.QueueBind(
            queueName,
            options.ExchangeName,
            RabbitMqOptions.NormalizeRoutingKey(applicationName));

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, eventArgs) =>
        {
            if (!IsRelevantMessage(applicationName, eventArgs.Body))
            {
                _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
                return;
            }

            try
            {
                onChanged().GetAwaiter().GetResult();
                _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch
            {
                _channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume(queueName, autoAck: false, consumer);
    }

    public static RabbitMqConfigurationChangeSubscriber? TryStart(string applicationName, Func<Task> onChanged)
    {
        if (!RabbitMqOptions.IsEnabled)
        {
            return null;
        }

        try
        {
            return new RabbitMqConfigurationChangeSubscriber(
                applicationName,
                onChanged,
                RabbitMqOptions.FromEnvironment());
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }

    private static bool IsRelevantMessage(string applicationName, ReadOnlyMemory<byte> body)
    {
        try
        {
            var json = Encoding.UTF8.GetString(body.Span);
            var message = JsonSerializer.Deserialize<ConfigurationChangedMessage>(json);

            return message is not null
                && string.Equals(message.ApplicationName, applicationName, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }
}
