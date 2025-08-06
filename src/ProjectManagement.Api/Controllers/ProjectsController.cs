using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Features.Projects.Commands;
using ProjectManagement.Application.Features.Projects.Queries;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProjectsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetProjects(
            [FromQuery] string? status = null,
            [FromQuery] string? owner = null)
        {
            ProjectStatus? statusEnum = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ProjectStatus>(status, true, out var parsedStatus))
            {
                statusEnum = parsedStatus;
            }

            var query = new GetProjectsQuery(statusEnum, owner);
            var projects = await _mediator.Send(query);

            return Ok(projects);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ProjectDto>> GetProject(string id)
        {
            var query = new GetProjectQuery(id);
            var project = await _mediator.Send(query);

            if (project == null)
                return NotFound();

            return Ok(project);
        }

        [HttpPost]
        public async Task<ActionResult<ProjectDto>> CreateProject([FromBody]CreateProjectDto createProject)
        {
            var command = new CreateProjectCommand(createProject);
            var project = await _mediator.Send(command);

            return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ProjectDto>> UpdateProject(string id, UpdateProjectDto updateProject)
        {
            var command = new UpdateProjectCommand(id, updateProject);
            var project = await _mediator.Send(command);

            if (project == null)
                return NotFound();

            return Ok(project);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProject(string id)
        {
            var command = new DeleteProjectCommand(id);
            var success = await _mediator.Send(command);

            if (!success)
                return NotFound();

            return NoContent();
        }

        [HttpGet("{id}/stats")]
        public async Task<ActionResult<ProjectStatsDto>> GetProjectStats(string id)
        {
            var query = new GetProjectStatsQuery(id);
            var stats = await _mediator.Send(query);

            if (stats == null)
                return NotFound();

            return Ok(stats);
        }
    }
}
