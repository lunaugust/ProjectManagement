using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.DTOs
{
    public record ProjectDto(
        string Id,
        string Name,
        string Description,
        string OwnerId,
        ProjectStatus Status,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );
}
