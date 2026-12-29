using System.ComponentModel.DataAnnotations;

namespace TaskManagerApi.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Secret signing key. Never commit it: use user-secrets or an environment variable.</summary>
    [Required(ErrorMessage = "Jwt:Key is missing. See 'Run it' in README.md.")]
    [MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters.")]
    public string Key { get; set; } = "";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    [Range(1, 1440)]
    public int ExpiryMinutes { get; set; } = 60;
}
