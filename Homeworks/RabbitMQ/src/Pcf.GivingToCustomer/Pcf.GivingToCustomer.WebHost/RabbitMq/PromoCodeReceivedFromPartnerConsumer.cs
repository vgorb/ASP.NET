using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pcf.GivingToCustomer.Core.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pcf.GivingToCustomer.WebHost.RabbitMq;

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

                if (@event == null)
                {
                    await _channel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);

                    return;
                }

                using var scope = _serviceScopeFactory.CreateScope();

                var promoCodeService =
                    scope.ServiceProvider.GetRequiredService<IPromoCodeService>();

                await promoCodeService.GivePromoCodesToCustomersWithPreferenceAsync(
                    @event.PartnerId,
                    @event.Code,
                    @event.ServiceInfo,
                    @event.BeginDate,
                    @event.EndDate,
                    @event.PreferenceId);

                await _channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                _logger.LogInformation(
                    "Promo code was given to customers. PromoCodeId: {PromoCodeId}, PreferenceId: {PreferenceId}",
                    @event.PromoCodeId,
                    @event.PreferenceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while processing PromoCodeReceivedFromPartnerEvent in GivingToCustomer service");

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