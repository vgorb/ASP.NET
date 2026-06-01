using System;

namespace Pcf.ReceivingFromPartner.WebHost.RabbitMq;

public class PromoCodeReceivedFromPartnerEvent
{
    public Guid PromoCodeId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string ServiceInfo { get; set; } = string.Empty;

    public DateTime BeginDate { get; set; }

    public DateTime EndDate { get; set; }

    public Guid PartnerId { get; set; }

    public string PartnerName { get; set; } = string.Empty;

    public Guid PreferenceId { get; set; }

    public Guid? PartnerManagerId { get; set; }
}