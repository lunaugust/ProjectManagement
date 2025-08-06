using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;
using ProjectManagement.Domain.Services;

namespace ProjectManagement.Infrastructure
{
    public static class ServiceCollectionExtensions
    {
        public static async Task InitializeDatabaseAsync(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dynamoDb = scope.ServiceProvider.GetRequiredService<IAmazonDynamoDB>();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<object>>();

            try
            {
                // Check if tables exist, create if not
                await EnsureTablesExistAsync(dynamoDb, logger);

                // Create default user if not exists
                await CreateDefaultUserAsync(userRepository, authService, logger);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to initialize database");
            }
        }

        private static async Task EnsureTablesExistAsync(IAmazonDynamoDB dynamoDb, ILogger logger)
        {
            var tables = new[] { "Projects", "Users" };

            foreach (var tableName in tables)
            {
                try
                {
                    await dynamoDb.DescribeTableAsync(tableName);
                    logger.LogInformation("Table {TableName} already exists", tableName);
                }
                catch (ResourceNotFoundException)
                {
                    logger.LogInformation("Creating table {TableName}", tableName);
                    await CreateTableAsync(dynamoDb, tableName);
                }
            }
        }

        private static async Task CreateTableAsync(IAmazonDynamoDB dynamoDb, string tableName)
        {
            var request = tableName switch
            {
                "Projects" => new CreateTableRequest
                {
                    TableName = tableName,
                    KeySchema = new List<KeySchemaElement>
                {
                    new() { AttributeName = "Id", KeyType = KeyType.HASH }
                },
                    AttributeDefinitions = new List<AttributeDefinition>
                {
                    new() { AttributeName = "Id", AttributeType = ScalarAttributeType.S }
                },
                    BillingMode = BillingMode.PAY_PER_REQUEST
                },
                "Users" => new CreateTableRequest
                {
                    TableName = tableName,
                    KeySchema = new List<KeySchemaElement>
                {
                    new() { AttributeName = "Id", KeyType = KeyType.HASH }
                },
                    AttributeDefinitions = new List<AttributeDefinition>
                {
                    new() { AttributeName = "Id", AttributeType = ScalarAttributeType.S },
                    new() { AttributeName = "Username", AttributeType = ScalarAttributeType.S }
                },
                    GlobalSecondaryIndexes = new List<GlobalSecondaryIndex>
                {
                    new()
                    {
                        IndexName = "UsernameIndex",
                        KeySchema = new List<KeySchemaElement>
                        {
                            new() { AttributeName = "Username", KeyType = KeyType.HASH }
                        },
                        Projection = new Projection { ProjectionType = ProjectionType.ALL }
                    }
                },
                    BillingMode = BillingMode.PAY_PER_REQUEST
                },
                _ => throw new ArgumentException($"Unknown table: {tableName}")
            };

            await dynamoDb.CreateTableAsync(request);

            // Wait for table to be active
            await WaitForTableActiveAsync(dynamoDb, tableName);
        }

        private static async Task WaitForTableActiveAsync(IAmazonDynamoDB dynamoDb, string tableName)
        {
            while (true)
            {
                var response = await dynamoDb.DescribeTableAsync(tableName);
                if (response.Table.TableStatus == TableStatus.ACTIVE)
                    break;

                await Task.Delay(1000);
            }
        }

        private static async Task CreateDefaultUserAsync(
            IUserRepository userRepository,
            IAuthService authService,
            ILogger logger)
        {
            const string defaultUsername = "admin";
            const string defaultPassword = "admin123";

            var existingUser = await userRepository.GetByUsernameAsync(defaultUsername);

            if (existingUser == null)
            {
                var user = new User
                {
                    Username = defaultUsername,
                    Email = "admin@example.com",
                    PasswordHash = authService.HashPassword(defaultPassword)
                };

                await userRepository.CreateAsync(user);
                logger.LogInformation("Default user created: {Username}", defaultUsername);
            }
        }
    }
}
