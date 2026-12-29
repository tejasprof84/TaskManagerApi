using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskManagerApi.Data;
using TaskManagerApi.Dtos;
using TaskManagerApi.Models;

namespace TaskManagerApi.Services;

/// <summary>Every method takes the user id, so a user can only reach their own tasks.</summary>
public interface ITaskService
{
    Task<PagedResponse<TaskResponse>> GetAllAsync(int userId, TaskQuery query, CancellationToken ct);
    Task<TaskResponse?> GetByIdAsync(int userId, int id, CancellationToken ct);
    Task<TaskResponse> CreateAsync(int userId, CreateTaskRequest request, CancellationToken ct);
    Task<TaskResponse?> UpdateAsync(int userId, int id, UpdateTaskRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(int userId, int id, CancellationToken ct);
}

public class TaskService(AppDbContext db, TimeProvider clock) : ITaskService
{
    // An expression (not a method) so EF Core can turn it into SQL and read only these columns.
    private static readonly Expression<Func<TaskItem, TaskResponse>> ToResponse = t =>
        new TaskResponse(t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate, t.CreatedAtUtc);

    private static readonly Func<TaskItem, TaskResponse> MapToResponse = ToResponse.Compile();

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(int userId, TaskQuery query, CancellationToken ct)
    {
        IQueryable<TaskItem> tasks = db.Tasks.AsNoTracking().Where(t => t.UserId == userId);

        if (query.Status is { } status)
        {
            tasks = tasks.Where(t => t.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tasks = tasks.Where(t => t.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            tasks = tasks.Where(t => t.Title.ToLower().Contains(search));
        }

        int totalCount = await tasks.CountAsync(ct);

        List<TaskResponse> items = await tasks
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToResponse)
            .ToListAsync(ct);

        return new PagedResponse<TaskResponse>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<TaskResponse?> GetByIdAsync(int userId, int id, CancellationToken ct) =>
        db.Tasks
            .Where(t => t.Id == id && t.UserId == userId)
            .Select(ToResponse)
            .SingleOrDefaultAsync(ct);

    public async Task<TaskResponse> CreateAsync(int userId, CreateTaskRequest request, CancellationToken ct)
    {
        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            DueDate = request.DueDate,
            Status = TaskItemStatus.Todo,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
            UserId = userId
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return MapToResponse(task);
    }

    public async Task<TaskResponse?> UpdateAsync(int userId, int id, UpdateTaskRequest request, CancellationToken ct)
    {
        TaskItem? task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (task is null)
        {
            return null;
        }

        // Status and Priority are [Required], so validation guarantees they have a value here.
        task.Title = request.Title.Trim();
        task.Description = request.Description;
        task.Status = request.Status!.Value;
        task.Priority = request.Priority!.Value;
        task.DueDate = request.DueDate;

        await db.SaveChangesAsync(ct);
        return MapToResponse(task);
    }

    public async Task<bool> DeleteAsync(int userId, int id, CancellationToken ct) =>
        await db.Tasks.Where(t => t.Id == id && t.UserId == userId).ExecuteDeleteAsync(ct) > 0;
}
