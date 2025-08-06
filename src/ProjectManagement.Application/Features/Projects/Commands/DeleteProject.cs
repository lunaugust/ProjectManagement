using MediatR;
using ProjectManagement.Domain.Repositories;

namespace ProjectManagement.Application.Features.Projects.Commands
{
    public record DeleteProjectCommand(string Id) : IRequest<bool>;

    public class DeleteProjectHandler : IRequestHandler<DeleteProjectCommand, bool>
    {
        private readonly IProjectRepository _repository;

        public DeleteProjectHandler(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<bool> Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
        {
            var exists = await _repository.ExistsAsync(request.Id);

            if (!exists)
                return false;

            await _repository.DeleteAsync(request.Id);
            return true;
        }
    }
}
