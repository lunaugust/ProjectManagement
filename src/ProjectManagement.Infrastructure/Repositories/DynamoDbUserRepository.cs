using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Configuration;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Infrastructure.Repositories;

public class DynamoDbUserRepository : IUserRepository
{
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly string _tableName;

    public DynamoDbUserRepository(IAmazonDynamoDB dynamoDb, IConfiguration configuration)
    {
        _dynamoDb = dynamoDb;
        _tableName = configuration["DynamoDB:UsersTable"] ?? "Users";
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        var queryRequest = new QueryRequest
        {
            TableName = _tableName,
            IndexName = "UsernameIndex",
            KeyConditionExpression = "Username = :username",
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":username"] = new AttributeValue { S = username }
            }
        };

        var response = await _dynamoDb.QueryAsync(queryRequest);

        if (!response.Items.Any())
            return null;

        return MapFromDynamoDb(response.Items.First());
    }

    public async Task<User> CreateAsync(User user)
    {
        var item = MapToDynamoDb(user);

        var request = new PutItemRequest
        {
            TableName = _tableName,
            Item = item
        };

        await _dynamoDb.PutItemAsync(request);
        return user;
    }

    private static Dictionary<string, AttributeValue> MapToDynamoDb(User user)
    {
        return new Dictionary<string, AttributeValue>
        {
            ["Id"] = new AttributeValue { S = user.Id },
            ["Username"] = new AttributeValue { S = user.Username },
            ["Email"] = new AttributeValue { S = user.Email },
            ["PasswordHash"] = new AttributeValue { S = user.PasswordHash },
            ["CreatedAt"] = new AttributeValue { S = user.CreatedAt.ToString("O") }
        };
    }

    private static User MapFromDynamoDb(Dictionary<string, AttributeValue> item)
    {
        return new User
        {
            Id = item["Id"].S,
            Username = item["Username"].S,
            Email = item["Email"].S,
            PasswordHash = item["PasswordHash"].S,
            CreatedAt = DateTime.Parse(item["CreatedAt"].S)
        };
    }
}
