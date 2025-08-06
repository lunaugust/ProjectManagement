using AutoFixture;
using AutoFixture.AutoNSubstitute;
using AutoFixture.Xunit2;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using ProjectManagement.Api.Controllers;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Features.Projects.Commands;
using ProjectManagement.Application.Features.Projects.Queries;
using ProjectManagement.Domain.Entities;
using Xunit;

namespace ProjectManagement.Api.Tests.Controllers
{
    public class ProjectsControllerTests
    {
        private readonly IFixture _fixture;
        private readonly IMediator _mediator;
        private readonly ProjectsController _sut;

        public ProjectsControllerTests()
        {
            _fixture = new Fixture().Customize(new AutoNSubstituteCustomization { ConfigureMembers = true });
            _fixture.Behaviors.Add(new OmitOnRecursionBehavior());
            _mediator = _fixture.Freeze<IMediator>();
            _sut = new ProjectsController(_mediator);
        }

        [Theory, AutoData]
        public async Task GetProjects_WhenCalled_ReturnsOkWithProjects(List<ProjectDto> projects)
        {
            // Arrange
            _mediator.Send(Arg.Any<GetProjectsQuery>(), default).Returns(projects);

            // Act
            var result = await _sut.GetProjects();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(projects);
        }

        [Theory]
        [InlineData("Active", ProjectStatus.Active)]
        [InlineData("Inactive", ProjectStatus.Inactive)]
        [InlineData("Completed", ProjectStatus.Completed)]
        [InlineData("active", ProjectStatus.Active)] // Case-insensitivity
        public async Task GetProjects_WithValidStatus_ParsesEnumAndQueries(string statusString, ProjectStatus expectedStatus)
        {
            // Arrange
            _mediator.Send(Arg.Is<GetProjectsQuery>(q => q.Status == expectedStatus && q.OwnerId == null), default)
                .Returns(new List<ProjectDto>());

            // Act
            await _sut.GetProjects(statusString);

            // Assert
            await _mediator.Received(1).Send(Arg.Is<GetProjectsQuery>(q => q.Status == expectedStatus && q.OwnerId == null), default);
        }

        [Theory, AutoData]
        public async Task GetProject_WithExistingId_ReturnsOkWithProject(string id, ProjectDto project)
        {
            // Arrange
            _mediator.Send(Arg.Is<GetProjectQuery>(q => q.Id == id), default).Returns(project);

            // Act
            var result = await _sut.GetProject(id);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(project);
        }

        [Theory, AutoData]
        public async Task GetProject_WithNonExistingId_ReturnsNotFound(string id)
        {
            // Arrange
            _mediator.Send(Arg.Is<GetProjectQuery>(q => q.Id == id), default).Returns(Task.FromResult<ProjectDto?>(null));

            // Act
            var result = await _sut.GetProject(id);

            // Assert
            result.Result.Should().BeOfType<NotFoundResult>();
        }

        [Theory, AutoData]
        public async Task CreateProject_WithValidData_ReturnsCreatedAtAction(CreateProjectDto createDto, ProjectDto createdProject)
        {
            // Arrange
            _mediator.Send(Arg.Is<CreateProjectCommand>(c => c.Project == createDto), default).Returns(createdProject);

            // Act
            var result = await _sut.CreateProject(createDto);

            // Assert
            var createdAtResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
            createdAtResult.ActionName.Should().Be(nameof(ProjectsController.GetProject));
            createdAtResult.RouteValues["id"].Should().Be(createdProject.Id);
            createdAtResult.Value.Should().BeEquivalentTo(createdProject);
        }

        [Theory, AutoData]
        public async Task UpdateProject_WithExistingId_ReturnsOkWithUpdatedProject(string id, UpdateProjectDto updateDto, ProjectDto updatedProject)
        {
            // Arrange
            _mediator.Send(Arg.Is<UpdateProjectCommand>(c => c.Id == id && c.Project == updateDto), default).Returns(updatedProject);

            // Act
            var result = await _sut.UpdateProject(id, updateDto);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(updatedProject);
        }

        [Theory, AutoData]
        public async Task UpdateProject_WithNonExistingId_ReturnsNotFound(string id, UpdateProjectDto updateDto)
        {
            // Arrange
            _mediator.Send(Arg.Is<UpdateProjectCommand>(c => c.Id == id && c.Project == updateDto), default)
                .Returns(Task.FromResult<ProjectDto?>(null));

            // Act
            var result = await _sut.UpdateProject(id, updateDto);

            // Assert
            result.Result.Should().BeOfType<NotFoundResult>();
        }

        [Theory, AutoData]
        public async Task DeleteProject_WithExistingId_ReturnsNoContent(string id)
        {
            // Arrange
            _mediator.Send(Arg.Is<DeleteProjectCommand>(c => c.Id == id), default).Returns(true);

            // Act
            var result = await _sut.DeleteProject(id);

            // Assert
            result.Should().BeOfType<NoContentResult>();
        }

        [Theory, AutoData]
        public async Task DeleteProject_WithNonExistingId_ReturnsNotFound(string id)
        {
            // Arrange
            _mediator.Send(Arg.Is<DeleteProjectCommand>(c => c.Id == id), default).Returns(false);

            // Act
            var result = await _sut.DeleteProject(id);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }

        [Theory, AutoData]
        public async Task GetProjectStats_WithExistingId_ReturnsOkWithStats(string id, ProjectStatsDto stats)
        {
            // Arrange
            _mediator.Send(Arg.Is<GetProjectStatsQuery>(q => q.Id == id), default).Returns(stats);

            // Act
            var result = await _sut.GetProjectStats(id);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(stats);
        }
    }
}
