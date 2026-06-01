using System;
using System.Threading.Tasks;
using Pcf.GivingToCustomer.Core.Domain;

namespace Pcf.GivingToCustomer.Core.Services;

public interface IPromoCodeService
{
    Task<PromoCode> GivePromoCodesToCustomersWithPreferenceAsync(
        Guid partnerId,
        string code,
        string serviceInfo,
        DateTime beginDate,
        DateTime endDate,
        Guid preferenceId);
}