namespace Trackerer.Services;

public interface IBackupService
{
    /// <summary>
    /// Zips up the app's database and every saved progress photo into a single file under
    /// the cache directory, ready to hand to the OS share sheet. Returns the full path to
    /// the created zip.
    /// </summary>
    Task<string> CreateBackupZipAsync();
}
