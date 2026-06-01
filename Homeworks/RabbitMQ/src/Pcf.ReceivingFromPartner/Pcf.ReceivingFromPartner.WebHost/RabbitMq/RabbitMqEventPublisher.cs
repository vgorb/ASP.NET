using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Pcf.ReceivingFromPartner.WebHost.RabbitMq;

public class RabbitMqEventPublisher : IRabbitMqEventPublisher
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqSettings> options,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task PublishPromoCodeReceivedFromPartnerAsync(
        PromoCodeReceivedFromPartnerEvent @event,
        CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.Host,
            UserName = _settings.UserName,
            Password = _settings.Password
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var message = JsonSerializer.Serialize(@event);

        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(
            exchange: _settings.ExchangeName,
            routingKey: string.Empty,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "PromoCodeReceivedFromPartnerEvent was published. PromoCodeId: {PromoCodeId}",
            @event.PromoCodeId);
    }
}