using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManagerApi.Dtos;

namespace TaskManagerApi.Tests;

/// <summary>Sends real HTTP requests through routing, validation, login and the database.</summary>
public sealed class ApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    [Fact]
    public async Task Tasks_need_a_login()
    {
        HttpResponseMessage response = await _factory.CreateClient().GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Same_email_cannot_register_twice()
    {
        await _factory.CreateUserClientAsync("me@example.com");

        HttpResponseMessage response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest("ME@example.com", "Password-123"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("me@example.com", "Password-123", HttpStatusCode.OK)]
    [InlineData("me@example.com", "wrong-password", HttpStatusCode.Unauthorized)]
    [InlineData("nobody@example.com", "Password-123", HttpStatusCode.Unauthorized)]
    public async Task Login_checks_email_and_password(string email, string password, HttpStatusCode expected)
    {
        await _factory.CreateUserClientAsync("me@example.com");

        HttpResponseMessage response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, password));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Task_can_be_created_updated_and_deleted()
    {
        HttpClient client = await _factory.CreateUserClientAsync("me@example.com");

        HttpResponseMessage created = await client.PostAsJsonAsync(
            "/api/tasks", new { title = "Learn EF Core", priority = "High", dueDate = "2027-01-15" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Uri url = created.Headers.Location!;

        HttpResponseMessage updated = await client.PutAsJsonAsync(
            url, new { title = "Learn EF Core", status = "Done", priority = "Low" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        JsonElement task = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Done", task.GetProperty("status").GetString());
        Assert.EndsWith("Z", task.GetProperty("createdAtUtc").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Another_users_task_is_not_found()
    {
        HttpClient owner = await _factory.CreateUserClientAsync("owner@example.com");
        HttpClient stranger = await _factory.CreateUserClientAsync("stranger@example.com");
        HttpResponseMessage created = await owner.PostAsJsonAsync("/api/tasks", new { title = "Private" });

        HttpResponseMessage response = await stranger.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("""{ "title": "" }""")]
    [InlineData("""{ "title": "Bad priority", "priority": "Urgent" }""")]
    public async Task Invalid_task_is_rejected(string json)
    {
        HttpClient client = await _factory.CreateUserClientAsync("me@example.com");
        using var body = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        HttpResponseMessage response = await client.PostAsync("/api/tasks", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_without_status_is_rejected()
    {
        HttpClient client = await _factory.CreateUserClientAsync("me@example.com");
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/tasks", new { title = "Task" });

        HttpResponseMessage response = await client.PutAsJsonAsync(
            created.Headers.Location, new { title = "Task", priority = "Low" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public void Dispose() => _factory.Dispose();
}
