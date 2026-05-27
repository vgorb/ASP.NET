using System.Linq;
using MongoDB.Driver;
using Pcf.Administration.DataAccess.Mongo;

namespace Pcf.Administration.DataAccess.Data
{
    public class MongoDbInitializer : IDbInitializer
    {
        private readonly MongoDbContext _context;

        public MongoDbInitializer(MongoDbContext context)
        {
            _context = context;
        }

        public void InitializeDb()
        {
            if (!_context.Roles.Find(_ => true).Any())
            {
                _context.Roles.InsertMany(FakeDataFactory.Roles);
            }

            if (!_context.Employees.Find(_ => true).Any())
            {
                var employees = FakeDataFactory.Employees;

                foreach (var employee in employees)
                {
                    if (employee.Role != null)
                    {
                        employee.RoleId = employee.Role.Id;
                    }
                }

                _context.Employees.InsertMany(employees);
            }
        }
    }
}