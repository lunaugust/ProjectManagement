using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using AutoFixture;
using AutoFixture.AutoNSubstitute;
using AutoFixture.Xunit2;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Infrastructure.Repositories;
using Xunit;

namespace ProjectManagement.Tests.Infrastructure.Repositories;

public class DynamoDbUserRepositoryTests
{
    private readonly IFixture _fixture;
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly DynamoDbUserRepository _sut;
    private readonly string _tableName = "TestUsersTable";

    public DynamoDbUserRepositoryTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization { ConfigureMembers = true });
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        _dynamoDb = Substitute.For<IAmazonDynamoDB>();
        var configuration = Substitute.For<IConfiguration>();
        configuration["DynamoDB:UsersTable"].Returns(_tableName);

        _sut = new DynamoDbUserRepository(_dynamoDb, configuration);
    }

    [Theory, AutoData]
    public async Task GetByUsernameAsync_WhenUserExists_ReturnsUser(User user)
    {
        // Arrange
        var item = MapToDynamoDb(user);
        var response = new QueryResponse { Items = new List<Dictionary<string, AttributeValue>> { item } };
        _dynamoDb.QueryAsync(Arg.Is<QueryRequest>(r =>
                r.TableName == _tableName &&
                r.IndexName == "UsernameIndex" &&
                r.KeyConditionExpression == "Username = :username" &&
                r.ExpressionAttributeValues[":username"].S == user.Username))
            .Returns(response);

        // Act
        var result = await _sut.GetByUsernameAsync(user.Username);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(user);
    }

    [Theory, AutoData]
    public async Task GetByUsernameAsync_WhenUserDoesNotExist_ReturnsNull(string username)
    {
        // Arrange
        var response = new QueryResponse { Items = new List<Dictionary<string, AttributeValue>>() };
        _dynamoDb.QueryAsync(Arg.Any<QueryRequest>()).Returns(response);

        // Act
        var result = await _sut.GetByUsernameAsync(username);

        // Assert
        result.Should().BeNull();
    }

    [Theory, AutoData]
    public async Task CreateAsync_WhenCalled_CallsPutItemAndReturnsUser(User user)
    {
        // Arrange
        _dynamoDb.PutItemAsync(Arg.Any<PutItemRequest>()).Returns(new PutItemResponse());

        // Act
        var result = await _sut.CreateAsync(user);

        // Assert
        await _dynamoDb.Received(1).PutItemAsync(Arg.Is<PutItemRequest>(req =>
            req.TableName == _tableName &&
            req.Item["Id"].S == user.Id &&
            req.Item["Username"].S == user.Username));
        result.Should().BeEquivalentTo(user);
    }

    private static Dictionary<string, AttributeValue> MapToDynamoDb(User user)
    {
        return new Dictionary<string, AttributeValue>
        {
            ["Id"] = new() { S = user.Id },
            ["Username"] = new() { S = user.Username },
            ["Email"] = new() { S = user.Email },
            ["PasswordHash"] = new() { S = user.PasswordHash },
            ["CreatedAt"] = new() { S = user.CreatedAt.ToString("O") }
        };
    }
}