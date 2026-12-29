namespace TaskManagerApi.Models;

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public List<TaskItem> Tasks { get; set; } = [];
}
