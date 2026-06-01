using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pcf.Administration.Core.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pcf.Administration.WebHost.RabbitMq;

public class PromoCodeReceivedFromPartnerConsumer : BackgroundService
{
    private readonly RabbitMqSettings _settings;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<PromoCodeReceivedFromPartnerConsumer> _logger;

    private IConnection _connection;
    private IChannel _channel;

    public PromoCodeReceivedFromPartnerConsumer(
        IOptions<RabbitMqSettings> options,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<PromoCodeReceivedFromPartnerConsumer> logger)
    {
        _settings = options.Value;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.Host,
            UserName = _settings.UserName,
            Password = _settings.Password
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.ExchangeDeclareAsync(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: _settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: _settings.QueueName,
            exchange: _settings.ExchangeName,
            routingKey: string.Empty,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

                var @event = JsonSerializer.Deserialize<PromoCodeReceivedFromPartnerEvent>(message);

                if (@event?.PartnerManagerId == null)
                {
                    await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    return;
                }

                using var scope = _serviceScopeFactory.CreateScope();

                var partnerManagerPromoCodeService =
                    scope.ServiceProvider.GetRequiredService<IPartnerManagerPromoCodeService>();

                await partnerManagerPromoCodeService.UpdateAppliedPromocodesAsync(
                    @event.PartnerManagerId.Value);

                await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: stoppingToken);

                _logger.LogInformation(
                    "Partner manager promocodes count was updated. PartnerManagerId: {PartnerManagerId}",
                    @event.PartnerManagerId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while processing PromoCodeReceivedFromPartnerEvent in Administration service");

                await _channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: _settings.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();

        base.Dispose();
    }
}