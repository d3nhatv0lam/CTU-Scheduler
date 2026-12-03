namespace CTUScheduler.AppServices.Abstractions;

public enum FileExportMode
{
    /// <summary>
    /// Prompts the user with a native save location &amp; filename picker.
    /// </summary>
    SaveAs = 0,

    /// <summary>
    /// Opens the platform share sheet (falls back to SaveAs on desktop).
    /// </summary>
    Share = 1
}
