using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Configuration;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;
using System.Collections.ObjectModel;

namespace ProjectManagement.Infrastructure.Repositories;

public class DynamoDbProjectRepository : IProjectRepository
{
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly string _tableName;

    public DynamoDbProjectRepository(IAmazonDynamoDB dynamoDb, IConfiguration configuration)
    {
        _dynamoDb = dynamoDb;
        _tableName = configuration["DynamoDB:ProjectsTable"] ?? "Projects";
    }

    public async Task<Project?> GetByIdAsync(string id)
    {
        var request = new GetItemRequest
        {
            TableName = _tableName,
            Key = new Dictionary<string, AttributeValue>
            {
                ["Id"] = new AttributeValue { S = id }
            }
        };

        var response = await _dynamoDb.GetItemAsync(request);

        if (!response.IsItemSet)
            return null;

        return MapFromDynamoDb(response.Item);
    }

    public async Task<ReadOnlyCollection<Project>> GetAllAsync(ProjectStatus? status = null, string? ownerId = null)
    {
        var scanRequest = new ScanRequest
        {
            TableName = _tableName
        };

        // Add filters if provided
        var filterExpressions = new List<string>();
        var expressionAttributeValues = new Dictionary<string, AttributeValue>();

        if (status.HasValue)
        {
            filterExpressions.Add("#status = :status");
            scanRequest.ExpressionAttributeNames = new Dictionary<string, string> { ["#status"] = "Status" };
            expressionAttributeValues[":status"] = new AttributeValue { S = status.Value.ToString() };
        }

        if (!string.IsNullOrEmpty(ownerId))
        {
            filterExpressions.Add("OwnerId = :ownerId");
            expressionAttributeValues[":ownerId"] = new AttributeValue { S = ownerId };
        }

        filterExpressions.Add("IsDeleted = :isDeleted");
        expressionAttributeValues[":isDeleted"] = new AttributeValue { BOOL = false };

        if (filterExpressions.Any())
        {
            scanRequest.FilterExpression = string.Join(" AND ", filterExpressions);
            scanRequest.ExpressionAttributeValues = expressionAttributeValues;
        }

        var response = await _dynamoDb.ScanAsync(scanRequest);

        return response.Items.Select(MapFromDynamoDb)
            .ToList()
            .AsReadOnly();
    }

    public async Task<Project> CreateAsync(Project project)
    {
        var item = MapToDynamoDb(project);

        var request = new PutItemRequest
        {
            TableName = _tableName,
            Item = item
        };

        await _dynamoDb.PutItemAsync(request);
        return project;
    }

    public async Task<Project> UpdateAsync(Project project)
    {
        project.UpdatedAt = DateTime.UtcNow;
        var item = MapToDynamoDb(project);

        var request = new PutItemRequest
        {
            TableName = _tableName,
            Item = item
        };

        await _dynamoDb.PutItemAsync(request);
        return project;
    }

    public async Task DeleteAsync(string id)
    {
        var project = await GetByIdAsync(id);
        if (project != null)
        {
            project.IsDeleted = true;
            await UpdateAsync(project);
        }

    }

    public async Task<bool> ExistsAsync(string id)
    {
        var project = await GetByIdAsync(id);
        return project != null && !project.IsDeleted;
    }

    private static Dictionary<string, AttributeValue> MapToDynamoDb(Project project)
    {
        return new Dictionary<string, AttributeValue>
        {
            ["Id"] = new AttributeValue { S = project.Id },
            ["Name"] = new AttributeValue { S = project.Name },
            ["Description"] = new AttributeValue { S = project.Description },
            ["OwnerId"] = new AttributeValue { S = project.OwnerId },
            ["Status"] = new AttributeValue { S = project.Status.ToString() },
            ["CreatedAt"] = new AttributeValue { S = project.CreatedAt.ToString("O") },
            ["UpdatedAt"] = new AttributeValue { S = project.UpdatedAt.ToString("O") },
            ["IsDeleted"] = new AttributeValue { BOOL = project.IsDeleted }
        };
    }

    private static Project MapFromDynamoDb(Dictionary<string, AttributeValue> item)
    {
        return new Project
        {
            Id = item["Id"].S,
            Name = item["Name"].S,
            Description = item["Description"].S,
            OwnerId = item["OwnerId"].S,
            Status = Enum.Parse<ProjectStatus>(item["Status"].S),
            CreatedAt = DateTime.Parse(item["CreatedAt"].S),
            UpdatedAt = DateTime.Parse(item["UpdatedAt"].S),
            IsDeleted = (bool)item["IsDeleted"].BOOL
        };
    }
}
