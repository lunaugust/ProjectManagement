using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Api.Services
{
    public class ProjectStatsBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ProjectStatsBackgroundService> _logger;

        public ProjectStatsBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ProjectStatsBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var projectRepository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();

                    var projects = await projectRepository.GetAllAsync(Domain.Entities.ProjectStatus.Active);

                    _logger.LogInformation("Background task executed. Active projects: {ActiveProjects}", projects.Count);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in background service");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}
