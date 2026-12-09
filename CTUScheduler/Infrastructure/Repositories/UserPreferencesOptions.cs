namespace CTUScheduler.Infrastructure.Repositories;

public record UserPreferencesOptions
{
    public required string FilePath { get; set; }
    // shortcut: [v2.0] Remove legacy RxAmethyst UserPreferences.json migration option after v1.x users migrate.
    public string? LegacyFilePath { get; set; }
}