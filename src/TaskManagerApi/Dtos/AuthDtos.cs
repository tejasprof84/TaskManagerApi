using System.ComponentModel.DataAnnotations;

namespace TaskManagerApi.Dtos;

public record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required] string Email,
    [Required] string Password);

public record AuthResponse(string Token, DateTime ExpiresAtUtc);
