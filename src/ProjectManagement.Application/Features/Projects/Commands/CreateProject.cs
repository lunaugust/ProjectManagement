using MediatR;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Commands
{
    public record CreateProjectCommand(CreateProjectDto Project) : IRequest<ProjectDto>;

    public class CreateProjectHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
    {
        private readonly IProjectRepository _repository;

        public CreateProjectHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
        {
            var project = new Project
            {
                Name = request.Project.Name,
                Description = request.Project.Description,
                OwnerId = request.Project.OwnerId,
                Status = request.Project.Status
            };

            var created = await _repository.CreateAsync(project);

            return new ProjectDto(
                created.Id,
                created.Name,
                created.Description,
                created.OwnerId,
                created.Status,
                created.CreatedAt,
                created.UpdatedAt
            );
        }
    }
}
