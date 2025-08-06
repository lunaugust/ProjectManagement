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

public class DynamoDbProjectRepositoryTests
{
    private readonly IFixture _fixture;
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly DynamoDbProjectRepository _sut;
    private readonly string _tableName = "TestProjectsTable";

    public DynamoDbProjectRepositoryTests()
    {
        _fixture = new Fixture().Customize(new AutoNSubstituteCustomization { ConfigureMembers = true });
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        _dynamoDb = Substitute.For<IAmazonDynamoDB>();
        var configuration = Substitute.For<IConfiguration>();
        configuration["DynamoDB:ProjectsTable"].Returns(_tableName);

        _sut = new DynamoDbProjectRepository(_dynamoDb, configuration);
    }

    [Theory, AutoData]
    public async Task GetByIdAsync_WhenItemExists_ReturnsProject(Project project)
    {
        // Arrange
        var item = MapToDynamoDb(project);
        var response = new GetItemResponse { IsItemSet = true, Item = item };
        _dynamoDb.GetItemAsync(Arg.Is<GetItemRequest>(r => r.TableName == _tableName && r.Key["Id"].S == project.Id))
            .Returns(response);

        // Act
        var result = await _sut.GetByIdAsync(project.Id);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(project);
    }

    [Theory, AutoData]
    public async Task GetByIdAsync_WhenItemDoesNotExist_ReturnsNull(string id)
    {
        // Arrange
        var response = new GetItemResponse { IsItemSet = false };
        _dynamoDb.GetItemAsync(Arg.Any<GetItemRequest>()).Returns(response);

        // Act
        var result = await _sut.GetByIdAsync(id);

        // Assert
        result.Should().BeNull();
    }

    [Theory, AutoData]
    public async Task GetAllAsync_WhenCalled_ReturnsMappedProjects(List<Project> projects)
    {
        // Arrange
        var items = projects.Select(MapToDynamoDb).ToList();
        var response = new ScanResponse { Items = items };
        _dynamoDb.ScanAsync(Arg.Any<ScanRequest>()).Returns(response);

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        result.Should().BeEquivalentTo(projects);
    }

    [Fact]
    public async Task GetAllAsync_WithNoFilters_AppliesOnlySoftDeleteFilter()
    {
        // Arrange
        _dynamoDb.ScanAsync(Arg.Any<ScanRequest>()).Returns(new ScanResponse() { Items = [] });

        // Act
        await _sut.GetAllAsync();

        // Assert
        await _dynamoDb.Received(1).ScanAsync(Arg.Is<ScanRequest>(req =>
            req.TableName == _tableName &&
            req.FilterExpression == "IsDeleted = :isDeleted" &&
            req.ExpressionAttributeValues != null &&
            req.ExpressionAttributeValues.ContainsKey(":isDeleted") &&
            req.ExpressionAttributeValues[":isDeleted"].BOOL == false));
    }

    [Theory, AutoData]
    public async Task GetAllAsync_WithStatusFilter_AppliesStatusAndSoftDeleteFilter(ProjectStatus status)
    {
        // Arrange
        _dynamoDb.ScanAsync(Arg.Any<ScanRequest>()).Returns(new ScanResponse() { Items = [] });

        // Act
        await _sut.GetAllAsync(status: status);

        // Assert
        await _dynamoDb.Received(1).ScanAsync(Arg.Is<ScanRequest>(req =>
            req.FilterExpression.Contains("#status = :status") &&
            req.FilterExpression.Contains("IsDeleted = :isDeleted") &&
            req.ExpressionAttributeNames["#status"] == "Status" &&
            req.ExpressionAttributeValues[":status"].S == status.ToString()));
    }

    [Theory, AutoData]
    public async Task GetAllAsync_WithOwnerIdFilter_AppliesOwnerAndSoftDeleteFilter(string ownerId)
    {
        // Arrange
        _dynamoDb.ScanAsync(Arg.Any<ScanRequest>()).Returns(new ScanResponse() { Items = [] });

        // Act
        await _sut.GetAllAsync(ownerId: ownerId);

        // Assert
        await _dynamoDb.Received(1).ScanAsync(Arg.Is<ScanRequest>(req =>
            req.FilterExpression.Contains("OwnerId = :ownerId") &&
            req.FilterExpression.Contains("IsDeleted = :isDeleted") &&
            req.ExpressionAttributeValues[":ownerId"].S == ownerId));
    }

