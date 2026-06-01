using System.Threading;
using System.Threading.Tasks;

namespace Pcf.ReceivingFromPartner.WebHost.RabbitMq;

public interface IRabbitMqEventPublisher
{
    Task PublishPromoCodeReceivedFromPartnerAsync(
        PromoCodeReceivedFromPartnerEvent @event,
        CancellationToken cancellationToken);
}