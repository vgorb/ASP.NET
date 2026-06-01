using System;
using System.Threading.Tasks;
using Pcf.Administration.Core.Abstractions.Repositories;
using Pcf.Administration.Core.Domain.Administration;

namespace Pcf.Administration.Core.Services;

public class PartnerManagerPromoCodeService : IPartnerManagerPromoCodeService
{
    private readonly IRepository<Employee> _employeeRepository;

    public PartnerManagerPromoCodeService(IRepository<Employee> employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task UpdateAppliedPromocodesAsync(Guid partnerManagerId)
    {
        var employee = await _employeeRepository.GetByIdAsync(partnerManagerId);

        if (employee == null)
        {
            return;
        }

        employee.AppliedPromocodesCount++;

        await _employeeRepository.UpdateAsync(employee);
    }
}