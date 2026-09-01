using System.IO.Compression;

namespace Trackerer.Services;

public class BackupService : IBackupService
{
    public async Task<string> CreateBackupZipAsync()
    {
        // Zipping potentially many photo files is real file I/O — keep it off the UI thread.
        return await Task.Run(() =>
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var zipFileName = $"Trackerer_Backup_{timestamp}.zip";
            var zipPath = Path.Combine(FileSystem.CacheDirectory, zipFileName);

            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);

            // Database — copy the raw file(s) rather than reading through the live connection,
            // which stays open for the whole app lifetime as a singleton. This app doesn't turn
            // on WAL mode, so -wal/-shm sidecar files shouldn't normally exist, but grab them
            // defensively if they do rather than risk an incomplete restore.
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "trackerer.db3");
            AddFileIfExists(zip, dbPath, "trackerer.db3");
            AddFileIfExists(zip, dbPath + "-wal", "trackerer.db3-wal");
            AddFileIfExists(zip, dbPath + "-shm", "trackerer.db3-shm");

            // Progress photos
            var photosDir = Path.Combine(FileSystem.AppDataDirectory, "Photos");
            if (Directory.Exists(photosDir))
            {
                foreach (var file in Directory.GetFiles(photosDir))
                {
                    zip.CreateEntryFromFile(file, Path.Combine("Photos", Path.GetFileName(file)));
                }
            }

            return zipPath;
        });
    }

    private static void AddFileIfExists(ZipArchive zip, string sourcePath, string entryName)
    {
        if (File.Exists(sourcePath))
        {
            zip.CreateEntryFromFile(sourcePath, entryName);
        }
    }
}
