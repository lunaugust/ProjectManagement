using MediatR;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Queries
{
    public record GetProjectQuery(string Id) : IRequest<ProjectDto?>;

    public class GetProjectHandler : IRequestHandler<GetProjectQuery, ProjectDto?>
    {
        private readonly IProjectRepository _repository;

        public GetProjectHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<ProjectDto?> Handle(GetProjectQuery request, CancellationToken cancellationToken)
        {
            var project = await _repository.GetByIdAsync(request.Id);

            if (project == null || project.IsDeleted)
                return null;

            return new ProjectDto(
                project.Id,
                project.Name,
                project.Description,
                project.OwnerId,
                project.Status,
                project.CreatedAt,
                project.UpdatedAt
            );
        }
    }
}
