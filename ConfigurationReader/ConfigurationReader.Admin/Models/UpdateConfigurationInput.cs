using System.ComponentModel.DataAnnotations;

namespace ConfigurationReaderAdmin.Models;

public sealed class UpdateConfigurationInput
{
    [Required]
    public long Id { get; set; }

    [Required]
    [StringLength(200)]
    public string ApplicationName { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Type { get; set; } = "string";

    [Required]
    public string Value { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    [Required]
    public string UpdatedAtToken { get; set; } = string.Empty;
}
