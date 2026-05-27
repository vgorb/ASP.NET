using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Pcf.Administration.Core.Domain;
using Pcf.Administration.Core.Domain.Administration;

namespace Pcf.Administration.DataAccess.Mongo
{
    public class MongoDbContext
    {
        private readonly IMongoDatabase _database;

        static MongoDbContext()
        {
            RegisterMongoMappings();
        }

        public MongoDbContext(IOptions<MongoDbSettings> options)
        {
            var settings = options.Value;

            var client = new MongoClient(settings.ConnectionString);
            _database = client.GetDatabase(settings.DatabaseName);
        }

        public IMongoCollection<Employee> Employees =>
            _database.GetCollection<Employee>("employees");

        public IMongoCollection<Role> Roles =>
            _database.GetCollection<Role>("roles");

        private static void RegisterMongoMappings()
        {
            if (!BsonClassMap.IsClassMapRegistered(typeof(BaseEntity)))
            {
                BsonClassMap.RegisterClassMap<BaseEntity>(classMap =>
                {
                    classMap.AutoMap();

                    classMap
                        .MapIdMember(x => x.Id)
                        .SetSerializer(new GuidSerializer(GuidRepresentation.Standard));
                });
            }

            if (!BsonClassMap.IsClassMapRegistered(typeof(Employee)))
            {
                BsonClassMap.RegisterClassMap<Employee>(classMap =>
                {
                    classMap.AutoMap();

                    classMap
                        .GetMemberMap(nameof(Employee.RoleId))
                        .SetSerializer(new GuidSerializer(GuidRepresentation.Standard));
                });
            }
        }
    }
}