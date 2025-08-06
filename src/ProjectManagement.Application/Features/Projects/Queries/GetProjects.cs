using MediatR;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Queries
{
    public record GetProjectsQuery(ProjectStatus? Status, string? OwnerId) : IRequest<IEnumerable<ProjectDto>>;

    public class GetProjectsHandler : IRequestHandler<GetProjectsQuery, IEnumerable<ProjectDto>>
    {
        private readonly IProjectRepository _repository;

        public GetProjectsHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ProjectDto>> Handle(GetProjectsQuery request, CancellationToken cancellationToken)
        {
            var projects = await _repository.GetAllAsync(request.Status, request.OwnerId);

            return projects.Select(p => new ProjectDto(
                p.Id,
                p.Name,
                p.Description,
                p.OwnerId,
                p.Status,
                p.CreatedAt,
                p.UpdatedAt
            ));
        }
    }
}
