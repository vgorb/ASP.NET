using System;
using System.Threading.Tasks;

namespace Pcf.Administration.Core.Services;

public interface IPartnerManagerPromoCodeService
{
    Task UpdateAppliedPromocodesAsync(Guid partnerManagerId);
}