    [Theory, AutoData]
    public async Task CreateAsync_WhenCalled_CallsPutItemAndReturnsProject(Project project)
    {
        // Arrange
        _dynamoDb.PutItemAsync(Arg.Any<PutItemRequest>()).Returns(new PutItemResponse());

        // Act
        var result = await _sut.CreateAsync(project);

        // Assert
        await _dynamoDb.Received(1).PutItemAsync(Arg.Is<PutItemRequest>(req =>
            req.TableName == _tableName &&
            req.Item["Id"].S == project.Id));
        result.Should().BeEquivalentTo(project);
    }

    [Theory, AutoData]
    public async Task DeleteAsync_WhenProjectExists_SoftDeletesProject(Project project)
    {
        // Arrange
        var getItemResponse = new GetItemResponse { IsItemSet = true, Item = MapToDynamoDb(project) };
        _dynamoDb.GetItemAsync(Arg.Any<GetItemRequest>()).Returns(getItemResponse);
        _dynamoDb.PutItemAsync(Arg.Any<PutItemRequest>()).Returns(new PutItemResponse());

        // Act
        await _sut.DeleteAsync(project.Id);

        // Assert
        await _dynamoDb.Received(1).PutItemAsync(Arg.Is<PutItemRequest>(req =>
            req.TableName == _tableName &&
            req.Item["Id"].S == project.Id &&
            req.Item["IsDeleted"].BOOL == true));
    }

    [Theory, AutoData]
    public async Task DeleteAsync_WhenProjectDoesNotExist_DoesNothing(string id)
    {
        // Arrange
        _dynamoDb.GetItemAsync(Arg.Any<GetItemRequest>())
            .Returns(new GetItemResponse { IsItemSet = false });

        // Act
        await _sut.DeleteAsync(id);

        // Assert
        await _dynamoDb.DidNotReceive().PutItemAsync(Arg.Any<PutItemRequest>());
    }

    [Theory, AutoData]
    public async Task ExistsAsync_WhenProjectExistsAndNotDeleted_ReturnsTrue(Project project)
    {
        // Arrange
        project.IsDeleted = false;
        var response = new GetItemResponse { IsItemSet = true, Item = MapToDynamoDb(project) };
        _dynamoDb.GetItemAsync(Arg.Is<GetItemRequest>(r => r.Key["Id"].S == project.Id))
            .Returns(response);

        // Act
        var result = await _sut.ExistsAsync(project.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Theory, AutoData]
    public async Task ExistsAsync_WhenProjectExistsAndIsDeleted_ReturnsFalse(Project project)
    {
        // Arrange
        project.IsDeleted = true;
        var response = new GetItemResponse { IsItemSet = true, Item = MapToDynamoDb(project) };
        _dynamoDb.GetItemAsync(Arg.Is<GetItemRequest>(r => r.Key["Id"].S == project.Id))
            .Returns(response);

        // Act
        var result = await _sut.ExistsAsync(project.Id);

        // Assert
        result.Should().BeFalse();
    }

    private static Dictionary<string, AttributeValue> MapToDynamoDb(Project project)
    {
        return new Dictionary<string, AttributeValue>
        {
            ["Id"] = new() { S = project.Id },
            ["Name"] = new() { S = project.Name },
            ["Description"] = new() { S = project.Description },
            ["OwnerId"] = new() { S = project.OwnerId },
            ["Status"] = new() { S = project.Status.ToString() },
            ["CreatedAt"] = new() { S = project.CreatedAt.ToString("O") },
            ["UpdatedAt"] = new() { S = project.UpdatedAt.ToString("O") },
            ["IsDeleted"] = new() { BOOL = project.IsDeleted }
        };
    }
}