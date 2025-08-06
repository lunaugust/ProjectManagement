using ProjectManagement.Domain.Entities;
using System.Collections.ObjectModel;

namespace ProjectManagement.Domain.Repositories
{
    public interface IProjectRepository
    {
        Task<Project?> GetByIdAsync(string id);
        Task<ReadOnlyCollection<Project>> GetAllAsync(ProjectStatus? status = null, string? ownerId = null);
        Task<Project> CreateAsync(Project project);
        Task<Project> UpdateAsync(Project project);
        Task DeleteAsync(string id);
        Task<bool> ExistsAsync(string id);
    }
}
