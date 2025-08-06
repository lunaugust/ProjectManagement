using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.DTOs
{
    public record UpdateProjectDto(
        string Name,
        string Description,
        string OwnerId,
        ProjectStatus Status
    );
}
