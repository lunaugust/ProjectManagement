using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.DTOs
{
    public record ProjectStatsDto(
        int DaysActive,
        DateTime LastUpdate,
        ProjectStatus Status
    );
}
