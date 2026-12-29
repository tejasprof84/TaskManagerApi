using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskManagerApi.Dtos;
using TaskManagerApi.Services;

namespace TaskManagerApi.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController(ITaskService tasks) : ControllerBase
{
    // The id comes from the signed token, never from the request, so it cannot be faked.
    private int UserId => int.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet]
    public async Task<ActionResult<PagedResponse<TaskResponse>>> GetAll([FromQuery] TaskQuery query, CancellationToken ct) =>
        Ok(await tasks.GetAllAsync(UserId, query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskResponse>> GetById(int id, CancellationToken ct)
    {
        TaskResponse? task = await tasks.GetByIdAsync(UserId, id, ct);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        TaskResponse task = await tasks.CreateAsync(UserId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskResponse>> Update(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        TaskResponse? task = await tasks.UpdateAsync(UserId, id, request, ct);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await tasks.DeleteAsync(UserId, id, ct) ? NoContent() : NotFound();
}
