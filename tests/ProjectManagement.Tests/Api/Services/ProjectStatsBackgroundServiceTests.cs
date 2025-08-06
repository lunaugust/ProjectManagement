using AutoFixture;
using AutoFixture.AutoNSubstitute;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ProjectManagement.Api.Services;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;
using Xunit;

namespace ProjectManagement.Api.Tests.Services
{
    public class ProjectStatsBackgroundServiceTests
    {
        private readonly IFixture _fixture;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ProjectStatsBackgroundService> _logger;
        private readonly IProjectRepository _projectRepository;
        private readonly ProjectStatsBackgroundService _sut;

        public ProjectStatsBackgroundServiceTests()
        {
            _fixture = new Fixture().Customize(new AutoNSubstituteCustomization());

            // Mock the dependency injection scope
            _scopeFactory = _fixture.Freeze<IServiceScopeFactory>();
            var serviceScope = _fixture.Freeze<IServiceScope>();
            var serviceCollection = new ServiceCollection();
            _projectRepository = _fixture.Freeze<IProjectRepository>();
            _logger = _fixture.Freeze<ILogger<ProjectStatsBackgroundService>>();
            serviceCollection.AddScoped(x => _projectRepository);
            serviceCollection.AddScoped(x => _logger);

            var serviceProvider = serviceCollection.BuildServiceProvider();
            serviceScope.ServiceProvider.Returns(serviceProvider);
            _scopeFactory.CreateScope().Returns(serviceScope);

            _sut = new ProjectStatsBackgroundService(_scopeFactory, _logger);
        }

        [Fact]
        public async Task ExecuteAsync_WhenRunning_LogsActiveProjectCount()
        {
            // Arrange
            var projects = _fixture.CreateMany<Project>(3).ToList().AsReadOnly();
            _projectRepository.GetAllAsync(ProjectStatus.Active).Returns(projects);
            var logSignal = new ManualResetEventSlim(false);

            _logger.When(x => x.Log(LogLevel.Information, Arg.Any<EventId>(), Arg.Any<object>(), null, Arg.Any<Func<object, Exception?, string>>()))
                   .Do(_ => logSignal.Set());

            using var cts = new CancellationTokenSource();

            // Act
            await _sut.StartAsync(cts.Token);

            // Wait for the log to happen to avoid a race condition
            var signaled = logSignal.Wait(TimeSpan.FromSeconds(2));
            await _sut.StopAsync(cts.Token);

            // Assert
            signaled.Should().BeTrue("The background service should have logged within the timeout.");

            _logger.Received(1).Log(
                LogLevel.Information,
                Arg.Any<EventId>(),
                Arg.Is<object>(o => o.ToString()!.Contains($"Background task executed. Active projects: {projects.Count}")),
                null,
                Arg.Any<Func<object, Exception?, string>>());
        }

        [Fact]
        public async Task ExecuteAsync_WhenExceptionOccurs_LogsError()
        {
            // Arrange
            var exception = new InvalidOperationException("Database is unavailable");
            _projectRepository.GetAllAsync(ProjectStatus.Active).Throws(exception);
            var logSignal = new ManualResetEventSlim(false);

            _logger.When(x => x.Log(LogLevel.Error, Arg.Any<EventId>(), Arg.Any<object>(), exception, Arg.Any<Func<object, Exception?, string>>()))
                   .Do(_ => logSignal.Set());

            using var cts = new CancellationTokenSource();

            // Act
            await _sut.StartAsync(cts.Token);

            var signaled = logSignal.Wait(TimeSpan.FromSeconds(2));
            await _sut.StopAsync(cts.Token);

            // Assert
            signaled.Should().BeTrue("The background service should have logged an error within the timeout.");

            _logger.Received(1).Log(LogLevel.Error, Arg.Any<EventId>(), Arg.Any<object>(), exception, Arg.Any<Func<object, Exception?, string>>());
        }
    }
}
