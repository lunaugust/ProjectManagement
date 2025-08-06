using MediatR;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Commands
{
    public record UpdateProjectCommand(string Id, UpdateProjectDto Project) : IRequest<ProjectDto?>;

    public class UpdateProjectHandler : IRequestHandler<UpdateProjectCommand, ProjectDto?>
    {
        private readonly IProjectRepository _repository;

        public UpdateProjectHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<ProjectDto?> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
        {
            var existing = await _repository.GetByIdAsync(request.Id);

            if (existing == null || existing.IsDeleted)
                return null;

            existing.Name = request.Project.Name;
            existing.Description = request.Project.Description;
            existing.OwnerId = request.Project.OwnerId;
            existing.Status = request.Project.Status;

            var updated = await _repository.UpdateAsync(existing);

            return new ProjectDto(
                updated.Id,
                updated.Name,
                updated.Description,
                updated.OwnerId,
                updated.Status,
                updated.CreatedAt,
                updated.UpdatedAt
            );
        }
    }
}
