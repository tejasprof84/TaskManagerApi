using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManagerApi.Data;
using TaskManagerApi.Dtos;
using TaskManagerApi.Models;
using TaskManagerApi.Services;

namespace TaskManagerApi.Tests;

/// <summary>Tests the business logic directly, without HTTP.</summary>
public sealed class TaskServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly TaskService _service;
    private readonly int _userId;
    private readonly int _otherUserId;

    public TaskServiceTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        var user = new User { Email = "me@example.com" };
        var other = new User { Email = "other@example.com" };
        _db.Users.AddRange(user, other);
        _db.SaveChanges();
        _userId = user.Id;
        _otherUserId = other.Id;

        _service = new TaskService(_db, new FixedClock());
    }

    [Fact]
    public async Task Create_sets_status_and_created_time()
    {
        TaskResponse task = await _service.CreateAsync(_userId, NewTask("  Learn LINQ  "), default);

        Assert.Equal("Learn LINQ", task.Title);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(Now.UtcDateTime, task.CreatedAtUtc);
    }

    [Fact]
    public async Task GetAll_returns_only_the_users_tasks_highest_priority_first()
    {
        await _service.CreateAsync(_userId, NewTask("Low", TaskPriority.Low), default);
        await _service.CreateAsync(_userId, NewTask("High", TaskPriority.High), default);
        await _service.CreateAsync(_otherUserId, NewTask("Not mine"), default);

        PagedResponse<TaskResponse> page = await _service.GetAllAsync(_userId, new TaskQuery(), default);

        Assert.Equal(["High", "Low"], page.Items.Select(t => t.Title));
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task GetAll_applies_search_and_priority_filters()
    {
        await _service.CreateAsync(_userId, NewTask("Read about MIDDLEWARE", TaskPriority.High), default);
        await _service.CreateAsync(_userId, NewTask("Write middleware", TaskPriority.Low), default);
        await _service.CreateAsync(_userId, NewTask("Read about EF Core", TaskPriority.High), default);

        var query = new TaskQuery { Search = "middleware", Priority = TaskPriority.High };
        PagedResponse<TaskResponse> page = await _service.GetAllAsync(_userId, query, default);

        Assert.Equal("Read about MIDDLEWARE", Assert.Single(page.Items).Title);
    }

    [Fact]
    public async Task GetAll_returns_the_requested_page_and_the_full_count()
    {
        for (int i = 1; i <= 5; i++)
        {
            await _service.CreateAsync(_userId, NewTask($"Task {i}"), default);
        }

        var query = new TaskQuery { Page = 2, PageSize = 2 };
        PagedResponse<TaskResponse> page = await _service.GetAllAsync(_userId, query, default);

        Assert.Equal(["Task 3", "Task 4"], page.Items.Select(t => t.Title));
        Assert.Equal(5, page.TotalCount);
    }

    [Fact]
    public async Task Another_users_task_cannot_be_read_changed_or_deleted()
    {
        TaskResponse task = await _service.CreateAsync(_otherUserId, NewTask("Private"), default);
        var update = new UpdateTaskRequest("Hacked", null, TaskItemStatus.Done, TaskPriority.Low, null);

        Assert.Null(await _service.GetByIdAsync(_userId, task.Id, default));
        Assert.Null(await _service.UpdateAsync(_userId, task.Id, update, default));
        Assert.False(await _service.DeleteAsync(_userId, task.Id, default));
        Assert.Equal("Private", (await _service.GetByIdAsync(_otherUserId, task.Id, default))!.Title);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static CreateTaskRequest NewTask(string title, TaskPriority priority = TaskPriority.Medium) =>
        new(title, null, null, priority);

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
