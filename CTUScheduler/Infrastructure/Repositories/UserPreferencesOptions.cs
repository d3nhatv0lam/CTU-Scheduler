namespace CTUScheduler.Infrastructure.Repositories;

public record UserPreferencesOptions
{
    public required string FilePath { get; set; }
    public string? LegacyFilePath { get; set; }
}