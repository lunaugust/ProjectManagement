using AutoFixture;
using FluentAssertions;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Validators;
using ProjectManagement.Domain.Entities;
using Xunit;

namespace ProjectManagement.Tests.Application.Validators;

public class CreateProjectValidatorTests
{
    private readonly CreateProjectValidator _validator;
    private readonly IFixture _fixture;

    public CreateProjectValidatorTests()
    {
        _validator = new CreateProjectValidator();
        _fixture = new Fixture();
    }

    [Fact]
    public void Validate_WithValidData_ShouldNotHaveErrors()
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.Name, "Test Project")
            .With(x => x.Description, "Test Description")
            .With(x => x.OwnerId, "user-1")
            .With(x => x.Status, ProjectStatus.Active)
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_WithInvalidName_ShouldHaveError(string name)
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.Name, name)
            .With(x => x.OwnerId, "user-1")
            .With(x => x.Status, ProjectStatus.Active)
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateProjectDto.Name));
    }

    [Fact]
    public void Validate_WithTooLongName_ShouldHaveError()
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.Name, new string('a', 201))
            .With(x => x.OwnerId, "user-1")
            .With(x => x.Status, ProjectStatus.Active)
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateProjectDto.Name));
    }

    [Fact]
    public void Validate_WithTooLongDescription_ShouldHaveError()
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.Description, new string('a', 1001))
            .With(x => x.OwnerId, "user-1")
            .With(x => x.Status, ProjectStatus.Active)
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateProjectDto.Description));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_WithInvalidOwnerId_ShouldHaveError(string ownerId)
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.OwnerId, ownerId)
            .With(x => x.Status, ProjectStatus.Active)
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateProjectDto.OwnerId));
    }

    [Fact]
    public void Validate_WithInvalidStatus_ShouldHaveError()
    {
        // Arrange
        var dto = _fixture.Build<CreateProjectDto>()
            .With(x => x.Status, (ProjectStatus)999)
            .With(x => x.OwnerId, "user-1")
            .Create();

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(x => x.PropertyName == nameof(CreateProjectDto.Status));
    }
}