using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.DTOs
{
    public record CreateProjectDto(
        string Name,
        string Description,
        string OwnerId,
        ProjectStatus Status = ProjectStatus.Active
    );
}
