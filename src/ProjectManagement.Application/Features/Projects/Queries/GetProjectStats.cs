using MediatR;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Queries
{
    public record GetProjectStatsQuery(string Id) : IRequest<ProjectStatsDto?>;

    public class GetProjectStatsHandler : IRequestHandler<GetProjectStatsQuery, ProjectStatsDto?>
    {
        private readonly IProjectRepository _repository;

        public GetProjectStatsHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<ProjectStatsDto?> Handle(GetProjectStatsQuery request, CancellationToken cancellationToken)
        {
            var project = await _repository.GetByIdAsync(request.Id);

            if (project == null || project.IsDeleted)
                return null;

            var daysActive = (DateTime.UtcNow - project.CreatedAt).Days;

            return new ProjectStatsDto(
                daysActive,
                project.UpdatedAt,
                project.Status
            );
        }
    }
}
